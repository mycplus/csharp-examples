using System;
using System.Collections.Generic;
using System.IO;
using MyCPlus.HashTable.Chain;
using MyCPlus.HashTable.Open;

namespace MyCPlus.HashTable.Tests;

// Dependency-free tests: dotnet run --project tests/MapTests
public static class Program
{
    private static int s_failures;
    private static int s_checks;

    private static void Check(bool ok, string what)
    {
        s_checks++;
        if (!ok)
        {
            Console.Error.WriteLine($"CHECK failed: {what}");
            s_failures++;
        }
    }

    private static ulong s_state = 88172645463325252UL;

    private static ulong NextRand()
    {
        s_state ^= s_state << 13;
        s_state ^= s_state >> 7;
        s_state ^= s_state << 17;
        return s_state;
    }

    // Boundary values appear on purpose: the maps must store any int, including
    // the extremes, zero and a value that is already present.
    private static int NextValue(ulong r)
    {
        return (r % 19) switch
        {
            0 => int.MinValue,
            1 => int.MaxValue,
            2 => 0,
            3 => -1,
            _ => (int)(r % 100_000) - 50_000,
        };
    }

    private static string RandomStringKey(ulong r)
    {
        return (r % 11) switch
        {
            0 => "",
            1 => "alice",
            2 => "bob",
            _ => "key" + (r % 200),
        };
    }

    private static int RandomIntKey(ulong r)
    {
        return (r % 23) switch
        {
            0 => int.MinValue,
            1 => int.MaxValue,
            2 => 0,
            3 => -1,
            _ => (int)(r % 400) - 200,
        };
    }

    private static int ExpectedCapacity(int live)
    {
        int capacity = 8;
        while (live > (capacity * 3) / 4)
            capacity *= 2;
        return capacity;
    }

    private static void CheckEmptyMaps()
    {
        var chain = new ChainMap<string, int>();
        Check(chain.Count == 0 && chain.Capacity == 8, "ChainMap: empty map size and capacity");
        Check(!chain.TryGet("missing", out int chainValue) && chainValue == 0,
              "ChainMap: miss returns false and the default value");
        Check(!chain.Remove("missing"), "ChainMap: remove of an absent key");
        Check(!chain.ContainsKey("missing"), "ChainMap: contains of an absent key");

        var open = new OpenMap<int, int>();
        Check(open.Count == 0 && open.Capacity == 8, "OpenMap: empty map size and capacity");
        Check(!open.TryGet(7, out int openValue) && openValue == 0,
              "OpenMap: miss returns false and the default value");
        Check(!open.Remove(7), "OpenMap: remove of an absent key");
        Check(!open.ContainsKey(7), "OpenMap: contains of an absent key");
    }

    private static void CheckGrowthPolicy(string name, Func<int> count, Func<int> capacity,
                                          Action<int, int> put)
    {
        Check(count() == 0 && capacity() == 8, $"{name}: empty map starts at capacity 8");
        int previous = capacity();
        int resizes = 0;
        for (int key = 0; key < 193; key++)
        {
            put(key, key);
            Check(count() == key + 1, $"{name}: size after each new key");
            Check(capacity() == ExpectedCapacity(count()), $"{name}: capacity follows the 3/4 rule");
            if (capacity() != previous)
            {
                Check(capacity() == previous * 2, $"{name}: capacity doubles on a resize");
                resizes++;
                previous = capacity();
            }
        }
        Check(resizes == 6, $"{name}: six resizes from 8 to 512");
        Check(capacity() == 512, $"{name}: capacity 512 for 193 live entries");
    }

    private static void CheckGrowth()
    {
        var chain = new ChainMap<int, int>();
        CheckGrowthPolicy("ChainMap", () => chain.Count, () => chain.Capacity, chain.Put);

        var open = new OpenMap<int, int>();
        CheckGrowthPolicy("OpenMap", () => open.Count, () => open.Capacity, open.Put);
    }

    private static void CheckUpdatesDoNotGrow()
    {
        var chain = new ChainMap<string, int>();
        var open = new OpenMap<string, int>();
        for (int i = 0; i < 6; i++)
        {
            chain.Put("key" + i, i);
            open.Put("key" + i, i);
        }
        Check(chain.Capacity == 8 && open.Capacity == 8, "updates: capacity 8 at six live entries");
        for (int i = 0; i < 1_000; i++)
        {
            string key = "key" + (i % 6);
            chain.Put(key, i);
            open.Put(key, i);
        }
        Check(chain.Capacity == 8 && open.Capacity == 8, "updates: 1,000 updates never grow");
        Check(chain.Count == 6 && open.Count == 6, "updates: duplicate updates keep the size");
        Check(chain.TryGet("key3", out int chainValue) && chainValue == 999,
              "updates: ChainMap keeps the last value");
        Check(open.TryGet("key3", out int openValue) && openValue == 999,
              "updates: OpenMap keeps the last value");
    }

