using System.Threading.Tasks;
using NUnit.Framework;
using OpenDreamClient;

namespace Content.IntegrationTests;

public sealed partial class GameTests {
    // A real client refuses to load content that fails the sandbox type check, and the test client skips that check
    [Test]
    public async Task ClientAssemblyPassesTheSandboxTypeCheck() {
        var (client, _) = await Pair;
        await client.CheckSandboxed(typeof(EntryPoint).Assembly);
    }
}
