using System.Threading.Tasks;
using NUnit.Framework;
using Robust.Client.Input;

namespace Content.IntegrationTests;

public sealed partial class GameTests {
    private const string AutomationOutput = "output";
    private const string AutomationInput = "input";

    [Test]
    public async Task TypedCommandRunsTheVerbAndPrintsItsOutput() {
        var (client, server) = await Pair;
        var driver = await ClientDriver.Create(client);
        await WaitUntilSynced(client, server, () => driver.KnowsCommand("automation-echo"));

        var echoesBefore = driver.CountOutputLines(AutomationOutput, "echo: typed");
        await driver.TypeCommand(AutomationInput, "automation-echo typed");

        await WaitUntilSynced(client, server, () => driver.CountOutputLines(AutomationOutput, "echo: typed") > echoesBefore);
    }

    [Test]
    public async Task LastTextArgumentTakesTheRestOfTheTypedLine() {
        var (client, server) = await Pair;
        var driver = await ClientDriver.Create(client);
        await WaitUntilSynced(client, server, () => driver.KnowsCommand("automation-count"));

        await driver.TypeCommand(AutomationInput, "automation-echo several typed words");
        await driver.TypeCommand(AutomationInput, "automation-count 3 words  after a number");

        await WaitUntilSynced(client, server, () => driver.OutputLines(AutomationOutput).Contains("echo: several typed words"));
        await WaitUntilSynced(client, server, () => driver.OutputLines(AutomationOutput).Contains("count 3: words  after a number"));
    }

    [Test]
    public async Task MacroKeyRunsItsCommandOnPressAndRelease() {
        var (client, server) = await Pair;
        var driver = await ClientDriver.Create(client);
        await WaitUntilSynced(client, server, () => driver.KnowsCommand("automation-key-down"));

        var downsBefore = driver.CountOutputLines(AutomationOutput, "automation key down");
        var upsBefore = driver.CountOutputLines(AutomationOutput, "automation key up");

        await driver.KeyDown(Keyboard.Key.F);
        await WaitUntilSynced(client, server, () => driver.CountOutputLines(AutomationOutput, "automation key down") > downsBefore);
        Assert.That(driver.CountOutputLines(AutomationOutput, "automation key up"), Is.EqualTo(upsBefore), "the +UP macro waits for the release");

        await driver.KeyUp(Keyboard.Key.F);
        await WaitUntilSynced(client, server, () => driver.CountOutputLines(AutomationOutput, "automation key up") > upsBefore);
    }

    [Test]
    public async Task VisibleWindowsAreReportedById() {
        var (client, server) = await Pair;
        var driver = await ClientDriver.Create(client);
        await WaitUntilSynced(client, server, () => driver.VisibleWindowIds().Contains("mainwindow"));

        Assert.That(driver.VisibleWindowIds(), Does.Not.Contain("automationpopup"), "a window the skin defines but never shows");
    }
}
