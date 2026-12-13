using System.Threading.Tasks;
using NUnit.Framework;
using OpenDreamRuntime;
using OpenDreamRuntime.Objects;
using OpenDreamRuntime.Objects.Types;
using OpenDreamRuntime.Procs;
using OpenDreamShared.Dream;

namespace Content.IntegrationTests;

public sealed partial class GameTests {
    [Test]
    public async Task ImagesShareAppearancesAndCreateEntitiesAndListsOnlyWhenNeeded() {
        var (_, server) = await Pair;
        await server.WaitAssertion(() => {
            var objectTree = server.ResolveDependency<DreamObjectTree>();
            var overlaysField = typeof(DreamObjectImage).GetField("_overlays", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            var first = SpawnImage(objectTree, "/image");
            var second = SpawnImage(objectTree, "/image");
            var firstMutable = SpawnImage(objectTree, "/mutable_appearance");
            var secondMutable = SpawnImage(objectTree, "/mutable_appearance");

            Assert.That(first.HasEntity, Is.False, "a new image");
            Assert.That(firstMutable.HasEntity, Is.False, "a new mutable appearance");
            Assert.That(overlaysField!.GetValue(first), Is.Null, "a new image's overlays");
            Assert.That(second.Appearance, Is.SameAs(first.Appearance));
            Assert.That(secondMutable.Appearance, Is.SameAs(firstMutable.Appearance));

            first.SetVariable("icon_state", new DreamValue("changed"));
            second.SetVariable("icon_state", new DreamValue("changed"));
            firstMutable.SetVariable("icon_state", new DreamValue("changed"));
            secondMutable.SetVariable("icon_state", new DreamValue("changed"));
            Assert.That(second.Appearance, Is.SameAs(first.Appearance), "after the same edit");
            Assert.That(first.Appearance.IconState, Is.EqualTo("changed"));
            Assert.That(secondMutable.Appearance, Is.SameAs(firstMutable.Appearance), "mutable appearances after the same edit");

            var entity = first.Entity;
            Assert.That(first.HasEntity, Is.True, "after being asked for");
            Assert.That(first.SpriteComponent!.Appearance, Is.SameAs(first.Appearance));
            first.SetVariable("alpha", new DreamValue(100));
            Assert.That(first.SpriteComponent.Appearance, Is.SameAs(first.Appearance), "after an edit with an entity");
            Assert.That(first.Appearance.Alpha, Is.EqualTo(100));
            server.ResolveDependency<AtomManager>().AnimateAppearance(first, System.TimeSpan.Zero, default, 1, default, 0, false, appearance => appearance.Alpha = 30);
            Assert.That(first.Appearance.Alpha, Is.EqualTo(30), "after animate with an entity");
            Assert.That(firstMutable.Entity.IsValid(), Is.False, "a mutable appearance never gets an entity");

            first.GetVariable("overlays").Dispose();
            Assert.That(overlaysField.GetValue(first), Is.Not.Null, "after reading overlays");
            Assert.That(entity.IsValid(), Is.True);

            foreach (var image in new[] { first, second, firstMutable, secondMutable })
                image.Delete();
        });
    }

    private static DreamObjectImage SpawnImage(DreamObjectTree objectTree, string type) {
        var image = objectTree.CreateObject<DreamObjectImage>(objectTree.GetTreeEntry(type));
        image.InitSpawn(new DreamProcArguments([]));
        return image;
    }
}
