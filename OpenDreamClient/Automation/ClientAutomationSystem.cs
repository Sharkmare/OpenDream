using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using OpenDreamClient.Interface;
using OpenDreamClient.Interface.Controls;
using OpenDreamClient.Rendering;
using OpenDreamShared;
using Robust.Client.Input;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.ContentPack;
using Robust.Shared.Input;
using Robust.Shared.Utility;

namespace OpenDreamClient.Automation;

// Runs test requests a harness drops into the client's user data, only when opendream.automation was on in the config at startup
public sealed partial class ClientAutomationSystem : EntitySystem {
    public static readonly ResPath RequestDirectory = new("/automation/requests");
    public static readonly ResPath ReplyDirectory = new("/automation/replies");
    public const string RequestExtension = ".req";
    public const string ReplyExtension = ".reply";
    private const string PartialReplyExtension = ".partial";

    [Dependency] private IConfigurationManager _configuration = default!;
    [Dependency] private IResourceManager _resourceManager = default!;
    [Dependency] private IInputManager _inputManager = default!;
    [Dependency] private IDreamInterfaceManager _interfaceManager = default!;
    [Dependency] private ClientAppearanceSystem _appearanceSystem = default!;

    private bool _enabled;

    public override void Initialize() {
        _enabled = _configuration.GetCVar(OpenDreamCVars.Automation);
        if (!_enabled)
            return;

        Log.Warning($"Test automation is on: requests in user data {RequestDirectory} are run");
        _resourceManager.UserData.CreateDir(RequestDirectory);
        _resourceManager.UserData.CreateDir(ReplyDirectory);
    }

    public override void FrameUpdate(float frameTime) {
        if (!_enabled)
            return;

        var userData = _resourceManager.UserData;
        var requestNames = userData.DirectoryEntries(RequestDirectory)
            .Where(entry => entry.EndsWith(RequestExtension))
            .Order()
            .ToList();

        foreach (var requestName in requestNames) {
            var requestPath = RequestDirectory / requestName;
            var request = ReadText(userData, requestPath);
            userData.Delete(requestPath);

            var replyStem = requestName[..^RequestExtension.Length];
            var partialPath = ReplyDirectory / (replyStem + PartialReplyExtension);
            WriteText(userData, partialPath, RunRequest(request.Trim()));
            userData.Rename(partialPath, ReplyDirectory / (replyStem + ReplyExtension));
        }
    }

    public string RunRequest(string request) {
        var words = request.Split(' ');
        return words[0] switch {
            "key" when words.Length == 3 => PressKey(words[1], words[2]),
            "command" when words.Length >= 3 => RunCommand(words[1], string.Join(' ', words.Skip(2))),
            "output" when words.Length == 2 => ReadOutput(words[1]),
            "windows" when words.Length == 1 => Reply(_interfaceManager.Windows.Keys.Where(IsWindowVisible)),
            "click" when words.Length is 4 or 5 => Click(words[1], words[2], words[3], words.Length == 5 ? words[4] : "left"),
            "under" when words.Length == 4 => DescribeAtomAt(words[1], words[2], words[3]),
            _ => Error($"unknown request: {request}")
        };
    }

    private string PressKey(string keyName, string state) {
        if (!Enum.TryParse(keyName, ignoreCase: true, out Keyboard.Key key))
            return Error($"unknown key {keyName}");

        var keyEvent = new KeyEventArgs(key, repeat: false, alt: false, control: false, shift: false, system: false, scanCode: 0);
        switch (state) {
            case "down":
                _inputManager.KeyDown(keyEvent);
                return Reply();
            case "up":
                _inputManager.KeyUp(keyEvent);
                return Reply();
            default:
                return Error($"key state must be down or up, not {state}");
        }
    }

