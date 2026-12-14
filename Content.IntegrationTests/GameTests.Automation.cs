using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;
using OpenDreamClient.Automation;
using Robust.Shared.ContentPack;
using Robust.Shared.Utility;

namespace Content.IntegrationTests;

public sealed partial class GameTests {
    private int _automationRequestNumber;

    [Test]
    public async Task AutomationRequestTypesACommandAndReadsItsOutput() {
        var (client, server) = await Pair;
        var driver = await ClientDriver.Create(client);
        await WaitUntilSynced(client, server, () => driver.KnowsCommand("automation-echo"));

        var echoesBefore = driver.CountOutputLines(AutomationOutput, "echo: queued");
        Assert.That(await SendAutomationRequest(client, server, "command input automation-echo queued"), Is.EqualTo("ok"));
        await WaitUntilSynced(client, server, () => driver.CountOutputLines(AutomationOutput, "echo: queued") > echoesBefore);
        Assert.That(await SendAutomationRequest(client, server, "output output"), Does.Contain("\necho: queued"));
    }

    [Test]
    public async Task AutomationRequestPressesAndReleasesAKey() {
        var (client, server) = await Pair;
        var driver = await ClientDriver.Create(client);
        await WaitUntilSynced(client, server, () => driver.KnowsCommand("automation-key-down"));

        var downsBefore = driver.CountOutputLines(AutomationOutput, "automation key down");
        var upsBefore = driver.CountOutputLines(AutomationOutput, "automation key up");

        Assert.That(await SendAutomationRequest(client, server, "key F down"), Is.EqualTo("ok"));
        await WaitUntilSynced(client, server, () => driver.CountOutputLines(AutomationOutput, "automation key down") > downsBefore);
        Assert.That(await SendAutomationRequest(client, server, "key F up"), Is.EqualTo("ok"));
        await WaitUntilSynced(client, server, () => driver.CountOutputLines(AutomationOutput, "automation key up") > upsBefore);
    }

    [Test]
    public async Task AutomationRequestListsVisibleWindows() {
        var (client, server) = await Pair;
        var driver = await ClientDriver.Create(client);
        await WaitUntilSynced(client, server, () => driver.VisibleWindowIds().Contains("mainwindow"));

        var windows = (await SendAutomationRequest(client, server, "windows")).Split('\n');
        Assert.That(windows[0], Is.EqualTo("ok"));
        Assert.That(windows, Does.Contain("mainwindow"));
        Assert.That(windows, Does.Not.Contain("automationpopup"));
    }

    [Test]
    public async Task AutomationRequestReportsWhatItCannotDo() {
        var (client, server) = await Pair;
        await client.WaitIdleAsync();

        Assert.That(await SendAutomationRequest(client, server, "under map 10 10"), Does.StartWith("error the map has not been drawn"), "the test client never renders");
        Assert.That(await SendAutomationRequest(client, server, "key NotAKey down"), Is.EqualTo("error unknown key NotAKey"));
        Assert.That(await SendAutomationRequest(client, server, "fly away"), Is.EqualTo("error unknown request: fly away"));
    }

    private async Task<string> SendAutomationRequest(ClientIntegrationInstance client, ServerIntegrationInstance server, string request) {
        var userData = client.ResolveDependency<IResourceManager>().UserData;
        var requestStem = $"{++_automationRequestNumber:D4}";
        var replyPath = ClientAutomationSystem.ReplyDirectory / (requestStem + ClientAutomationSystem.ReplyExtension);

        await client.WaitPost(() => {
            using var writer = new StreamWriter(userData.Open(ClientAutomationSystem.RequestDirectory / (requestStem + ClientAutomationSystem.RequestExtension), FileMode.Create), Encoding.UTF8);
            writer.Write(request);
        });
        await WaitUntilSynced(client, server, () => userData.Exists(replyPath));

        string reply = string.Empty;
        await client.WaitPost(() => {
            using var reader = new StreamReader(userData.Open(replyPath, FileMode.Open), Encoding.UTF8);
            reply = reader.ReadToEnd();
        });
        return reply;
    }
}
