using OpenDreamRuntime.Objects;
using OpenDreamRuntime.Procs;
using OpenDreamShared;
using Robust.Server;
using Robust.Shared.Analyzers;
using Robust.Shared.IoC;
using Robust.UnitTesting;

namespace OpenDreamRuntime.Benchmark;

/// <summary>Base for benchmarks that need a running world, run in process because the engine looks for Resources at a fixed depth below bin/</summary>
[InProcess]
[Virtual]
public class RuntimeBench : RobustIntegrationTest {
    private static readonly string Environment = Path.Join(AppContext.BaseDirectory, "DMProject", "environment.dme");

    // The engine can only start once per process, so every benchmark shares one world
    private static ServerIntegrationInstance? _sharedServer;

    protected ServerIntegrationInstance Server => _sharedServer ??= StartWorld();
    protected DreamObjectTree ObjectTree => Server.ResolveDependency<DreamObjectTree>();

    /// <summary>Looks up a global proc of the DM environment and lets this thread run it, since procs resolve engine services through per-thread IoC</summary>
    protected DreamProc GlobalProc(string name) {
        IoCManager.InitThread(Server.InstanceDependencyCollection, replaceExisting: true);
        return ObjectTree.TryGetGlobalProc(name, out var proc) ? proc : throw new InvalidOperationException($"No global proc {name}");
    }

    protected void CallOnWorld(DreamProc proc) =>
        DreamThread.Run(proc, Server.ResolveDependency<DreamManager>().WorldInstance, null).Dispose();

    private ServerIntegrationInstance StartWorld() {
        var compiler = new DMCompiler.DMCompiler();
        if (!compiler.Compile(new() { Files = [Environment], StoreMessages = true }))
            throw new InvalidOperationException("Benchmark DM environment failed to compile: " + string.Join("\n", compiler.CompilerMessages));

        var options = new ServerIntegrationOptions {
            Options = new ServerOptions { LoadConfigAndUserData = false, LoadContentResources = true },
            ContentStart = true,
            LoadTestAssembly = false,
            ContentAssemblies = [typeof(OpenDreamShared.EntryPoint).Assembly, typeof(EntryPoint).Assembly]
        };
        options.CVarOverrides[OpenDreamCVars.JsonPath.Name] = Path.ChangeExtension(Environment, "json");

        var server = StartServer(options);
        server.WaitIdleAsync().Wait();
        return server;
    }
}
