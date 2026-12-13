using System.Linq;
using NUnit.Framework;
using OpenDreamShared.Interface.Descriptors;
using OpenDreamShared.Interface.DMF;
using Robust.Shared.IoC;
using Robust.Shared.Serialization.Manager;

namespace Content.Tests;

[TestFixture]
public sealed class DMFParserTests : ContentUnitTest {
    private static readonly string SkinWithComments = string.Join("\n",
        "macro \"macro\"",
        "\telem \"northkey\"",
        "\t\tname = \"North\"",
        "\t\tcommand = \".north\" // trailing note",
        "//\telem \"ghostmacro\"",
        "//\t\tname = \"Space\"",
        "window \"mainwindow\"",
        "\telem \"mainwindow\"",
        "\t\ttype = MAIN",
        "\t\ttitle = \"Probe\" // trailing note",
        "\t\tis-default = true",
        "\t\t//is-visible = false",
        "\telem \"probelabel\"",
        "\t\ttype = LABEL",
        "\t\ttext = \"a // b\"",
        "//\telem \"ghost\"",
        "//\t\ttype = LABEL");

    private ISerializationManager _serializationManager = default!;

    [OneTimeSetUp]
    public void Setup() {
        _serializationManager = IoCManager.Resolve<ISerializationManager>();
        _serializationManager.Initialize();
    }

    [Test]
    public void SkinLineCommentsAreSkipped() {
        var parser = new DMFParser(new DMFLexer(SkinWithComments, allowLineComments: true), _serializationManager);
        var skin = parser.Interface();

        Assert.That(parser.Errors, Is.Empty);
        Assert.That(skin.MacroSetDescriptors.Single().Macros.Select(macro => macro.Id.Value), Is.EquivalentTo(new[] { "northkey" }));

        var window = skin.WindowDescriptors.Single();
        Assert.That(window.Title.Value, Is.EqualTo("Probe"));
        Assert.That(window.IsVisible.Value, Is.True);
        Assert.That(window.ControlDescriptors.Select(control => control.Id.Value), Is.EquivalentTo(new[] { "probelabel" }));
        Assert.That(((ControlDescriptorLabel)window.ControlDescriptors.Single()).Text.Value, Is.EqualTo("a // b"));
    }

    [Test]
    public void FirstWindowWithAnIdIsKept() {
        var skin = string.Join("\n",
            "window \"dup\"",
            "\telem \"dup\"",
            "\t\ttype = MAIN",
            "\t\ttitle = \"first\"",
            "\telem \"firstonly\"",
            "\t\ttype = LABEL",
            "window \"dup\"",
            "\telem \"dup\"",
            "\t\ttype = MAIN",
            "\t\ttitle = \"second\"",
            "\telem \"secondonly\"",
            "\t\ttype = LABEL");

        var parser = new DMFParser(new DMFLexer(skin, allowLineComments: true), _serializationManager);
        var window = parser.Interface().WindowDescriptors.Single();

        Assert.That(parser.Errors, Is.Empty);
        Assert.That(window.Title.Value, Is.EqualTo("first"));
        Assert.That(window.ControlDescriptors.Select(control => control.Id.Value), Is.EquivalentTo(new[] { "firstonly" }));
    }
}
