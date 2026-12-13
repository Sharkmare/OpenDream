using System.Runtime.InteropServices;

namespace OpenDreamRuntime.Objects;

public enum VariableSetOutcome {
    Added,
    Replaced,
    SkippedDefault
}

/// <summary>The variables an object has set on itself, in an exactly sized array while there are few and a dictionary once there are many</summary>
public struct DreamObjectVariables {
    /// <summary>How many variables an object keeps in its array before moving them to a dictionary, settable so a server can tune it</summary>
    public static int MaxArrayEntries { get; set; } = 32;

    private struct Entry {
        public string Name;
        public DreamValue Value;
    }

    // Either an Entry[] or a Dictionary<string, DreamValue>, so objects keep a single reference field
    private object? _storage;

    public readonly bool TryGetValue(string name, out DreamValue value) {
        switch (_storage) {
            case Entry[] entries:
                foreach (ref readonly var entry in entries.AsSpan()) {
                    if (entry.Name == name) {
                        value = entry.Value;
                        return true;
                    }
                }

                break;
            case Dictionary<string, DreamValue> dictionary:
                return dictionary.TryGetValue(name, out value);
        }

        value = default;
        return false;
    }

    /// <summary>Stores a value, returning true and the value it replaced if the variable was already set</summary>
    public bool Set(string name, DreamValue value, out DreamValue replaced) {
        return Set(name, value, null, out replaced) == VariableSetOutcome.Replaced;
    }

    /// <summary>Stores a value unless the variable is unset and the value is identical to its entry in <paramref name="defaults"/></summary>
    public VariableSetOutcome Set(string name, DreamValue value, Dictionary<string, DreamValue>? defaults, out DreamValue replaced) {
        if (_storage is Dictionary<string, DreamValue> dictionary) {
            if (dictionary.TryGetValue(name, out replaced)) {
                dictionary[name] = value;
                return VariableSetOutcome.Replaced;
            }

            if (IsDefault(name, value, defaults))
                return VariableSetOutcome.SkippedDefault;

            dictionary[name] = value;
            return VariableSetOutcome.Added;
        }

        var entries = (Entry[]?)_storage ?? [];
        for (var index = 0; index < entries.Length; index++) {
            ref var entry = ref entries[index];
            if (entry.Name == name) {
                replaced = entry.Value;
                entry.Value = value;
                return VariableSetOutcome.Replaced;
            }
        }

        replaced = default;
        if (IsDefault(name, value, defaults))
            return VariableSetOutcome.SkippedDefault;

        if (entries.Length < MaxArrayEntries) {
            Array.Resize(ref entries, entries.Length + 1);
            entries[^1] = new Entry { Name = name, Value = value };
            _storage = entries;
        } else {
            var promoted = new Dictionary<string, DreamValue>(entries.Length * 2);
            foreach (var entry in entries)
                promoted[entry.Name] = entry.Value;

            promoted[name] = value;
            _storage = promoted;
        }

        return VariableSetOutcome.Added;
    }

    private static bool IsDefault(string name, DreamValue value, Dictionary<string, DreamValue>? defaults) {
        return defaults != null && defaults.TryGetValue(name, out var defaultValue) && IsIdentical(defaultValue, value);
    }

    // Floats compare by bits so -0 and NaN payloads are kept as written
    private static bool IsIdentical(DreamValue first, DreamValue second) {
        if (first.Type != second.Type)
            return false;

        return first.Type == DreamValue.DreamValueType.Float
            ? BitConverter.SingleToInt32Bits(first.UnsafeGetValueAsFloat()) == BitConverter.SingleToInt32Bits(second.UnsafeGetValueAsFloat())
            : first.Equals(second);
    }

    public void Clear() {
        switch (_storage) {
            case Entry[] entries:
                foreach (ref readonly var entry in entries.AsSpan())
                    entry.Value.DecRef();

                break;
            case Dictionary<string, DreamValue> dictionary:
                foreach (var storedValue in dictionary.Values)
                    storedValue.DecRef();

                break;
        }

        _storage = null;
    }
}
