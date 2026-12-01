using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MyCPlus.DoublyLinkedList.Tests;

// tests/ListTests/Program.cs: dependency-free tests for CircularList.
// Run: dotnet run --project tests/ListTests -c Release
public static class Program
{
    private static int s_failures;
    private static int s_checks;

    // xorshift64 state, fixed so a failing run can be reproduced exactly.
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

    private static int NextInt(int bound) => (int)(NextRand() % (ulong)bound);

    private static void CheckThrowsInvalidOperation(string what, Action action)
    {
        try
        {
            action();
            Check(false, $"{what} throws InvalidOperationException");
        }
        catch (InvalidOperationException)
        {
            Check(true, $"{what} throws InvalidOperationException");
        }
    }

    private static void CheckThrowsArgumentOutOfRange(string what, Action action)
    {
        try
        {
            action();
            Check(false, $"{what} throws ArgumentOutOfRangeException");
        }
        catch (ArgumentOutOfRangeException)
        {
            Check(true, $"{what} throws ArgumentOutOfRangeException");
        }
    }

    private static void CheckThrowsArgumentNull(string what, Action action)
    {
        try
        {
            action();
            Check(false, $"{what} throws ArgumentNullException");
        }
        catch (ArgumentNullException)
        {
            Check(true, $"{what} throws ArgumentNullException");
        }
    }

    // The ring invariants from the article: the sentinel's two neighbours point
    // back at it, every real node's neighbours point back at the node, every
    // node belongs to this list, and a walk in either direction visits exactly
    // Count nodes before returning to the sentinel.
    private static void CheckRing(CircularList<int> list, string context)
    {
        CircularList<int>.Node sentinel = list.Sentinel;
        Check(ReferenceEquals(sentinel.Owner, list), $"{context}: the sentinel belongs to the list");
        Check(ReferenceEquals(sentinel.Next!.Prev, sentinel), $"{context}: sentinel.next.prev is the sentinel");
        Check(ReferenceEquals(sentinel.Prev!.Next, sentinel), $"{context}: sentinel.prev.next is the sentinel");

        int forwardCount = 0;
        CircularList<int>.Node? node = sentinel.Next;
        while (node is not null && !ReferenceEquals(node, sentinel) && forwardCount < list.Count)
        {
            forwardCount++;
            Check(ReferenceEquals(node.Owner, list), $"{context}: forward node {forwardCount} belongs to the list");
            Check(ReferenceEquals(node.Prev!.Next, node), $"{context}: forward node {forwardCount} prev.next points at it");
            Check(ReferenceEquals(node.Next!.Prev, node), $"{context}: forward node {forwardCount} next.prev points at it");
            node = node.Next;
        }
        Check(forwardCount == list.Count && ReferenceEquals(node, sentinel),
              $"{context}: the forward walk visits Count nodes and returns to the sentinel");

        int backwardCount = 0;
        node = sentinel.Prev;
        while (node is not null && !ReferenceEquals(node, sentinel) && backwardCount < list.Count)
        {
            backwardCount++;
            node = node.Prev;
        }
        Check(backwardCount == list.Count && ReferenceEquals(node, sentinel),
              $"{context}: the backward walk visits Count nodes and returns to the sentinel");
    }

    private static void CheckMatchesModel(CircularList<int> list, List<int> model, string context)
    {
        Check(list.Count == model.Count, $"{context}: Count matches the model");
        Check(list.IsEmpty == (model.Count == 0), $"{context}: IsEmpty matches the model");
        Check(list.Forward().SequenceEqual(model), $"{context}: forward order matches the model");
        Check(list.Reverse().SequenceEqual(Enumerable.Reverse(model)), $"{context}: reverse order matches the model");
        Check(list.Forward().Reverse().SequenceEqual(list.Reverse()), $"{context}: forward and reverse agree");
        CheckRing(list, context);
    }

    private static CircularList<int> BuildList(IEnumerable<int> values)
    {
        var list = new CircularList<int>();
        foreach (int value in values)
            list.AddLast(value);
        return list;
    }

    private static int[] ExpectedRotation(List<int> values, int k)
    {
        if (values.Count == 0)
            return [];
        int shift = k % values.Count;
        return values.Skip(shift).Concat(values.Take(shift)).ToArray();
    }

