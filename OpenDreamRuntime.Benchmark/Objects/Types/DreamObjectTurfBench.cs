using OpenDreamRuntime.Procs;
using Robust.Shared.Analyzers;

namespace OpenDreamRuntime.Benchmark.Objects.Types;

/// <summary>range() and view() over a 15x15 block of the benchmark map</summary>
[Virtual]
[MemoryDiagnoser]
public class DreamObjectTurfBench : RuntimeBench {
    private DreamProc _range = default!, _view = default!;

    [GlobalSetup]
    public void Setup() {
        _range = GlobalProc("bench_range");
        _view = GlobalProc("bench_view");
    }

    [Benchmark]
    public void Range() => CallOnWorld(_range);

    [Benchmark]
    public void View() => CallOnWorld(_view);
}
