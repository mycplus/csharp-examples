using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MyCPlus.Bst.Tests;

// Dependency-free tests: dotnet run --project tests/BstTests
public static class Program
{
    private static int s_failures;
    private static int s_checks;
    private static ulong s_state = 88172645463325252UL;

    private static void Check(bool ok, string what)
    {
        s_checks++;
        if (!ok)
        {
            Console.Error.WriteLine($"CHECK failed: {what}");
            s_failures++;
        }
    }

    private static ulong NextRand()
    {
        s_state ^= s_state << 13;
        s_state ^= s_state >> 7;
        s_state ^= s_state << 17;
        return s_state;
    }

    // The reference model: a SortedSet for membership and the ordered lookups,
    // plus the same keys in a List<int> kept sorted, which gives rank and select
    // a direct answer so the two models can be cross-checked against each other.
    private sealed class Model
    {
        public SortedSet<int> Set { get; } = new();

        public List<int> Sorted { get; } = new();

        public int Count => Set.Count;

        public bool Add(int key)
        {
            if (!Set.Add(key))
                return false;
            Sorted.Insert(~Sorted.BinarySearch(key), key);
            return true;
        }

        public bool Remove(int key)
        {
            if (!Set.Remove(key))
                return false;
            Sorted.RemoveAt(Sorted.BinarySearch(key));
            return true;
        }
    }

    private static BinarySearchTree<int> DemoTree()
    {
        var tree = new BinarySearchTree<int>();
        foreach (int key in new[] { 50, 30, 70, 20, 40, 60, 80, 25 })
            Check(tree.Insert(key), $"demo: insert {key}");
        return tree;
    }

    private static void CheckDemoTree()
    {
        BinarySearchTree<int> tree = DemoTree();
        Check(tree.Count == 8, "demo: size after eight inserts");
        Check(tree.Height() == 3, "demo: height in edges");
        Check(!tree.Insert(40), "demo: duplicate insert returns false");
        Check(!tree.Insert(50), "demo: duplicate root insert returns false");
        Check(tree.Count == 8, "demo: duplicate insert keeps the size");

        Check(tree.TryMin(out int min) && min == 20, "demo: min");
        Check(tree.TryMax(out int max) && max == 80, "demo: max");
        Check(tree.Contains(40) && !tree.Contains(45), "demo: contains");
        Check(tree.TryFloor(45, out int floor) && floor == 40, "demo: floor");
        Check(tree.TryCeiling(45, out int ceiling) && ceiling == 50, "demo: ceiling");
        Check(tree.Rank(40) == 3, "demo: rank 40");
        Check(tree.TrySelect(3, out int selected) && selected == 40, "demo: select is rank-indexed");
        Check(tree.InOrder().SequenceEqual([20, 25, 30, 40, 50, 60, 70, 80]), "demo: in-order");
        Check(tree.TrySuccessor(40, out int next) && next == 50, "demo: successor 40");
        Check(tree.TryPredecessor(40, out int previous) && previous == 30, "demo: predecessor 40");

        Check(tree.Remove(20), "demo: delete 20");
        Check(tree.Count == 7 && tree.InOrder().SequenceEqual([25, 30, 40, 50, 60, 70, 80]),
              "demo: one-child delete");
        Check(tree.Remove(25), "demo: delete 25");
        Check(tree.Count == 6 && tree.InOrder().SequenceEqual([30, 40, 50, 60, 70, 80]),
              "demo: leaf delete");
        Check(tree.Remove(50), "demo: delete 50");
        Check(tree.Count == 5 && tree.InOrder().SequenceEqual([30, 40, 60, 70, 80]),
              "demo: two-child delete keeps the in-order successor");
        Check(!tree.Remove(20), "demo: delete of an absent key");
        Check(!tree.Insert(60), "demo: insert 60 again is a duplicate");
        Check(tree.Count == 5, "demo: duplicate insert keeps the size after deletes");
    }

    private static void CheckDemoPrintsTheContract()
    {
        TextWriter original = Console.Out;
        var captured = new StringWriter();
        try
        {
            Console.SetOut(captured);
            MyCPlus.Bst.Program.Main();
        }
        finally
        {
            Console.SetOut(original);
        }

        string expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ordered.txt"))
            .Replace("\r\n", "\n", StringComparison.Ordinal);
        string actual = captured.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        Check(actual == expected, "demo: prints tests/expected/ordered.txt byte for byte");
        Check(actual.EndsWith('\n') && !actual.EndsWith("\n\n", StringComparison.Ordinal)
              && !actual.Contains('\r') && !actual.Contains("\n\n", StringComparison.Ordinal),
              "demo: LF, one final newline and no blank lines");
    }