    private static void CheckDemoList()
    {
        var list = new CircularList<int>();
        foreach (int value in new[] { 30, 10, 20 })
            list.AddLast(value);
        Check(list.Count == 3 && list.Forward().SequenceEqual([30, 10, 20]), "demo: push_back order");
        list.AddFirst(5);
        Check(list.Count == 4 && list.Forward().SequenceEqual([5, 30, 10, 20]), "demo: push_front order");
        Check(list.Front() == 5 && list.Back() == 20, "demo: front and back");
        Check(list.RemoveValue(30), "demo: remove 30");
        Check(list.Forward().SequenceEqual([5, 10, 20]), "demo: order after remove");
        Check(list.Reverse().SequenceEqual([20, 10, 5]), "demo: reverse after remove");
        Check(list.InsertBefore(10, 7), "demo: insert_before 10");
        Check(list.Forward().SequenceEqual([5, 7, 10, 20]), "demo: order after insert_before");
        Check(list.RemoveFirst() == 5 && list.Count == 3, "demo: pop_front");
        Check(list.Forward().SequenceEqual([7, 10, 20]), "demo: order after pop_front");
        Check(list.RemoveLast() == 20 && list.Count == 2, "demo: pop_back");
        Check(list.Forward().SequenceEqual([7, 10]), "demo: order after pop_back");
        list.RotateLeft(1);
        Check(list.Forward().SequenceEqual([10, 7]), "demo: rotate_left 1");
        list.Clear();
        Check(list.Count == 0 && list.IsEmpty, "demo: clear");
        CheckRing(list, "demo");
    }

    private static void CheckDemoPrintsTheContract()
    {
        string expectedPath = Path.Combine(AppContext.BaseDirectory, "ordered.txt");
        byte[] expectedBytes = File.ReadAllBytes(expectedPath);
        Check(Array.IndexOf(expectedBytes, (byte)'\r') < 0, "demo: expected file uses LF only");
        Check(expectedBytes.Length > 0 && expectedBytes[^1] == (byte)'\n', "demo: expected file ends with one newline");
        Check(expectedBytes.All(b => b < 0x80), "demo: expected file is ASCII");
        string expected = System.Text.Encoding.ASCII.GetString(expectedBytes);
        Check(!expected.Contains("\n\n", StringComparison.Ordinal), "demo: expected file has no blank lines");

        TextWriter original = Console.Out;
        var captured = new StringWriter();
        try
        {
            Console.SetOut(captured);
            MyCPlus.DoublyLinkedList.Program.Main();
        }
        finally
        {
            Console.SetOut(original);
        }

        string actual = captured.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        Check(actual == expected, "demo: prints tests/expected/ordered.txt byte for byte");
        Check(actual.EndsWith('\n') && !actual.EndsWith("\n\n", StringComparison.Ordinal)
              && !actual.Contains('\r') && !actual.Contains("\n\n", StringComparison.Ordinal),
              "demo: LF, one final newline and no blank lines");
    }

    private static void CheckEmptyList()
    {
        var list = new CircularList<int>();
        Check(list.Count == 0 && list.IsEmpty, "empty: no values");
        Check(list.Forward().Length == 0 && list.Reverse().Length == 0, "empty: both walks are empty");
        Check(list.Find(7) is null, "empty: find returns null");
        Check(!list.RemoveValue(7), "empty: removing a missing value returns false");
        Check(!list.InsertBefore(7, 8), "empty: insert_before returns false");
        Check(!list.InsertAfter(7, 8), "empty: insert_after returns false");
        CheckThrowsInvalidOperation("empty: front", () => list.Front());
        CheckThrowsInvalidOperation("empty: back", () => list.Back());
        CheckThrowsInvalidOperation("empty: pop_front", () => list.RemoveFirst());
        CheckThrowsInvalidOperation("empty: pop_back", () => list.RemoveLast());
        list.RotateLeft(0);
        list.RotateLeft(5);
        Check(list.Count == 0 && list.IsEmpty, "empty: rotation changes nothing");
        list.Clear();
        Check(list.Count == 0 && list.Forward().Length == 0, "empty: clear is harmless");
        CheckRing(list, "empty");
    }