    private string RunCommand(string inputControlId, string command) {
        if (inputControlId == "-") {
            _interfaceManager.RunCommand(command);
            return Reply();
        }

        if (FindControl(inputControlId)?.UIElement is not LineEdit inputBar)
            return Error($"the skin has no input control {inputControlId}");

        inputBar.GrabKeyboardFocus();
        inputBar.Clear();
        inputBar.InsertAtCursor(command);
        PressKey(nameof(Keyboard.Key.Return), "down");
        PressKey(nameof(Keyboard.Key.Return), "up");
        inputBar.ReleaseKeyboardFocus();
        return Reply();
    }

    private string ReadOutput(string outputControlId) {
        if (FindControl(outputControlId) is not ControlOutput output)
            return Error($"the skin has no output control {outputControlId}");

        return Reply(Descendants(output.UIElement).OfType<RichTextLabel>()
            .Select(label => label.GetFormattedMessage()?.ToString() ?? string.Empty));
    }

    private bool IsWindowVisible(string windowId) {
        return _interfaceManager.WinGet(windowId, "is-visible", forceSnowflake: true) == "true";
    }

    private string Click(string mapControlId, string x, string y, string button) {
        BoundKeyFunction? function = button switch {
            "left" => EngineKeyFunctions.Use,
            "right" => EngineKeyFunctions.UIRightClick,
            "middle" => OpenDreamKeyFunctions.MouseMiddle,
            _ => null
        };

        if (function == null)
            return Error($"button must be left, right or middle, not {button}");
        if (FindControl(mapControlId) is not ControlMap map)
            return Error($"the skin has no map control {mapControlId}");
        if (!TryParsePixel(x, y, out var pixel))
            return Error($"not a pixel: {x} {y}");
        if (!map.IsMouseMapDrawn)
            return Error("the map has not been drawn, so nothing can be clicked");

        return map.Click(function.Value, pixel) ? Reply() : Error($"nothing clickable at {x} {y}");
    }

    private string DescribeAtomAt(string mapControlId, string x, string y) {
        if (FindControl(mapControlId) is not ControlMap map)
            return Error($"the skin has no map control {mapControlId}");
        if (!TryParsePixel(x, y, out var pixel))
            return Error($"not a pixel: {x} {y}");
        if (!map.IsMouseMapDrawn)
            return Error("the map has not been drawn, so nothing can be looked up under a pixel");
        if (map.AtomAt(pixel) is not var (atom, iconPosition, isScreen))
            return Error($"nothing at {x} {y}");

        var description = new List<string> {
            $"atom {atom}",
            $"icon-position {iconPosition.X} {iconPosition.Y}",
            $"screen {(isScreen ? "true" : "false")}"
        };

        if (_appearanceSystem.TryGetAppearance(atom, out var appearance)) {
            description.Add($"name {appearance.Name}");
            description.Add($"icon-state {appearance.IconState ?? string.Empty}");
        }

        return Reply(description);
    }

    private InterfaceControl? FindControl(string controlId) {
        return _interfaceManager.FindElementWithId(controlId) as InterfaceControl;
    }

    private static bool TryParsePixel(string x, string y, out Vector2 pixel) {
        var parsed = float.TryParse(x, NumberStyles.Float, CultureInfo.InvariantCulture, out var pixelX)
                     & float.TryParse(y, NumberStyles.Float, CultureInfo.InvariantCulture, out var pixelY);
        pixel = new Vector2(pixelX, pixelY);
        return parsed;
    }

    private static IEnumerable<Control> Descendants(Control root) {
        foreach (var child in root.Children) {
            yield return child;
            foreach (var descendant in Descendants(child))
                yield return descendant;
        }
    }

    private static string Reply(IEnumerable<string>? lines = null) {
        return string.Join('\n', new[] { "ok" }.Concat(lines ?? []));
    }

    private static string Error(string message) {
        return $"error {message}";
    }

    private static string ReadText(IWritableDirProvider userData, ResPath path) {
        using var reader = new StreamReader(userData.Open(path, FileMode.Open), Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static void WriteText(IWritableDirProvider userData, ResPath path, string text) {
        using var writer = new StreamWriter(userData.Open(path, FileMode.Create), Encoding.UTF8);
        writer.Write(text);
    }
}