    private static void CheckEmptyTree()
    {
        var tree = new BinarySearchTree<int>();
        Check(tree.Count == 0, "empty: size");
        Check(tree.Height() == -1, "empty: height");
        Check(!tree.Contains(0), "empty: contains");
        Check(!tree.Remove(0), "empty: remove");
        Check(!tree.TryMin(out int min) && min == 0, "empty: min absent with the default value");
        Check(!tree.TryMax(out int max) && max == 0, "empty: max absent with the default value");
        Check(!tree.TrySuccessor(0, out _), "empty: successor absent");
        Check(!tree.TryPredecessor(0, out _), "empty: predecessor absent");
        Check(!tree.TryFloor(0, out _), "empty: floor absent");
        Check(!tree.TryCeiling(0, out _), "empty: ceiling absent");
        Check(tree.Rank(0) == 0, "empty: rank is 0");
        Check(!tree.TrySelect(0, out _), "empty: select 0 absent");
        Check(!tree.InOrder().Any(), "empty: in-order is empty");
        Check(tree.Rank(int.MinValue) == 0 && tree.Rank(int.MaxValue) == 0,
              "empty: rank at both extremes");
    }

    private static void CheckSingleNode()
    {
        var tree = new BinarySearchTree<int>();
        Check(tree.Insert(42), "single: insert");
        Check(tree.Count == 1 && tree.Height() == 0, "single: size and height");
        Check(tree.TryMin(out int min) && min == 42, "single: min");
        Check(tree.TryMax(out int max) && max == 42, "single: max");
        Check(!tree.TrySuccessor(42, out _), "single: successor absent");
        Check(!tree.TryPredecessor(42, out _), "single: predecessor absent");
        Check(tree.TryFloor(42, out int floor) && floor == 42, "single: floor of the key");
        Check(tree.TryCeiling(42, out int ceiling) && ceiling == 42, "single: ceiling of the key");
        Check(!tree.TryFloor(41, out _), "single: floor below the key absent");
        Check(!tree.TryCeiling(43, out _), "single: ceiling above the key absent");
        Check(tree.Rank(42) == 0 && tree.Rank(43) == 1 && tree.Rank(41) == 0,
              "single: rank around the key");
        Check(tree.TrySelect(0, out int selected) && selected == 42, "single: select 0 is the minimum");
        Check(!tree.TrySelect(1, out _), "single: select 1 is out of range");
        Check(!tree.TrySelect(-1, out _), "single: select -1 is out of range");
        Check(tree.Remove(42) && tree.Count == 0 && tree.Height() == -1,
              "single: delete the only node");
    }

    private static void CheckBoundaries()
    {
        var tree = new BinarySearchTree<int>();
        foreach (int key in new[] { int.MinValue, -100, 0, int.MaxValue })
            Check(tree.Insert(key), "boundaries: insert");

        Check(tree.Rank(int.MinValue) == 0, "boundaries: rank of the minimum");
        Check(tree.Rank(-100) == 1, "boundaries: rank of the second key");
        Check(tree.Rank(int.MaxValue) == 3, "boundaries: rank of the maximum");
        Check(tree.Rank(int.MaxValue - 1) == 3, "boundaries: rank just below the maximum");
        Check(tree.TrySelect(0, out int first) && first == int.MinValue, "boundaries: select 0");
        Check(tree.TrySelect(1, out int second) && second == -100, "boundaries: select 1");
        Check(tree.TrySelect(3, out int last) && last == int.MaxValue,
              "boundaries: select size - 1 is the maximum");
        Check(!tree.TrySelect(-1, out _), "boundaries: negative select is absent");
        Check(!tree.TrySelect(4, out _), "boundaries: select size is absent");
        Check(!tree.TrySelect(int.MaxValue, out _), "boundaries: a huge select rank is absent");

        Check(!tree.TryPredecessor(int.MinValue, out _), "boundaries: predecessor of the minimum");
        Check(!tree.TrySuccessor(int.MaxValue, out _), "boundaries: successor of the maximum");
        Check(tree.TrySuccessor(int.MinValue, out int afterMin) && afterMin == -100,
              "boundaries: successor of the minimum");
        Check(tree.TryPredecessor(int.MaxValue, out int beforeMax) && beforeMax == 0,
              "boundaries: predecessor of the maximum");
        Check(tree.TryFloor(int.MinValue + 1, out int floor) && floor == int.MinValue,
              "boundaries: floor just above the minimum");
        Check(tree.TryCeiling(int.MaxValue - 1, out int ceiling) && ceiling == int.MaxValue,
              "boundaries: ceiling just below the maximum");
        Check(tree.TryFloor(int.MinValue, out int lowest) && lowest == int.MinValue,
              "boundaries: floor of the minimum");
        Check(tree.TryCeiling(int.MaxValue, out int highest) && highest == int.MaxValue,
              "boundaries: ceiling of the maximum");

        Check(tree.Remove(int.MinValue) && tree.InOrder().SequenceEqual([-100, 0, int.MaxValue]),
              "boundaries: remove the minimum");
        Check(tree.Remove(int.MaxValue) && tree.InOrder().SequenceEqual([-100, 0]),
              "boundaries: remove the maximum");
        Check(tree.Rank(int.MaxValue) == 2, "boundaries: rank after removing the maximum");
    }