    private static void ThrowsNullArgument(string name, Action action)
    {
        try
        {
            action();
            Check(false, $"{name}: expected ArgumentNullException");
        }
        catch (ArgumentNullException)
        {
        }
    }

    private static void CheckNullArguments()
    {
        var chain = new ChainMap<string, string>();
        ThrowsNullArgument("ChainMap.Put null key", () => chain.Put(null!, "value"));
        ThrowsNullArgument("ChainMap.Put null value", () => chain.Put("key", null!));
        ThrowsNullArgument("ChainMap.TryGet null key", () => chain.TryGet(null!, out _));
        ThrowsNullArgument("ChainMap.Remove null key", () => chain.Remove(null!));
        ThrowsNullArgument("ChainMap.ContainsKey null key", () => chain.ContainsKey(null!));

        var open = new OpenMap<string, string>();
        ThrowsNullArgument("OpenMap.Put null key", () => open.Put(null!, "value"));
        ThrowsNullArgument("OpenMap.Put null value", () => open.Put("key", null!));
        ThrowsNullArgument("OpenMap.TryGet null key", () => open.TryGet(null!, out _));
        ThrowsNullArgument("OpenMap.Remove null key", () => open.Remove(null!));
        ThrowsNullArgument("OpenMap.ContainsKey null key", () => open.ContainsKey(null!));
    }

    // Random put, get, remove and contains operations checked against
    // Dictionary<string, int>, on a key pool small enough that duplicate
    // updates, removals of absent keys and reinsertions are common.
    private static void DifferentialChainMap()
    {
        var map = new ChainMap<string, int>();
        var model = new Dictionary<string, int>(StringComparer.Ordinal);

        // 200 distinct keys take the table from 8 to 512 buckets: six resizes.
        for (int i = 0; i < 200; i++)
        {
            map.Put("key" + i, i);
            model["key" + i] = i;
        }
        Check(map.Count == model.Count, "ChainMap: size after the prefill");
        Check(map.Capacity == 512, "ChainMap: five resizes during the prefill");

        for (int i = 0; i < 100_000; i++)
        {
            ulong r = NextRand();
            string key = RandomStringKey(r);
            switch (r % 5)
            {
                case 0:
                case 1:
                {
                    int value = NextValue(r);
                    map.Put(key, value);
                    model[key] = value;
                    Check(map.TryGet(key, out int stored) && stored == value,
                          "ChainMap: put stores the value");
                    break;
                }
                case 2:
                {
                    bool ours = map.Remove(key);
                    bool theirs = model.Remove(key);
                    Check(ours == theirs, "ChainMap: remove matches Dictionary");
                    break;
                }
                case 3:
                {
                    bool found = map.TryGet(key, out int actual);
                    bool expected = model.TryGetValue(key, out int wanted);
                    Check(found == expected, "ChainMap: get found matches Dictionary");
                    if (found && expected)
                        Check(actual == wanted, "ChainMap: get value matches Dictionary");
                    break;
                }
                default:
                {
                    Check(map.ContainsKey(key) == model.ContainsKey(key),
                          "ChainMap: contains matches Dictionary");
                    break;
                }
            }
            Check(map.Count == model.Count, "ChainMap: size matches Dictionary");
            Check(map.Count * 4 <= map.Capacity * 3, "ChainMap: live entries stay at or below 3/4");
        }

        // Churn: remove a third of the keys, then insert 100 fresh ones. The
        // fresh keys force new chains and a second resize above 256 buckets.
        for (int i = 0; i < 200; i += 3)
        {
            string key = "key" + i;
            Check(map.Remove(key) == model.Remove(key), "ChainMap: churn remove");
        }
        for (int i = 0; i < 100; i++)
        {
            map.Put("churn" + i, i);
            model["churn" + i] = i;
        }
        Check(map.Count == model.Count, "ChainMap: size after churn");
        foreach (KeyValuePair<string, int> pair in model)
        {
            Check(map.TryGet(pair.Key, out int value) && value == pair.Value,
                  "ChainMap: every live key is found after churn");
        }

        // A key that was just removed must be missing, then come back on put.
        Check(map.Remove("churn0"), "ChainMap: remove a live fresh key");
        _ = model.Remove("churn0");
        Check(!map.ContainsKey("churn0"), "ChainMap: removed key is missing");
        Check(!map.TryGet("churn0", out _), "ChainMap: removed key get is missing");
        map.Put("churn0", -7);
        model["churn0"] = -7;
        Check(map.ContainsKey("churn0"), "ChainMap: reinserted key is present");

        // Drain: the size must fall to zero and every key must report missing.
        foreach (string key in new List<string>(model.Keys))
        {
            Check(map.Remove(key), "ChainMap: drain remove");
        }
        Check(map.Count == 0, "ChainMap: size after the drain");
        Check(!map.TryGet("key0", out _), "ChainMap: drained get is missing");
        Check(!map.ContainsKey("churn0"), "ChainMap: drained contains is false");
    }

