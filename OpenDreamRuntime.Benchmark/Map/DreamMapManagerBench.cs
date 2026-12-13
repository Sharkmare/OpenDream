using OpenDreamRuntime.Procs;
using Robust.Shared.Analyzers;

namespace OpenDreamRuntime.Benchmark.Map;

/// <summary>Adding a z-level of 100x100 turfs, which never shrinks back because a lowered maxz keeps its map id reserved</summary>
[Virtual]
[MemoryDiagnoser]
[WarmupCount(1)]
[IterationCount(10)]
[InvocationCount(1, 1)]
public class DreamMapManagerBench : RuntimeBench {
    private DreamProc _addZLevel = default!;

    [GlobalSetup]
    public void Setup() => _addZLevel = GlobalProc("bench_add_z_level");

    [Benchmark]
    public void AddZLevel() => CallOnWorld(_addZLevel);
}