    private static void CheckDeleteCases()
    {
        var tree = new BinarySearchTree<int>();
        foreach (int key in new[] { 50, 30, 70, 20, 25, 80, 75, 90 })
            tree.Insert(key);

        // 20 has one child, 25.
        Check(tree.Remove(20), "delete cases: one child");
        Check(tree.InOrder().SequenceEqual([25, 30, 50, 70, 75, 80, 90]),
              "delete cases: in-order after the one-child case");
        // 90 is a leaf.
        Check(tree.Remove(90), "delete cases: leaf");
        Check(tree.InOrder().SequenceEqual([25, 30, 50, 70, 75, 80]),
              "delete cases: in-order after the leaf case");
        // 70 has two children, and 75 is the in-order successor.
        Check(tree.Remove(70), "delete cases: two children");
        Check(tree.InOrder().SequenceEqual([25, 30, 50, 75, 80]),
              "delete cases: in-order after the two-child case");

        var root = new BinarySearchTree<int>();
        foreach (int key in new[] { 5, 3, 8, 1 })
            root.Insert(key);
        Check(root.Remove(5) && root.InOrder().SequenceEqual([1, 3, 8]),
              "delete cases: root with two children");
        Check(root.Remove(8) && root.InOrder().SequenceEqual([1, 3]),
              "delete cases: leaf after the root delete");
        Check(root.Remove(3) && root.InOrder().SequenceEqual([1]),
              "delete cases: root with one child");
        Check(root.Remove(1) && root.Count == 0 && root.Height() == -1,
              "delete cases: delete the last node");
    }

    private static void CheckStringsAndNull()
    {
        var words = new BinarySearchTree<string>();
        foreach (string word in new[] { "pear", "apple", "fig", "kiwi" })
            Check(words.Insert(word), "strings: insert");
        Check(words.InOrder().SequenceEqual(["apple", "fig", "kiwi", "pear"]), "strings: in-order");
        Check(!words.Insert("fig"), "strings: duplicate insert");
        Check(words.TrySuccessor("fig", out string successor) && successor == "kiwi",
              "strings: successor");
        Check(words.TryPredecessor("fig", out string predecessor) && predecessor == "apple",
              "strings: predecessor");
        Check(words.TryFloor("melon", out string floor) && floor == "kiwi", "strings: floor");
        Check(words.TryCeiling("melon", out string ceiling) && ceiling == "pear", "strings: ceiling");
        Check(words.Rank("fig") == 1, "strings: rank");

        CheckThrowsNullArgument("insert", () => words.Insert(null!));
        CheckThrowsNullArgument("contains", () => words.Contains(null!));
        CheckThrowsNullArgument("remove", () => words.Remove(null!));
        CheckThrowsNullArgument("successor", () => words.TrySuccessor(null!, out _));
        CheckThrowsNullArgument("predecessor", () => words.TryPredecessor(null!, out _));
        CheckThrowsNullArgument("floor", () => words.TryFloor(null!, out _));
        CheckThrowsNullArgument("ceiling", () => words.TryCeiling(null!, out _));
        CheckThrowsNullArgument("rank", () => words.Rank(null!));
    }

    private static void CheckThrowsNullArgument(string operation, Action action)
    {
        try
        {
            action();
            Check(false, $"null key: {operation} throws ArgumentNullException");
        }
        catch (ArgumentNullException)
        {
            // Expected.
        }
    }

