using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using OpenDreamClient;
using OpenDreamShared.Dream;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests;

public sealed partial class GameTests {
    // The server can send a verb's RegisterVerbEvent and then an AllVerbsEvent that already lists it, so the client must take both
    [Test]
    public async Task VerbRegisteredBeforeTheFullVerbListIsKeptOnce() {
        var (client, server) = await Pair;
        var driver = await ClientDriver.Create(client);
        await WaitUntilSynced(client, server, () => driver.KnowsCommand("automation-echo"));

        var verbSystem = client.System<ClientVerbSystem>();
        var eventBus = client.ResolveDependency<IEntityManager>().EventBus;
        var verbsBefore = verbSystem.GetAllVerbs().ToList();
        var lastVerbId = verbsBefore.Count - 1;

        await client.WaitPost(() => {
            eventBus.RaiseEvent(EventSource.Network, new VerbSystem.RegisterVerbEvent(lastVerbId, verbsBefore[lastVerbId]));
            eventBus.RaiseEvent(EventSource.Network, new VerbSystem.AllVerbsEvent(verbsBefore));
        });

        Assert.That(verbSystem.GetAllVerbs(), Is.EqualTo(verbsBefore));
        Assert.That(driver.KnowsCommand("automation-echo"));
    }
}
