using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using OpenDreamRuntime;
using OpenDreamRuntime.Objects;

namespace Content.Tests;

[TestFixture]
public sealed class DreamObjectVariablesTests {
    private const int VariableCount = 40;

    [TestCase(2)]
    [TestCase(5)]
    [TestCase(16)]
    [TestCase(64)]
    public void KeepsEveryValueAtAnyArrayLimit(int arrayLimit) {
        var defaultLimit = DreamObjectVariables.MaxArrayEntries;
        DreamObjectVariables.MaxArrayEntries = arrayLimit;
        try {
            DreamObjectVariables variables = default;
            for (var index = 0; index < VariableCount; index++) {
                Assert.That(variables.Set($"var{index}", new DreamValue(index), out _), Is.False, $"var{index} reported as already set");

                for (var earlier = 0; earlier <= index; earlier++) {
                    // A different string instance, as a proc's lookup would use
                    var lookupName = new string($"var{earlier}".AsSpan());
                    Assert.That(variables.TryGetValue(lookupName, out var stored), Is.True, $"var{earlier} lost after setting var{index}");
                    Assert.That(stored.UnsafeGetValueAsFloat(), Is.EqualTo(earlier));
                }
            }

            for (var index = 0; index < VariableCount; index++) {
                Assert.That(variables.Set($"var{index}", new DreamValue(index + 1000), out var replaced), Is.True);
                Assert.That(replaced.UnsafeGetValueAsFloat(), Is.EqualTo(index));
            }

            Assert.That(variables.TryGetValue("var7", out var overwritten), Is.True);
            Assert.That(overwritten.UnsafeGetValueAsFloat(), Is.EqualTo(1007));
            Assert.That(variables.TryGetValue("missing", out _), Is.False);
        } finally {
            DreamObjectVariables.MaxArrayEntries = defaultLimit;
        }
    }

    [Test]
    public void SkipsOnlyUnsetValuesIdenticalToTheDefault() {
        var defaults = new Dictionary<string, DreamValue> { ["number"] = new(5), ["zero"] = new(0), ["text"] = new("five") };
        DreamObjectVariables variables = default;

        Assert.That(variables.Set("number", new DreamValue(5), defaults, out _), Is.EqualTo(VariableSetOutcome.SkippedDefault));
        Assert.That(variables.Set("text", new DreamValue(new string("five".AsSpan())), defaults, out _), Is.EqualTo(VariableSetOutcome.SkippedDefault));
        Assert.That(variables.TryGetValue("number", out _), Is.False);
        Assert.That(variables.Set("zero", new DreamValue(-0f), defaults, out _), Is.EqualTo(VariableSetOutcome.Added));
        Assert.That(variables.Set("undeclared", new DreamValue(5), defaults, out _), Is.EqualTo(VariableSetOutcome.Added));

        Assert.That(variables.Set("number", new DreamValue(6), defaults, out _), Is.EqualTo(VariableSetOutcome.Added));
        Assert.That(variables.Set("number", new DreamValue(5), defaults, out var replaced), Is.EqualTo(VariableSetOutcome.Replaced));
        Assert.That(replaced.UnsafeGetValueAsFloat(), Is.EqualTo(6));
        Assert.That(variables.TryGetValue("number", out var stored), Is.True);
        Assert.That(stored.UnsafeGetValueAsFloat(), Is.EqualTo(5));
    }

    [Test]
    public void ArrayHoldsExactlyTheSetVariables() {
        var storage = typeof(DreamObjectVariables).GetField("_storage", BindingFlags.NonPublic | BindingFlags.Instance)!;
        object boxed = default(DreamObjectVariables);
        for (var count = 1; count <= DreamObjectVariables.MaxArrayEntries + 1; count++) {
            var variables = (DreamObjectVariables)boxed;
            variables.Set($"var{count}", new DreamValue(count), out _);
            boxed = variables;
            var stored = storage.GetValue(boxed);
            if (count <= DreamObjectVariables.MaxArrayEntries)
                Assert.That(((Array)stored!).Length, Is.EqualTo(count));
            else
                Assert.That(stored, Is.InstanceOf<Dictionary<string, DreamValue>>());
        }
    }
}
