using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using OpenDreamClient;
using OpenDreamClient.Interface;
using OpenDreamClient.Interface.Controls;
using Robust.Client.Input;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.GameObjects;
using Robust.UnitTesting;

namespace Content.IntegrationTests;

// Drives a test client the way a player does: keys go through the engine's input manager, commands through the skin's input bar
public sealed class ClientDriver {
    private const int TicksPerInput = 2;

    private readonly RobustIntegrationTest.ClientIntegrationInstance _client;
    private readonly IInputManager _inputManager;
    private readonly IDreamInterfaceManager _interfaceManager;

    private ClientDriver(RobustIntegrationTest.ClientIntegrationInstance client) {
        _client = client;
        _inputManager = client.ResolveDependency<IInputManager>();
        _interfaceManager = client.ResolveDependency<IDreamInterfaceManager>();
    }

    public static async Task<ClientDriver> Create(RobustIntegrationTest.ClientIntegrationInstance client) {
        await client.WaitIdleAsync();
        return new ClientDriver(client);
    }

    public async Task KeyDown(Keyboard.Key key) {
        await _client.WaitPost(() => _inputManager.KeyDown(CreateKeyEvent(key)));
        await _client.WaitRunTicks(TicksPerInput);
    }

    public async Task KeyUp(Keyboard.Key key) {
        await _client.WaitPost(() => _inputManager.KeyUp(CreateKeyEvent(key)));
        await _client.WaitRunTicks(TicksPerInput);
    }

    public async Task PressKey(Keyboard.Key key) {
        await KeyDown(key);
        await KeyUp(key);
    }

    public async Task TypeCommand(string inputControlId, string command) {
        await _client.WaitPost(() => {
            var inputBar = (LineEdit)GetControl(inputControlId).UIElement;
            inputBar.GrabKeyboardFocus();
            inputBar.Clear();
            inputBar.InsertAtCursor(command);
        });

        await PressKey(Keyboard.Key.Return);
        await _client.WaitPost(() => GetControl(inputControlId).UIElement.ReleaseKeyboardFocus());
        await _client.WaitRunTicks(TicksPerInput);
    }

    public bool KnowsCommand(string commandName) {
        return _client.ResolveDependency<IEntitySystemManager>().GetEntitySystem<ClientVerbSystem>().FindVerbWithCommandName(commandName) != null;
    }

    public List<string> OutputLines(string outputControlId) {
        var output = GetControl(outputControlId).UIElement;
        return Descendants(output).OfType<RichTextLabel>()
            .Select(label => label.GetFormattedMessage()?.ToString() ?? string.Empty)
            .ToList();
    }

    public int CountOutputLines(string outputControlId, string line) {
        return OutputLines(outputControlId).Count(outputLine => outputLine == line);
    }

    public List<string> VisibleWindowIds() {
        return _interfaceManager.Windows.Keys
            .Where(windowId => _interfaceManager.WinGet(windowId, "is-visible", forceSnowflake: true) == "true")
            .ToList();
    }

    private InterfaceControl GetControl(string controlId) {
        return _interfaceManager.FindElementWithId(controlId) as InterfaceControl
               ?? throw new KeyNotFoundException($"the skin has no control {controlId}");
    }

    private static KeyEventArgs CreateKeyEvent(Keyboard.Key key) {
        return new KeyEventArgs(key, repeat: false, alt: false, control: false, shift: false, system: false, scanCode: 0);
    }

    private static IEnumerable<Control> Descendants(Control root) {
        foreach (var child in root.Children) {
            yield return child;
            foreach (var descendant in Descendants(child))
                yield return descendant;
        }
    }
}