    private static void CheckSingleValue()
    {
        var list = new CircularList<int>();
        list.AddLast(42);
        Check(list.Count == 1 && !list.IsEmpty, "single: one value");
        Check(list.Front() == 42 && list.Back() == 42, "single: front and back are the same value");
        Check(list.Forward().SequenceEqual([42]) && list.Reverse().SequenceEqual([42]), "single: both walks hold one value");
        CheckRing(list, "single");
        list.RotateLeft(1);
        list.RotateLeft(7);
        Check(list.Forward().SequenceEqual([42]), "single: rotation changes nothing");
        CircularList<int>.Node? handle = list.Find(42);
        Check(handle is not null && handle.Value == 42, "single: find returns the handle");
        Check(list.RemoveFirst() == 42 && list.IsEmpty, "single: pop_front removes the only node");
        CheckRing(list, "single after pop_front");
        Check(!list.RemoveNode(handle!), "single: the removed handle is rejected");

        var only = new CircularList<int>();
        only.AddFirst(9);
        Check(only.Forward().SequenceEqual([9]), "single: push_front on empty");
        Check(only.RemoveLast() == 9 && only.IsEmpty, "single: pop_back removes the only node");
        CheckRing(only, "single after pop_back");
    }

    private static void CheckDuplicatesAndSearch()
    {
        var list = new CircularList<int>();
        list.AddLast(5);
        list.AddLast(7);
        list.AddLast(5);
        Check(list.Forward().SequenceEqual([5, 7, 5]), "duplicates: three values");

        CircularList<int>.Node? first = list.Find(5);
        Check(first is not null && first.Value == 5, "duplicates: find returns the first match");
        Check(list.RemoveNode(first!), "duplicates: the first handle is removed");
        Check(!list.RemoveNode(first!), "duplicates: a stale handle is rejected");
        Check(first!.Prev is null && first.Next is null, "duplicates: a removed handle has no links");
        Check(list.Forward().SequenceEqual([7, 5]), "duplicates: the second match survives");

        Check(list.InsertAfter(5, 6), "duplicates: insert_after finds the first match");
        Check(list.Forward().SequenceEqual([7, 5, 6]), "duplicates: insert_after goes after the first match");
        Check(list.InsertBefore(7, 4), "duplicates: insert_before finds the first match");
        Check(list.Forward().SequenceEqual([4, 7, 5, 6]), "duplicates: insert_before goes before the first match");
        Check(!list.InsertBefore(99, 1), "duplicates: insert_before on a missing value changes nothing");
        Check(!list.InsertAfter(99, 1), "duplicates: insert_after on a missing value changes nothing");
        Check(list.Forward().SequenceEqual([4, 7, 5, 6]), "duplicates: the failed inserts changed nothing");

        Check(list.RemoveValue(5), "duplicates: remove takes the first match");
        Check(list.Forward().SequenceEqual([4, 7, 6]), "duplicates: the first match is gone");
        Check(!list.RemoveValue(5), "duplicates: removing the value again returns false");
        CheckRing(list, "duplicates");
    }

    private static void CheckNodeHandles()
    {
        var list = new CircularList<int>();
        for (int value = 1; value <= 5; value++)
            list.AddLast(value);
        CircularList<int>.Node? middle = list.Find(3);
        Check(middle is not null, "handles: find returns a handle");
        Check(list.RemoveNode(middle!), "handles: a live handle is removed without searching");
        Check(list.Forward().SequenceEqual([1, 2, 4, 5]), "handles: the neighbours close the ring");
        Check(!list.RemoveNode(middle!), "handles: the same handle is stale and rejected");
        CheckThrowsArgumentNull("handles: a null handle", () => list.RemoveNode(null!));

        var other = new CircularList<int>();
        other.AddLast(9);
        CircularList<int>.Node? foreign = other.Find(9);
        Check(foreign is not null && !list.RemoveNode(foreign!), "handles: a handle from another list is rejected");
        Check(other.Count == 1 && other.Forward().SequenceEqual([9]), "handles: the other list is unchanged");

        CircularList<int>.Node? head = list.Find(1);
        CircularList<int>.Node? tail = list.Find(5);
        Check(head is not null && tail is not null, "handles: the end handles are found");
        Check(list.RemoveNode(head!) && list.RemoveNode(tail!), "handles: both ends are removed through handles");
        Check(list.Forward().SequenceEqual([2, 4]), "handles: the middle values remain");
        CheckRing(list, "handles");

        var every = BuildList(Enumerable.Range(0, 10));
        for (int value = 0; value < 10; value++)
        {
            CircularList<int>.Node? handle = every.Find(value);
            Check(handle is not null && every.RemoveNode(handle!), "handles: every node can be removed through its handle");
        }
        Check(every.IsEmpty && every.Forward().Length == 0, "handles: removing every node leaves the empty ring");
        CheckRing(every, "handles empty");
    }

