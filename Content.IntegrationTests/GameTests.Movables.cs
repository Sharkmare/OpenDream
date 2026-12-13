using System.Threading.Tasks;
using NUnit.Framework;
using OpenDreamRuntime;
using OpenDreamRuntime.Map;
using OpenDreamRuntime.Objects;
using OpenDreamRuntime.Objects.Types;
using OpenDreamRuntime.Procs;
using Robust.Server.GameObjects;
using Robust.Shared.GameObjects;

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

            Assert.That(first.SpriteComponent!.Appearance, Is.Not.Null);
            Assert.That(second.SpriteComponent!.Appearance, Is.SameAs(first.SpriteComponent.Appearance));
            Assert.That(second.Appearance, Is.SameAs(first.Appearance));
        });
    }

    [Test]
    public async Task MovableGetsAnEntityOnlyWhenNeeded() {
        var (_, server) = await Pair;
        await server.WaitAssertion(() => {
            var objectTree = server.ResolveDependency<DreamObjectTree>();
            var transforms = server.ResolveDependency<IEntityManager>().System<TransformSystem>();
            server.ResolveDependency<IDreamMapManager>().TryGetTurfAt((2, 2), 1, out var turf);

            var box = Spawn(objectTree, "/obj", turf);
            var held = Spawn(objectTree, "/obj", box);
            var loose = Spawn(objectTree, "/obj", null);
            var mob = Spawn(objectTree, "/mob", null);
            var carried = Spawn(objectTree, "/obj", mob);

            Assert.That(box.HasEntity, Is.True, "on a turf");
            Assert.That(held.HasEntity, Is.False, "inside an object");
            Assert.That(loose.HasEntity, Is.False, "in nullspace");
            Assert.That(mob.HasEntity, Is.True, "a mob");
            Assert.That(carried.HasEntity, Is.True, "inside a mob");

            var heldEntity = held.Entity;
            Assert.That(held.HasEntity, Is.True, "after being asked for");
            Assert.That(transforms.GetParentUid(heldEntity), Is.EqualTo(box.Entity));
            Assert.That(held.SpriteComponent!.Appearance, Is.SameAs(held.Appearance));

            loose.SetLoc(turf);
            Assert.That(loose.HasEntity, Is.True, "moved onto a turf");
            Assert.That(transforms.GetWorldPosition(loose.Entity), Is.EqualTo(new System.Numerics.Vector2(2, 2)));

            foreach (var movable in new[] { carried, mob, loose, held, box })
                movable.Delete();
        });
    }

    private static DreamObjectMovable Spawn(DreamObjectTree objectTree, string type, DreamObjectAtom loc) {
        var movable = objectTree.CreateObject<DreamObjectMovable>(objectTree.GetTreeEntry(type));
        movable.InitSpawn(new DreamProcArguments([new DreamValue(loc)]));
        return movable;
    }
}