    // The same differential test for OpenMap with int keys, so boundary values
    // and the integer hash function are covered. Removals leave tombstones that
    // the churn phase keeps reusing until the next rehash.
    private static void DifferentialOpenMap()
    {
        var map = new OpenMap<int, int>();
        var model = new Dictionary<int, int>();

        // 200 distinct keys take the table from 8 to 512 slots: six resizes.
        for (int i = 0; i < 200; i++)
        {
            map.Put(i, i);
            model[i] = i;
        }
        Check(map.Count == model.Count, "OpenMap: size after the prefill");
        Check(map.Capacity == 512, "OpenMap: five resizes during the prefill");

        for (int i = 0; i < 100_000; i++)
        {
            ulong r = NextRand();
            int key = RandomIntKey(r);
            switch (r % 5)
            {
                case 0:
                case 1:
                {
                    int value = NextValue(r);
                    map.Put(key, value);
                    model[key] = value;
                    Check(map.TryGet(key, out int stored) && stored == value,
                          "OpenMap: put stores the value");
                    break;
                }
                case 2:
                {
                    bool ours = map.Remove(key);
                    bool theirs = model.Remove(key);
                    Check(ours == theirs, "OpenMap: remove matches Dictionary");
                    break;
                }
                case 3:
                {
                    bool found = map.TryGet(key, out int actual);
                    bool expected = model.TryGetValue(key, out int wanted);
                    Check(found == expected, "OpenMap: get found matches Dictionary");
                    if (found && expected)
                        Check(actual == wanted, "OpenMap: get value matches Dictionary");
                    break;
                }
                default:
                {
                    Check(map.ContainsKey(key) == model.ContainsKey(key),
                          "OpenMap: contains matches Dictionary");
                    break;
                }
            }
            Check(map.Count == model.Count, "OpenMap: size matches Dictionary");
            Check(map.Count * 4 <= map.Capacity * 3, "OpenMap: live entries stay at or below 3/4");
            Check((map.Count + map.Tombstones) * 4 <= map.Capacity * 3,
                  "OpenMap: live entries plus tombstones stay at or below 3/4");
        }

        // Churn: remove every second prefilled key, then insert 300 fresh keys.
        // Inserts must probe past tombstones or reuse them, and each rehash must
        // keep every live key findable.
        for (int i = 0; i < 200; i += 2)
        {
            Check(map.Remove(i) == model.Remove(i), "OpenMap: churn remove");
        }
        for (int i = 0; i < 300; i++)
        {
            int key = 1_000 + i;
            map.Put(key, i);
            model[key] = i;
        }
        Check(map.Count == model.Count, "OpenMap: size after churn");
        foreach (KeyValuePair<int, int> pair in model)
        {
            Check(map.TryGet(pair.Key, out int value) && value == pair.Value,
                  "OpenMap: every live key is found after churn");
        }

        // Remove a spread of the fresh keys and confirm they are missing.
        for (int i = 0; i < 300; i += 7)
        {
            int key = 1_000 + i;
            Check(map.Remove(key) == model.Remove(key), "OpenMap: remove a fresh key");
        }
        Check(!map.ContainsKey(1_000), "OpenMap: removed fresh key is missing");
        Check(!map.TryGet(1_000, out _), "OpenMap: removed fresh key get is missing");

        // Drain the table: every tombstone is walked and the size ends at zero.
        foreach (int key in new List<int>(model.Keys))
        {
            Check(map.Remove(key), "OpenMap: drain remove");
        }
        Check(map.Count == 0, "OpenMap: size after the drain");
        Check(!map.TryGet(1, out _), "OpenMap: drained get is missing");
    }