    private static void CheckSortedChain()
    {
        var tree = new BinarySearchTree<int>();
        for (int key = 0; key < 2_000; key++)
            Check(tree.Insert(key), "chain: insert");
        Check(tree.Count == 2_000, "chain: size");
        Check(tree.Height() == 1_999, "chain: height in edges");
        Check(tree.InOrder().SequenceEqual(Enumerable.Range(0, 2_000)), "chain: in-order");
        Check(tree.Rank(1_000) == 1_000, "chain: rank");
        Check(tree.TrySelect(1_999, out int largest) && largest == 1_999,
              "chain: select size - 1 is the maximum");
        Check(!tree.TrySelect(2_000, out _), "chain: select size is out of range");
        Check(tree.Remove(0), "chain: remove the root");
        Check(tree.Count == 1_999 && tree.Height() == 1_998, "chain: height after removing the root");
        Check(tree.InOrder().First() == 1, "chain: new minimum after removing the root");
    }

    private static int SampleKey(ulong r)
    {
        return (r % 16) switch
        {
            0 => int.MinValue,
            1 => int.MaxValue,
            2 => 0,
            3 => -1,
            _ => (int)(r % 1_000) - 500,
        };
    }

    private static void CrossCheck(BinarySearchTree<int> tree, Model model)
    {
        Check(model.Set.SequenceEqual(model.Sorted), "cross-check: the model set and sorted list agree");
        Check(tree.Count == model.Count, "cross-check: size matches the model");
        Check(tree.InOrder().SequenceEqual(model.Set), "cross-check: in-order matches the model set");
        Check(tree.InOrder().SequenceEqual(model.Sorted), "cross-check: in-order matches the sorted list");

        int index = 0;
        foreach (int key in model.Sorted)
        {
            bool selected = tree.TrySelect(index, out int keyAtIndex);
            Check(selected && keyAtIndex == key, "cross-check: select(i) is the i-th stored key");
            Check(tree.Rank(key) == index, "cross-check: rank of a stored key is its index");
            Check(tree.Rank(keyAtIndex) == index, "cross-check: rank(select(i)) is i");
            index++;
        }

        int minimumHeight = MinimumHeight(tree.Count);
        bool heightInBounds = tree.Count == 0
            ? tree.Height() == -1
            : tree.Height() >= minimumHeight && tree.Height() <= tree.Count - 1;
        Check(heightInBounds, "cross-check: height is within the bounds for the size");
    }

    // Smallest possible height, in edges, for a binary tree with count nodes.
    private static int MinimumHeight(int count)
    {
        int height = -1;
        int nodes = 0;
        int levelCapacity = 1;
        while (nodes < count)
        {
            nodes += levelCapacity;
            levelCapacity *= 2;
            height++;
        }
        return height;
    }

    private static bool ModelSuccessor(Model model, int key, out int value)
    {
        value = 0;
        if (key == int.MaxValue || model.Count == 0 || model.Set.Max <= key)
            return false;
        value = model.Set.GetViewBetween(key + 1, int.MaxValue).Min;
        return true;
    }

    private static bool ModelPredecessor(Model model, int key, out int value)
    {
        value = 0;
        if (key == int.MinValue || model.Count == 0 || model.Set.Min >= key)
            return false;
        value = model.Set.GetViewBetween(int.MinValue, key - 1).Max;
        return true;
    }

    private static bool ModelFloor(Model model, int key, out int value)
    {
        value = 0;
        if (model.Count == 0 || model.Set.Min > key)
            return false;
        value = model.Set.GetViewBetween(int.MinValue, key).Max;
        return true;
    }

    private static bool ModelCeiling(Model model, int key, out int value)
    {
        value = 0;
        if (model.Count == 0 || model.Set.Max < key)
            return false;
        value = model.Set.GetViewBetween(key, int.MaxValue).Min;
        return true;
    }

    private static int ModelRank(Model model, int key)
    {
        int index = model.Sorted.BinarySearch(key);
        return index >= 0 ? index : ~index;
    }

    private static bool ModelTrySelect(Model model, int rank, out int value)
    {
        if (rank < 0 || rank >= model.Sorted.Count)
        {
            value = 0;
            return false;
        }
        value = model.Sorted[rank];
        return true;
    }

