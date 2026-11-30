using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MyCPlus.PriorityQueue.Tests;

// Dependency-free tests: dotnet run --project tests/HeapTests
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

    // A priority value that repeats often, with the int boundaries included, so
    // the heapify tests hit duplicates and extreme priorities.
    private static int SamplePriority()
    {
        ulong r = NextRand();
        return (r % 20) switch
        {
            0 => int.MinValue,
            1 => int.MaxValue,
            2 => 0,
            3 => -1,
            _ => (int)(r % 1_000) - 500,
        };
    }

    // A priority that is not in the live set, so the differential model can tell
    // exactly which handle a pop removed.
    private static int UniquePriority(HashSet<int> live)
    {
        while (true)
        {
            int candidate = (int)(NextRand() % 1_000_000_000UL);
            if (!live.Contains(candidate))
                return candidate;
        }
    }

    private static int[] Drain(MinHeap heap)
    {
        var priorities = new List<int>();
        while (!heap.IsEmpty)
            priorities.Add(heap.Pop());
        return priorities.ToArray();
    }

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

    private static void CheckThrowsNullArgument(string what, Action action)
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

    private static void Increment(SortedDictionary<int, int> counts, int priority)
    {
        counts.TryGetValue(priority, out int count);
        counts[priority] = count + 1;
    }

    private static void Decrement(SortedDictionary<int, int> counts, int priority)
    {
        int count = counts[priority];
        if (count == 1)
            counts.Remove(priority);
        else
            counts[priority] = count - 1;
    }

    private static void CheckDemoHeap()
    {
        var heap = new MinHeap();
        foreach (int priority in new[] { 42, 17, 93, 8, 55, 23, 71 })
            Check(heap.Add(priority) >= 0, "demo: add returns a non-negative handle");
        Check(heap.Count == 7 && !heap.IsEmpty, "demo: size after seven adds");
        Check(heap.Peek() == 8, "demo: the smallest priority is at the top");
        Check(Drain(heap).SequenceEqual([8, 17, 23, 42, 55, 71, 93]), "demo: first drain is ascending");
        Check(heap.IsEmpty, "demo: empty after the first drain");

        heap.Add(4);
        int handle = heap.Add(61);
        heap.Add(19);
        heap.Add(88);
        Check(heap.Peek() == 4, "demo: peek before the change");
        Check(heap.ChangePriority(handle, 2), "demo: the handle from add changes the element");
        Check(heap.Peek() == 2 && heap.Count == 4, "demo: peek after the change");
        Check(Drain(heap).SequenceEqual([2, 4, 19, 88]), "demo: second drain");
        Check(heap.IsEmpty, "demo: empty after the second drain");

        int[] unsorted = { 9, 3, 7, 1, 8, 2 };
        heap.Heapify(unsorted);
        Check(heap.Peek() == 1 && heap.Count == 6, "demo: heapify builds the heap");
        Check(Drain(heap).SequenceEqual([1, 2, 3, 7, 8, 9]), "demo: drain after heapify");
        Check(heap.IsEmpty, "demo: empty after the third drain");
    }

    private static void CheckDemoPrintsTheContract()
    {
        string expectedPath = Path.Combine(AppContext.BaseDirectory, "ordered.txt");
        byte[] expectedBytes = File.ReadAllBytes(expectedPath);
        Check(Array.IndexOf(expectedBytes, (byte)'\r') < 0, "demo: expected file uses LF only");
        Check(expectedBytes.Length > 0 && expectedBytes[^1] == (byte)'\n',
              "demo: expected file ends with one newline");
        Check(expectedBytes.All(b => b < 0x80), "demo: expected file is ASCII");
        string expected = System.Text.Encoding.ASCII.GetString(expectedBytes);
        Check(!expected.Contains("\n\n", StringComparison.Ordinal), "demo: expected file has no blank lines");

        TextWriter original = Console.Out;
        var captured = new StringWriter();
        try
        {
            Console.SetOut(captured);
            MyCPlus.PriorityQueue.Program.Main();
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

    private static void CheckEmptyHeap()
    {
        var heap = new MinHeap();
        Check(heap.Count == 0 && heap.IsEmpty, "empty: count and is empty");
        CheckThrowsInvalidOperation("empty: peek", () => heap.Peek());
        CheckThrowsInvalidOperation("empty: pop", () => heap.Pop());
        Check(!heap.ChangePriority(0, 5), "empty: handle 0 is rejected");
        Check(!heap.ChangePriority(-1, 5), "empty: a negative handle is rejected");
        Check(!heap.ChangePriority(int.MaxValue, 5), "empty: a distant handle is rejected");
        Check(heap.Count == 0, "empty: rejected handles change nothing");

        heap.Heapify([]);
        Check(heap.Count == 0 && heap.IsEmpty, "empty: heapify of an empty array");
        CheckThrowsInvalidOperation("empty: peek after an empty heapify", () => heap.Peek());

        CheckThrowsNullArgument("heapify: null", () => heap.Heapify(null!));
    }

    private static void CheckSingleElement()
    {
        var heap = new MinHeap();
        int handle = heap.Add(42);
        Check(handle >= 0, "single: add returns a handle");
        Check(heap.Count == 1 && !heap.IsEmpty, "single: count and is empty");
        Check(heap.Peek() == 42, "single: peek");
        Check(heap.ChangePriority(handle, 7), "single: change the only element");
        Check(heap.Peek() == 7, "single: peek after the change");
        Check(heap.Pop() == 7, "single: pop returns the changed priority");
        Check(heap.Count == 0 && heap.IsEmpty, "single: empty after the pop");
        Check(!heap.ChangePriority(handle, 3), "single: the handle is invalid after the pop");
        Check(heap.Count == 0, "single: an invalid handle leaves the heap empty");
    }

    private static void CheckDuplicates()
    {
        var heap = new MinHeap();
        var handles = new List<int>();
        foreach (int priority in new[] { 5, 5, 3, 3, 5, 1 })
            handles.Add(heap.Add(priority));

        Check(heap.Count == 6 && heap.Peek() == 1, "duplicates: count and minimum");
        Check(heap.ChangePriority(handles[0], 0), "duplicates: change one of the equal priorities");
        Check(heap.Peek() == 0, "duplicates: the changed duplicate becomes the minimum");
        Check(Drain(heap).SequenceEqual([0, 1, 3, 3, 5, 5]), "duplicates: pop order");
        Check(heap.IsEmpty, "duplicates: empty after the drain");

        var equal = new MinHeap();
        int first = equal.Add(7);
        equal.Add(7);
        Check(equal.ChangePriority(first, 7), "duplicates: a change to the same priority succeeds");
        Check(equal.Peek() == 7, "duplicates: equal priorities keep the minimum");
        Check(equal.ChangePriority(first, 4), "duplicates: one equal priority leaves");
        Check(Drain(equal).SequenceEqual([4, 7]), "duplicates: pop order after leaving the tie");
    }

    private static void CheckChangeDirections()
    {
        var heap = new MinHeap();
        var handles = new List<int>();
        foreach (int priority in new[] { 50, 20, 80, 10, 30, 70, 90, 40, 60 })
            handles.Add(heap.Add(priority));

        // Raising the current minimum to 95 sifts it down.
        int root = handles[3];
        Check(heap.Peek() == 10, "change: the smallest is at the top");
        Check(heap.ChangePriority(root, 95), "change: raise the minimum");
        Check(heap.Count == 9 && heap.Peek() == 20, "change: raising the minimum exposes the next one");

        // Lowering a leaf to 5 sifts it up to the root.
        int leaf = handles[6];
        Check(heap.ChangePriority(leaf, 5), "change: lower a leaf");
        Check(heap.Peek() == 5, "change: lowering a leaf makes it the minimum");

        // The int boundaries work in both directions.
        Check(heap.ChangePriority(root, int.MaxValue), "change: raise to int.MaxValue");
        Check(heap.ChangePriority(leaf, int.MinValue), "change: lower to int.MinValue");
        Check(heap.Peek() == int.MinValue, "change: int.MinValue is the minimum");

        Check(Drain(heap).SequenceEqual([int.MinValue, 20, 30, 40, 50, 60, 70, 80, int.MaxValue]),
              "change: pop order after the changes");
    }

    private static void CheckHeapify()
    {
        var heap = new MinHeap();
        int[] unsorted = { 9, 3, 7, 1, 8, 2 };
        heap.Heapify(unsorted);
        Check(heap.Count == 6 && heap.Peek() == 1, "heapify: size and minimum");
        Check(Drain(heap).SequenceEqual([1, 2, 3, 7, 8, 9]), "heapify: pop order");

        // A second heapify replaces the contents and invalidates the old handles.
        var replaced = new MinHeap();
        int first = replaced.Add(4);
        int second = replaced.Add(2);
        Check(replaced.Peek() == 2, "heapify: heap before the replacement");
        int[] replacement = { 8, 6, 7 };
        replaced.Heapify(replacement);
        Check(replaced.Count == 3 && replaced.Peek() == 6, "heapify: replaces the old contents");
        Check(!replaced.ChangePriority(first, 1), "heapify: the first old handle is invalid");
        Check(!replaced.ChangePriority(second, 1), "heapify: the second old handle is invalid");
        Check(replaced.Count == 3 && replaced.Peek() == 6, "heapify: stale handles do not change the heap");
        Check(Drain(replaced).SequenceEqual([6, 7, 8]), "heapify: pop order after the replacement");
        Check(!replaced.ChangePriority(first, 1), "heapify: the old handle stays invalid");
    }

    private static void CheckHeapifyMatchesAdds()
    {
        foreach (int size in new[] { 1, 2, 7, 64, 1_000 })
        {
            var priorities = new int[size];
            for (int i = 0; i < size; i++)
                priorities[i] = SamplePriority();

            var built = new MinHeap();
            built.Heapify(priorities);
            var added = new MinHeap();
            foreach (int priority in priorities)
                added.Add(priority);

            Check(built.Count == size && added.Count == size, "heapify: sizes match repeated adds");
            Check(built.Peek() == added.Peek(), "heapify: peek matches repeated adds");
            Check(Drain(built).SequenceEqual(Drain(added)), "heapify: pop order matches repeated adds");
            Check(built.IsEmpty && added.IsEmpty, "heapify: both heaps empty after the drains");
        }
    }

    // The index map is private, so the test holds the heap to its public
    // promises after thousands of swaps: every live handle still resolves, a
    // changed element reaches the root, and the drain is the sorted multiset.
    private static void CheckIndexMapAfterSwaps()
    {
        const int size = 1_000;
        const int changes = 20_000;
        var heap = new MinHeap();
        var handles = new int[size];
        var expected = new int[size];
        var counts = new SortedDictionary<int, int>();
        for (int i = 0; i < size; i++)
        {
            int priority = (int)(NextRand() % 2_000) - 1_000;
            handles[i] = heap.Add(priority);
            expected[i] = priority;
            Increment(counts, priority);
        }

        for (int change = 0; change < changes; change++)
        {
            int index = (int)(NextRand() % size);
            int priority = (int)(NextRand() % 2_000) - 1_000;
            int old = expected[index];
            Check(heap.ChangePriority(handles[index], priority), "index map: change of a live handle succeeds");
            Decrement(counts, old);
            Increment(counts, priority);
            expected[index] = priority;
            Check(heap.Count == size, "index map: count is stable through the changes");
            if (change % 100 == 99)
                Check(heap.Peek() == counts.Keys.First(), "index map: peek matches the multiset minimum");
        }

        // Setting a handle to int.MinValue has to move that element to the root,
        // which only happens when the index map finds the element's real slot.
        for (int index = 0; index < 64; index++)
        {
            int old = expected[index];
            Check(heap.ChangePriority(handles[index], int.MinValue), "index map: every sampled handle resolves");
            Check(heap.Peek() == int.MinValue, "index map: the changed element reaches the root");
            Check(heap.ChangePriority(handles[index], old), "index map: the sampled handle resolves again");
        }

        for (int index = 0; index < size; index++)
            Check(heap.ChangePriority(handles[index], expected[index]), "index map: every live handle stays valid");
        Check(heap.Peek() == counts.Keys.First(), "index map: peek after the handle sweep");

        int[] popped = Drain(heap);
        Check(popped.Length == size, "index map: drain size");
        Check(popped.SequenceEqual(expected.OrderBy(p => p)), "index map: drain is the sorted model");
        Check(heap.IsEmpty, "index map: empty after the drain");
    }

    // The reference model for the differential tests. The differential test
    // uses unique priorities, so the SortedSet model knows which handle a pop
    // removed and can keep checking handle validity exactly.
    private sealed class Model
    {
        private readonly SortedSet<int> _priorities = new();
        private readonly Dictionary<int, int> _handleAtPriority = new();
        private readonly Dictionary<int, int> _priorityByHandle = new();
        private readonly List<int> _handles = new();
        private readonly Dictionary<int, int> _indexByHandle = new();

        public int Count => _handles.Count;

        public bool IsEmpty => _handles.Count == 0;

        public int Min => _priorities.Min;

        public int LastPoppedHandle { get; private set; }

        public void Add(int handle, int priority)
        {
            _priorities.Add(priority);
            _handleAtPriority.Add(priority, handle);
            _priorityByHandle.Add(handle, priority);
            _indexByHandle.Add(handle, _handles.Count);
            _handles.Add(handle);
        }

        public bool Contains(int handle) => _priorityByHandle.ContainsKey(handle);

        public int HandleAt(int index) => _handles[index];

        public int PriorityOf(int handle) => _priorityByHandle[handle];

        public void Change(int handle, int priority)
        {
            int old = _priorityByHandle[handle];
            _priorities.Remove(old);
            _handleAtPriority.Remove(old);
            _priorities.Add(priority);
            _handleAtPriority.Add(priority, handle);
            _priorityByHandle[handle] = priority;
        }

        public int Pop()
        {
            int priority = _priorities.Min;
            int handle = _handleAtPriority[priority];
            _priorities.Remove(priority);
            _handleAtPriority.Remove(priority);
            _priorityByHandle.Remove(handle);
            RemoveHandle(handle);
            LastPoppedHandle = handle;
            return priority;
        }

        private void RemoveHandle(int handle)
        {
            int index = _indexByHandle[handle];
            int last = _handles[^1];
            _handles[index] = last;
            _indexByHandle[last] = index;
            _handles.RemoveAt(_handles.Count - 1);
            _indexByHandle.Remove(handle);
        }
    }

    private static void CheckIndexMap(MinHeap heap, Model model)
    {
        Check(heap.Count == model.Count, "index map: count matches the model");
        for (int index = 0; index < model.Count; index++)
        {
            int handle = model.HandleAt(index);
            Check(heap.ChangePriority(handle, model.PriorityOf(handle)),
                  "index map: every live handle resolves after swaps");
        }
        Check(heap.Peek() == model.Min, "index map: peek still matches the model");
    }

    private static void CheckDrainAgainstModel(MinHeap heap, Model model)
    {
        int previous = int.MinValue;
        while (!model.IsEmpty)
        {
            int expected = model.Pop();
            int actual = heap.Pop();
            Check(actual == expected, "drain: pop matches the model minimum");
            Check(actual >= previous, "drain: pops are non-decreasing");
            Check(!heap.ChangePriority(model.LastPoppedHandle, 0),
                  "drain: the popped handle is invalid");
            previous = actual;
        }
        Check(heap.IsEmpty && heap.Count == 0, "drain: empty after the drain");
    }

    private static void CheckAgainstModel()
    {
        var heap = new MinHeap();
        var model = new Model();
        var livePriorities = new HashSet<int>();

        for (int op = 0; op < 100_000; op++)
        {
            ulong r = NextRand();
            int choice = (int)(r % 100);

            if (model.Count < 2_000 && (model.IsEmpty || choice < 45))
            {
                int priority = UniquePriority(livePriorities);
                int handle = heap.Add(priority);
                model.Add(handle, priority);
                livePriorities.Add(priority);
                Check(handle >= 0 && model.Contains(handle), "differential: add returns a live handle");
                Check(heap.Count == model.Count, "differential: count after add");
                Check(heap.Peek() == model.Min, "differential: peek after add");
            }
            else if (choice < 75)
            {
                int expected = model.Pop();
                int actual = heap.Pop();
                Check(actual == expected, "differential: pop returns the model minimum");
                Check(!heap.ChangePriority(model.LastPoppedHandle, 0),
                      "differential: the popped handle is invalid");
                livePriorities.Remove(expected);
                Check(heap.Count == model.Count, "differential: count after pop");
            }
            else if (choice < 90)
            {
                int index = (int)(r % (ulong)model.Count);
                int handle = model.HandleAt(index);
                int old = model.PriorityOf(handle);
                int priority = UniquePriority(livePriorities);
                livePriorities.Remove(old);
                livePriorities.Add(priority);
                Check(heap.ChangePriority(handle, priority), "differential: change of a live handle succeeds");
                model.Change(handle, priority);
                Check(heap.Count == model.Count, "differential: count after change");
                Check(heap.Peek() == model.Min, "differential: peek after change");
            }
            else
            {
                Check(heap.IsEmpty == model.IsEmpty, "differential: emptiness matches the model");
                Check(!heap.ChangePriority(-1, 0), "differential: a negative handle is rejected");
                if (!model.IsEmpty)
                    Check(heap.Peek() == model.Min, "differential: peek matches the model");
            }

            Check(heap.Count == model.Count, "differential: count matches the model");
            if (op % 1_000 == 999)
                CheckIndexMap(heap, model);
        }

        CheckDrainAgainstModel(heap, model);
        CheckThrowsInvalidOperation("differential: peek after the drain", () => heap.Peek());
        CheckThrowsInvalidOperation("differential: pop after the drain", () => heap.Pop());
    }

    private static void CheckChurn()
    {
        for (int cycle = 0; cycle < 3; cycle++)
        {
            var heap = new MinHeap();
            var model = new Model();
            var livePriorities = new HashSet<int>();
            for (int i = 0; i < 1_000; i++)
            {
                int priority = UniquePriority(livePriorities);
                int handle = heap.Add(priority);
                model.Add(handle, priority);
                livePriorities.Add(priority);
            }
            Check(heap.Count == 1_000, "churn: full heap size");
            Check(heap.Peek() == model.Min, "churn: full heap peek");

            for (int change = 0; change < 2_000; change++)
            {
                int index = (int)(NextRand() % (ulong)model.Count);
                int handle = model.HandleAt(index);
                int old = model.PriorityOf(handle);
                int priority = UniquePriority(livePriorities);
                livePriorities.Remove(old);
                livePriorities.Add(priority);
                Check(heap.ChangePriority(handle, priority), "churn: change succeeds");
                model.Change(handle, priority);
                if (change % 100 == 99)
                    Check(heap.Peek() == model.Min, "churn: peek tracks the model through changes");
            }

            CheckDrainAgainstModel(heap, model);
            Check(heap.IsEmpty, "churn: empty after the drain");
            Check(!heap.ChangePriority(0, 0), "churn: the first old handle is invalid after the drain");
        }
    }

    public static int Main()
    {
        CheckDemoHeap();
        CheckDemoPrintsTheContract();
        CheckEmptyHeap();
        CheckSingleElement();
        CheckDuplicates();
        CheckChangeDirections();
        CheckHeapify();
        CheckHeapifyMatchesAdds();
        CheckIndexMapAfterSwaps();
        CheckAgainstModel();
        CheckChurn();

        if (s_failures != 0)
        {
            Console.Error.WriteLine($"{s_failures} check(s) failed");
            return 1;
        }
        Console.WriteLine($"priority queue: all tests passed ({s_checks} checks)");
        return 0;
    }
}
