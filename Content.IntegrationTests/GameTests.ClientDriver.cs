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

        await driver.TypeCommand(AutomationInput, "automation-echo typed");

        await WaitUntilSynced(client, server, () => driver.OutputLines(AutomationOutput).Contains("echo: typed"));
    }

    [Test]
    public async Task MacroKeyRunsItsCommandOnPressAndRelease() {
        var (client, server) = await Pair;
        var driver = await ClientDriver.Create(client);
        await WaitUntilSynced(client, server, () => driver.KnowsCommand("automation-key-down"));

        await driver.KeyDown(Keyboard.Key.F);
        await WaitUntilSynced(client, server, () => driver.OutputLines(AutomationOutput).Contains("automation key down"));
        Assert.That(driver.OutputLines(AutomationOutput), Does.Not.Contain("automation key up"), "the +UP macro waits for the release");

        await driver.KeyUp(Keyboard.Key.F);
        await WaitUntilSynced(client, server, () => driver.OutputLines(AutomationOutput).Contains("automation key up"));
    }

    [Test]
    public async Task VisibleWindowsAreReportedById() {
        var (client, server) = await Pair;
        var driver = await ClientDriver.Create(client);
        await WaitUntilSynced(client, server, () => driver.VisibleWindowIds().Contains("mainwindow"));

        Assert.That(driver.VisibleWindowIds(), Does.Not.Contain("automationpopup"), "a window the skin defines but never shows");
    }
}
