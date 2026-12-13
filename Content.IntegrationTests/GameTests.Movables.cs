using System.Threading.Tasks;
using NUnit.Framework;
using OpenDreamRuntime;
using OpenDreamRuntime.Map;
using OpenDreamRuntime.Objects;
using OpenDreamRuntime.Objects.Types;
using OpenDreamRuntime.Procs;

namespace Content.IntegrationTests;

public sealed partial class GameTests {
    [Test]
    public async Task IdenticalMovablesShareOneAppearance() {
        var (_, server) = await Pair;
        await server.WaitAssertion(() => {
            var objectTree = server.ResolveDependency<DreamObjectTree>();
            server.ResolveDependency<IDreamMapManager>().TryGetTurfAt((2, 2), 1, out var turf);

            var first = Spawn(objectTree, "/obj", turf);
            var second = Spawn(objectTree, "/obj", turf);

            Assert.That(first.SpriteComponent.Appearance, Is.Not.Null);
            Assert.That(second.SpriteComponent.Appearance, Is.SameAs(first.SpriteComponent.Appearance));
        });
    }

    private static DreamObjectMovable Spawn(DreamObjectTree objectTree, string type, DreamObjectAtom loc) {
        var movable = objectTree.CreateObject<DreamObjectMovable>(objectTree.GetTreeEntry(type));
        movable.InitSpawn(new DreamProcArguments([new DreamValue(loc)]));
        return movable;
    }
}