    private static void CheckTombstones()
    {
        // Capacity 8: keys 0 to 5 fill six slots, which is the 3/4 threshold.
        var map = new OpenMap<int, int>();
        for (int key = 0; key < 6; key++)
            map.Put(key, key);
        Check(map.Count == 6 && map.Capacity == 8, "tombstone: six live entries at capacity 8");

        // Remove four of them. Lookups of the keys that were probed past those
        // slots must still find them.
        for (int key = 2; key <= 5; key++)
            Check(map.Remove(key), "tombstone: remove a live key");
        Check(map.Count == 2 && map.Capacity == 8, "tombstone: removals do not change capacity");

        Check(map.Tombstones == 4, "tombstone: four removals leave four tombstones");

        // Tombstones count toward the threshold: 2 live + 4 tombstones + 1 = 7
        // is over 6, so inserting key 6 rebuilds at the same size first.
        map.Put(6, 6);
        Check(map.Count == 3 && map.Capacity == 8, "tombstone: rebuilt in place, not doubled");
        Check(map.Tombstones == 0, "tombstone: the rebuild drops every tombstone");
        Check(!map.TryGet(2, out _) && !map.TryGet(5, out _), "tombstone: removed keys stay missing");

        // Three more keys reach the live threshold of 6 at capacity 8; the
        // seventh live entry doubles the table.
        map.Put(7, 7);
        map.Put(100, 100);
        map.Put(101, 101);
        Check(map.Count == 6 && map.Capacity == 8, "tombstone: sixth live entry at capacity 8");
        map.Put(102, 102);
        Check(map.Capacity == 16, "tombstone: seventh live entry doubles the capacity");
        foreach (int key in new[] { 0, 1, 6, 7, 100, 101, 102 })
        {
            Check(map.TryGet(key, out int value) && value == key,
                  "tombstone: live key survives the rehash");
        }

        // Removing one key and inserting a different one, 10,000 times at a
        // fixed live count, keeps live entries plus tombstones at or under 3/4.
        var churn = new OpenMap<int, int>();
        for (int key = 0; key < 5; key++)
            churn.Put(key, key);
        bool bounded = true;
        for (int key = 5; key < 10005; key++)
        {
            churn.Remove(key - 5);
            churn.Put(key, key);
            bounded &= (churn.Count + churn.Tombstones) * 4 <= churn.Capacity * 3;
        }
        Check(bounded, "churn: live entries plus tombstones stay at or under 3/4");
        Check(churn.Capacity == 8 && churn.Count == 5, "churn: capacity 8 and five live entries");
        Check(!churn.TryGet(0, out _), "churn: the oldest key is missing");
    }

    private static void CheckProbingWraps()
    {
        var map = new OpenMap<int, int>();
        map.Put(7, 7);
        map.Put(15, 15);
        map.Put(23, 23);   // all three probe from slot 7, wrapping modulo 8
        Check(map.TryGet(23, out int found) && found == 23, "wrap: probe wraps modulo capacity");
        Check(map.Remove(15), "wrap: remove the middle key");
        Check(map.TryGet(23, out found) && found == 23, "wrap: lookup probes past a tombstone");
        Check(!map.TryGet(15, out _), "wrap: removed key is missing");
    }

    private static void DemoPrintsTheContract(string name, Action demo)
    {
        TextWriter original = Console.Out;
        var captured = new StringWriter();
        try
        {
            Console.SetOut(captured);
            demo();
        }
        finally
        {
            Console.SetOut(original);
        }
        string expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name + ".txt"))
            .Replace("\r\n", "\n", StringComparison.Ordinal);
        Check(captured.ToString().Replace("\r\n", "\n", StringComparison.Ordinal) == expected,
              $"{name}: demo output");
    }

    public static int Main()
    {
        CheckEmptyMaps();
        CheckGrowth();
        CheckUpdatesDoNotGrow();
        CheckNullArguments();
        CheckTombstones();
        CheckProbingWraps();
        DifferentialChainMap();
        DifferentialOpenMap();

        DemoPrintsTheContract("chaining", MyCPlus.HashTable.Chain.Program.Main);
        DemoPrintsTheContract("open_addressing", MyCPlus.HashTable.Open.Program.Main);

        if (s_failures != 0)
        {
            Console.Error.WriteLine($"{s_failures} check(s) failed");
            return 1;
        }
        Console.WriteLine($"hash table: all tests passed ({s_checks} checks)");
        return 0;
    }
}