    private static void CheckAgainstSortedSetModel()
    {
        var tree = new BinarySearchTree<int>();
        var model = new Model();

        for (int op = 0; op < 100_000; op++)
        {
            ulong r = NextRand();
            int key = SampleKey(r);
            switch (r % 13)
            {
                case 0:
                case 1:
                {
                    Check(tree.Insert(key) == model.Add(key), "differential: insert matches the model");
                    break;
                }
                case 2:
                case 3:
                {
                    Check(tree.Remove(key) == model.Remove(key), "differential: remove matches the model");
                    break;
                }
                case 4:
                {
                    Check(tree.Contains(key) == model.Set.Contains(key),
                          "differential: contains matches SortedSet");
                    break;
                }
                case 5:
                {
                    bool found = tree.TryMin(out int ours);
                    Check(found == (model.Count > 0), "differential: min presence matches SortedSet");
                    if (found)
                        Check(ours == model.Set.Min, "differential: min matches SortedSet");
                    break;
                }
                case 6:
                {
                    bool found = tree.TryMax(out int ours);
                    Check(found == (model.Count > 0), "differential: max presence matches SortedSet");
                    if (found)
                        Check(ours == model.Set.Max, "differential: max matches SortedSet");
                    break;
                }
                case 7:
                {
                    bool found = tree.TrySuccessor(key, out int ours);
                    bool expected = ModelSuccessor(model, key, out int wanted);
                    Check(found == expected && (!found || ours == wanted),
                          "differential: successor matches SortedSet");
                    break;
                }
                case 8:
                {
                    bool found = tree.TryPredecessor(key, out int ours);
                    bool expected = ModelPredecessor(model, key, out int wanted);
                    Check(found == expected && (!found || ours == wanted),
                          "differential: predecessor matches SortedSet");
                    break;
                }
                case 9:
                {
                    bool found = tree.TryFloor(key, out int ours);
                    bool expected = ModelFloor(model, key, out int wanted);
                    Check(found == expected && (!found || ours == wanted),
                          "differential: floor matches SortedSet");
                    break;
                }
                case 10:
                {
                    bool found = tree.TryCeiling(key, out int ours);
                    bool expected = ModelCeiling(model, key, out int wanted);
                    Check(found == expected && (!found || ours == wanted),
                          "differential: ceiling matches SortedSet");
                    break;
                }
                case 11:
                {
                    Check(tree.Rank(key) == ModelRank(model, key),
                          "differential: rank matches the sorted-list model");
                    break;
                }
                default:
                {
                    int rank = (int)(r % (ulong)(model.Count + 1));
                    bool found = tree.TrySelect(rank, out int ours);
                    bool expected = ModelTrySelect(model, rank, out int wanted);
                    Check(found == expected && (!found || ours == wanted),
                          "differential: select matches the sorted-list model");
                    break;
                }
            }

            Check(tree.Count == model.Count, "differential: size matches the model");
            if (op % 1_000 == 999)
                CrossCheck(tree, model);
        }

        // Churn: drain the tree, check the empty operations, then reinsert every
        // key and cross-check the augmented sizes again.
        var saved = new List<int>(model.Sorted);
        foreach (int key in saved)
        {
            Check(tree.Remove(key) == model.Remove(key), "churn: remove");
            Check(tree.Count == model.Count, "churn: size after a remove");
        }
        Check(tree.Count == 0 && tree.Height() == -1, "churn: empty after the drain");
        Check(!tree.TryMin(out _) && !tree.TryMax(out _), "churn: min and max absent after the drain");
        Check(!tree.InOrder().Any(), "churn: in-order empty after the drain");
        foreach (int key in saved)
            Check(tree.Insert(key) == model.Add(key), "churn: reinsert");
        Check(tree.Count == model.Count, "churn: size after the reinsert");
        Check(tree.InOrder().SequenceEqual(model.Sorted), "churn: in-order after the reinsert");
        CrossCheck(tree, model);
    }

    public static int Main()
    {
        CheckDemoTree();
        CheckDemoPrintsTheContract();
        CheckEmptyTree();
        CheckSingleNode();
        CheckBoundaries();
        CheckDeleteCases();
        CheckStringsAndNull();
        CheckSortedChain();
        CheckAgainstSortedSetModel();

        if (s_failures != 0)
        {
            Console.Error.WriteLine($"{s_failures} check(s) failed");
            return 1;
        }
        Console.WriteLine($"binary search tree: all tests passed ({s_checks} checks)");
        return 0;
    }
}
