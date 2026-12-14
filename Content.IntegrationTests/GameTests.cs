using System.Threading.Tasks;
using Robust.UnitTesting;
using NUnit.Framework;
using OpenDreamRuntime;
using OpenDreamShared;

namespace Content.IntegrationTests;
[TestFixture]
[NonParallelizable]
public sealed partial class GameTests : ContentIntegrationTest {
    // The native BYOND API can only start once per process, so every test in this fixture shares one server
    private Task<(ClientIntegrationInstance Client, ServerIntegrationInstance Server)> _pair;

    private Task<(ClientIntegrationInstance Client, ServerIntegrationInstance Server)> Pair => _pair ??= StartConnectedServerClientPair(new ClientContentIntegrationOption {
        CVarOverrides = { [OpenDreamCVars.Automation.Name] = "true" }
    });

    /// <summary>
    /// Tests to make sure the IntegrationTest project does not runtime.
    /// </summary>
    [Test]
    public async Task NoRuntimesTest() {
        var (client, server) = await Pair;
        await RunTicksSync(client, server, 1000);
        Assert.That(server.IsAlive);
        var manager = server.ResolveDependency<DreamManager>();
        if(manager.LastDMException is not null) {
            Assert.Fail($"Runtime occurred on server boot: {manager.LastDMException}");
        }
    }
}
