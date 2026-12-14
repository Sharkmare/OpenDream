using System.Numerics;
using System.Threading.Tasks;
using NUnit.Framework;
using OpenDreamClient.Interface.Controls.UI;
using Robust.Client.UserInterface;
using Robust.Shared.Utility;

namespace Content.IntegrationTests;

public sealed partial class GameTests {
    private const int OutputProbeLines = 40;

    [Test]
    public async Task OutputControlKeepsNewestLineInView() {
        var (client, _) = await Pair;
        var userInterface = client.ResolveDependency<IUserInterfaceManager>();
        OutputControl output = default!;

        await client.WaitPost(() => {
            output = new OutputControl();
            userInterface.StateRoot.AddChild(output);
            output.SetSize = new Vector2(200, 100);
        });

        for (var lineNumber = 1; lineNumber <= OutputProbeLines; lineNumber++)
            await AddOutputLine(client, output, $"line {lineNumber}");

        await client.WaitAssertion(() => {
            Assert.That(output.ScrollOffset, Is.GreaterThan(0), "the lines overflow the control");
            Assert.That(output.IsShowingNewestLine, Is.True, "after the output overflows");
            output.ScrollOffset = 0;
        });

        await client.WaitRunTicks(1);
        await AddOutputLine(client, output, "after scrolling up");
        await client.WaitAssertion(() => {
            Assert.That(output.ScrollOffset, Is.EqualTo(0), "a reader who scrolled up keeps their place");
            userInterface.StateRoot.RemoveChild(output);
        });
    }

    private static async Task AddOutputLine(Robust.UnitTesting.RobustIntegrationTest.ClientIntegrationInstance client, OutputControl output, string line) {
        await client.WaitPost(() => output.AddMessage(FormattedMessage.FromUnformatted(line)));
        await client.WaitRunTicks(1);
    }
}
