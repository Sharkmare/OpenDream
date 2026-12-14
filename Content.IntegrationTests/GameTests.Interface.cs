using System.Threading.Tasks;
using NUnit.Framework;
using OpenDreamClient.Interface;
using OpenDreamClient.Interface.Controls;

namespace Content.IntegrationTests;

public sealed partial class GameTests {
    [Test]
    public async Task SkinWindowWithoutMacroSetLoads() {
        var (client, _) = await Pair;
        var interfaceManager = client.ResolveDependency<IDreamInterfaceManager>();

        await WaitUntil(client, () => interfaceManager.DefaultWindow != null);
        await client.WaitAssertion(() => {
            Assert.That(interfaceManager.DefaultWindow!.Id.AsRaw(), Is.EqualTo("mainwindow"));
            var mapWindow = interfaceManager.FindElementWithId("mapwindow") as ControlWindow;
            Assert.That(mapWindow, Is.Not.Null);
            Assert.That(mapWindow!.Macro, Is.Null, "mapwindow names no macro set");
        });
    }
}