    private static void CheckForwardAndReverse()
    {
        var list = BuildList(Enumerable.Range(0, 100));
        int[] forward = list.Forward();
        int[] reverse = list.Reverse();
        Check(forward.Length == 100 && reverse.Length == 100, "walks: both walks have one entry per node");
        bool forwardOk = true;
        for (int index = 0; index < forward.Length; index++)
            forwardOk &= forward[index] == index;
        bool reverseOk = true;
        for (int index = 0; index < reverse.Length; index++)
            reverseOk &= reverse[index] == 99 - index;
        Check(forwardOk, "walks: forward visits 0 to 99");
        Check(reverseOk, "walks: reverse visits 99 to 0");
        Check(Enumerable.Reverse(forward).SequenceEqual(reverse), "walks: forward reversed equals reverse");

        forward[0] = -1;
        Check(list.Front() == 0, "walks: the returned array is a copy");
        CheckRing(list, "walks");

        list.AddFirst(-1);
        list.AddLast(100);
        Check(list.Forward().SequenceEqual(Enumerable.Range(-1, 102)), "walks: adding at both ends updates both directions");
        Check(list.Reverse().SequenceEqual(Enumerable.Reverse(Enumerable.Range(-1, 102))), "walks: reverse follows the new ends");
        CheckRing(list, "walks after adding at both ends");
    }

    private static void CheckRotation()
    {
        List<int> model = Enumerable.Range(0, 10).ToList();
        for (int k = 0; k <= 12; k++)
        {
            CircularList<int> once = BuildList(model);
            for (int step = 0; step < k; step++)
                once.RotateLeft(1);
            CircularList<int> jump = BuildList(model);
            jump.RotateLeft(k);
            Check(jump.Forward().SequenceEqual(once.Forward()), $"rotation: rotate_left {k} equals {k} single rotations");
            Check(jump.Forward().SequenceEqual(ExpectedRotation(model, k)), $"rotation: rotate_left {k} matches the expected order");
        }

        CircularList<int> sized = BuildList(model);
        sized.RotateLeft(10);
        Check(sized.Forward().SequenceEqual(model), "rotation: a full turn changes nothing");
        sized.RotateLeft(30);
        Check(sized.Forward().SequenceEqual(model), "rotation: three full turns change nothing");
        sized.RotateLeft(23);
        Check(sized.Forward().SequenceEqual(ExpectedRotation(model, 3)), "rotation: k above the size equals k mod size");
        CheckThrowsArgumentOutOfRange("rotation: a negative k", () => sized.RotateLeft(-1));

        var empty = new CircularList<int>();
        empty.RotateLeft(0);
        empty.RotateLeft(4);
        Check(empty.IsEmpty, "rotation: an empty list stays empty");
        var single = BuildList([7]);
        single.RotateLeft(3);
        Check(single.Forward().SequenceEqual([7]), "rotation: a one-value list stays the same");
    }

