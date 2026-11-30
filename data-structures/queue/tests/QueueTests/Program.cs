using System;
using System.Collections.Generic;
using System.IO;
using MyCPlus.Queue.Linked;

namespace MyCPlus.Queue.Tests;

// Dependency-free tests: dotnet run --project tests/QueueTests
public static class Program
{
    private const string EmptyMessage = "Pop or Peek on an empty queue.";

    private static int s_failures;

    private static void Check(bool ok, string what)
    {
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

    // Boundary values appear on purpose: the queues must store any int,
    // including the extremes, zero and values already present.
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

    // Random operations checked against System.Collections.Generic.Queue<int>.
    private static void Differential(string name, Action<int> push, Func<int> pop,
                                     Func<int> peek, Func<int> count)
    {
        var model = new Queue<int>();
        for (int i = 0; i < 100_000; i++)
        {
            ulong r = NextRand();
            if (r % 3 != 0)
            {
                int value = NextValue(r);
                push(value);
                model.Enqueue(value);
            }
            else if (model.Count > 0)
            {
                Check(pop() == model.Dequeue(), $"{name}: pop order");
            }
            Check(count() == model.Count, $"{name}: count");
            if (model.Count > 0)
                Check(peek() == model.Peek(), $"{name}: front");
        }
        while (model.Count > 0)
            Check(pop() == model.Dequeue(), $"{name}: final drain order");
        Check(count() == 0, $"{name}: empty after drain");
    }

    private static void EmptyThrows(string name, Action op)
    {
        try
        {
            op();
            Check(false, $"{name}: expected InvalidOperationException");
        }
        catch (InvalidOperationException e)
        {
            Check(e.Message == EmptyMessage, $"{name}: message");
        }
    }

    private static void ThrowsOutOfRange(string name, Func<RingQueue<int>> create)
    {
        try
        {
            RingQueue<int> created = create();
            Check(created.Capacity == 0, $"{name}: expected ArgumentOutOfRangeException");
        }
        catch (ArgumentOutOfRangeException)
        {
        }
    }

    private static void EmptyBehaviour()
    {
        var array = new ArrayQueue<int>();
        EmptyThrows("ArrayQueue.Pop", () => array.Pop());
        EmptyThrows("ArrayQueue.Peek", () => array.Peek());
        Check(!array.TryPop(out int arrayValue) && arrayValue == 0, "ArrayQueue.TryPop on empty");
        Check(!array.TryPeek(out int arrayFront) && arrayFront == 0, "ArrayQueue.TryPeek on empty");
        Check(array.IsEmpty && array.Count == 0, "ArrayQueue starts empty");

        var linked = new LinkedQueue<int>();
        EmptyThrows("LinkedQueue.Pop", () => linked.Pop());
        EmptyThrows("LinkedQueue.Peek", () => linked.Peek());
        Check(!linked.TryPop(out int linkedValue) && linkedValue == 0, "LinkedQueue.TryPop on empty");
        Check(!linked.TryPeek(out int linkedFront) && linkedFront == 0, "LinkedQueue.TryPeek on empty");
        Check(linked.IsEmpty && linked.Count == 0, "LinkedQueue starts empty");

        var ring = new RingQueue<int>(4);
        EmptyThrows("RingQueue.Pop", () => ring.Pop());
        EmptyThrows("RingQueue.Peek", () => ring.Peek());
        Check(!ring.TryPop(out int ringValue) && ringValue == 0, "RingQueue.TryPop on empty");
        Check(!ring.TryPeek(out int ringFront) && ringFront == 0, "RingQueue.TryPeek on empty");
        Check(ring.IsEmpty && !ring.IsFull && ring.Count == 0, "RingQueue starts empty");
        Check(ring.Capacity == 4, "RingQueue capacity is the slot count");

        ThrowsOutOfRange("RingQueue(0)", () => new RingQueue<int>(0));
        ThrowsOutOfRange("RingQueue(-1)", () => new RingQueue<int>(-1));
    }

    private static void RingCapacityAndWrap()
    {
        var ring = new RingQueue<int>(8);
        var model = new Queue<int>();
        for (int value = 1; value <= 8; value++)
        {
            Check(ring.Push(value), "RingQueue: push up to capacity");
            model.Enqueue(value);
        }
        Check(ring.IsFull && ring.Count == 8, "RingQueue: full at capacity");
        Check(!ring.Push(9), "RingQueue: push at capacity returns false");
        Check(ring.Count == 8 && ring.Peek() == 1, "RingQueue: size and front when full");

        // Interleaved pushes and pops make the head and tail wrap repeatedly.
        for (int i = 0; i < 100_000; i++)
        {
            ulong r = NextRand();
            if (r % 2 == 0 && !ring.IsFull)
            {
                int value = NextValue(r);
                Check(ring.Push(value), "RingQueue: push below capacity");
                model.Enqueue(value);
            }
            else if (model.Count > 0)
            {
                Check(ring.Pop() == model.Dequeue(), "RingQueue: pop order");
            }
            Check(ring.Count == model.Count, "RingQueue: count");
            Check(ring.IsEmpty == (model.Count == 0), "RingQueue: empty flag");
        }
        while (model.Count > 0)
            Check(ring.Pop() == model.Dequeue(), "RingQueue: drain order");
        Check(ring.IsEmpty && ring.Count == 0, "RingQueue: empty after drain");
        Check(ring.Push(1) && ring.Pop() == 1, "RingQueue: refill after drain");
    }

    private static void GrowthAfterWrap()
    {
        var queue = new ArrayQueue<int>();   // starts with 8 slots
        var model = new Queue<int>();
        for (int value = 1; value <= 8; value++)
        {
            queue.Push(value);
            model.Enqueue(value);
        }
        for (int i = 0; i < 6; i++)
            Check(queue.Pop() == model.Dequeue(), "ArrayQueue: pop before wrap");

        // The tail now wraps past the end of the buffer, and the seventh push
        // forces growth. Growth must copy the two wrapped runs in logical
        // order; copying the buffer in physical order rotates the queue.
        for (int value = 9; value <= 15; value++)
        {
            queue.Push(value);
            model.Enqueue(value);
        }
        Check(queue.Count == model.Count, "ArrayQueue: count after growth");
        while (model.Count > 0)
            Check(queue.Pop() == model.Dequeue(), "ArrayQueue: growth-after-wrap order");
        Check(queue.IsEmpty, "ArrayQueue: empty after growth drain");
    }

    private static void MillionElementDrain()
    {
        var array = new ArrayQueue<int>();
        var linked = new LinkedQueue<int>();
        for (int i = 0; i < 1_000_000; i++)
        {
            array.Push(i);
            linked.Push(i);
        }
        Check(array.Count == 1_000_000 && linked.Count == 1_000_000, "million elements: count");
        Check(array.Peek() == 0 && linked.Peek() == 0, "million elements: front");
        for (int i = 0; i < 1_000_000; i++)
        {
            Check(array.Pop() == i, "million elements: array order");
            Check(linked.Pop() == i, "million elements: linked order");
        }
        Check(array.IsEmpty && linked.IsEmpty, "million elements: empty after drain");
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
        var array = new ArrayQueue<int>();
        Differential("ArrayQueue", array.Push, array.Pop, array.Peek, () => array.Count);
        var linked = new LinkedQueue<int>();
        Differential("LinkedQueue", linked.Push, linked.Pop, linked.Peek, () => linked.Count);

        EmptyBehaviour();
        RingCapacityAndWrap();
        GrowthAfterWrap();
        MillionElementDrain();

        DemoPrintsTheContract("array_queue", MyCPlus.Queue.Program.Main);
        DemoPrintsTheContract("linked_queue", MyCPlus.Queue.Linked.Program.Main);
        DemoPrintsTheContract("deque_demo", MyCPlus.Queue.Deque.Program.Main);

        if (s_failures != 0)
        {
            Console.Error.WriteLine($"{s_failures} check(s) failed");
            return 1;
        }
        Console.WriteLine("queues: all tests passed");
        return 0;
    }
}