    // Differential test: a List<int> model records the same values, and every
    // checked batch has to agree with it, including the ring invariants.
    private static void CheckAgainstModel()
    {
        const int operations = 100_000;
        var list = new CircularList<int>();
        var model = new List<int>();

        for (int op = 0; op < operations; op++)
        {
            int choice = NextInt(100);
            int value = NextInt(20);
            int newValue = NextInt(20);

            if (choice < 12)
            {
                list.AddLast(value);
                model.Add(value);
            }
            else if (choice < 24)
            {
                list.AddFirst(value);
                model.Insert(0, value);
            }
            else if (choice < 30)
            {
                if (model.Count == 0)
                {
                    CheckThrowsInvalidOperation("differential: front of the empty list", () => list.Front());
                    CheckThrowsInvalidOperation("differential: back of the empty list", () => list.Back());
                }
                else
                {
                    Check(list.Front() == model[0], "differential: front matches the model");
                    Check(list.Back() == model[^1], "differential: back matches the model");
                }
            }
            else if (choice < 36)
            {
                if (model.Count == 0)
                {
                    CheckThrowsInvalidOperation("differential: pop_front of the empty list", () => list.RemoveFirst());
                }
                else
                {
                    int expected = model[0];
                    model.RemoveAt(0);
                    Check(list.RemoveFirst() == expected, "differential: pop_front matches the model");
                }
            }
            else if (choice < 42)
            {
                if (model.Count == 0)
                {
                    CheckThrowsInvalidOperation("differential: pop_back of the empty list", () => list.RemoveLast());
                }
                else
                {
                    int expected = model[^1];
                    model.RemoveAt(model.Count - 1);
                    Check(list.RemoveLast() == expected, "differential: pop_back matches the model");
                }
            }
            else if (choice < 52)
            {
                int index = model.IndexOf(value);
                bool expected = index >= 0;
                if (expected)
                    model.Insert(index, newValue);
                Check(list.InsertBefore(value, newValue) == expected, "differential: insert_before matches the model");
            }
            else if (choice < 62)
            {
                int index = model.IndexOf(value);
                bool expected = index >= 0;
                if (expected)
                    model.Insert(index + 1, newValue);
                Check(list.InsertAfter(value, newValue) == expected, "differential: insert_after matches the model");
            }
            else if (choice < 72)
            {
                int index = model.IndexOf(value);
                bool expected = index >= 0;
                if (expected)
                    model.RemoveAt(index);
                Check(list.RemoveValue(value) == expected, "differential: remove matches the model");
            }
            else if (choice < 80)
            {
                int index = model.IndexOf(value);
                CircularList<int>.Node? handle = list.Find(value);
                Check((handle is not null) == (index >= 0), "differential: find matches the model");
                if (handle is not null)
                {
                    Check(handle.Value == value, "differential: the handle holds the found value");
                    Check(list.RemoveNode(handle), "differential: a live handle is removed");
                    Check(!list.RemoveNode(handle), "differential: a removed handle is rejected");
                    model.RemoveAt(index);
                }
            }
            else if (choice < 84)
            {
                CheckThrowsArgumentNull("differential: a null handle", () => list.RemoveNode(null!));
            }
            else if (choice < 92)
            {
                int rotation = NextInt(model.Count + 3);
                List<int> moved = model.Take(model.Count == 0 ? 0 : rotation % model.Count).ToList();
                model.RemoveRange(0, moved.Count);
                model.AddRange(moved);
                list.RotateLeft(rotation);
                Check(list.Forward().SequenceEqual(model), "differential: rotation matches the model");
            }
            else
            {
                if (model.Count > 300)
                {
                    list.Clear();
                    model.Clear();
                    Check(list.Count == 0 && list.IsEmpty, "differential: clear leaves an empty list");
                }
                else
                {
                    list.AddLast(value);
                    model.Add(value);
                }
            }

            if (op % 1_000 == 999)
                CheckMatchesModel(list, model, "differential");
        }

        CheckMatchesModel(list, model, "differential final");
    }

    // Build 100,000 nodes, check the walks and the ring, remove a middle node
    // through its handle, then clear the whole list.
    private static void CheckLargeList()
    {
        const int count = 100_000;
        var list = new CircularList<int>();
        for (int value = 0; value < count; value++)
            list.AddLast(value);

        Check(list.Count == count && !list.IsEmpty, "large: 100,000 nodes are counted");
        int[] forward = list.Forward();
        Check(forward.Length == count, "large: the forward walk visits 100,000 nodes");
        Check(forward[0] == 0 && forward[^1] == count - 1, "large: the ends hold the first and last value");
        Check(list.Reverse()[0] == count - 1, "large: the reverse walk starts at the last value");
        CheckRing(list, "large");

        CircularList<int>.Node? middle = list.Find(count / 2);
        Check(middle is not null && middle.Value == count / 2, "large: a middle handle is found");
        Check(list.RemoveNode(middle!), "large: the middle handle is removed");
        forward = list.Forward();
        Check(forward.Length == count - 1, "large: removing a handle shortens the list");
        Check(forward[count / 2 - 1] == count / 2 - 1 && forward[count / 2] == count / 2 + 1,
              "large: the neighbours of the removed node are linked");

        list.Clear();
        Check(list.Count == 0 && list.IsEmpty, "large: clear empties the list");
        Check(list.Forward().Length == 0 && list.Reverse().Length == 0, "large: clear leaves no values");
        CheckRing(list, "large after clear");
    }

    public static int Main()
    {
        CheckDemoList();
        CheckDemoPrintsTheContract();
        CheckEmptyList();
        CheckSingleValue();
        CheckDuplicatesAndSearch();
        CheckNodeHandles();
        CheckForwardAndReverse();
        CheckRotation();
        CheckAgainstModel();
        CheckLargeList();

        if (s_failures != 0)
        {
            Console.Error.WriteLine($"{s_failures} check(s) failed");
            return 1;
        }
        Console.WriteLine($"doubly linked list: all tests passed ({s_checks} checks)");
        return 0;
    }
}
