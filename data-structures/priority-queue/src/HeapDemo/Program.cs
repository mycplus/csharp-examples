using System;
using System.Collections.Generic;

namespace MyCPlus.PriorityQueue;

// src/HeapDemo/Program.cs: the article's priority queue demo.
// Build: dotnet build PriorityQueue.slnx -c Release
public static class Program
{
    public static void Main()
    {
        var heap = new MinHeap();
        Console.WriteLine("binary heap priority queue, smaller number is higher priority");

        foreach (int priority in new[] { 42, 17, 93, 8, 55, 23, 71 })
            heap.Add(priority);
        Console.WriteLine($"push 42, 17, 93, 8, 55, 23, 71 -> size {heap.Count}, peek {heap.Peek()}");

        Console.WriteLine($"pop until empty: {Drain(heap)} -> size {heap.Count}");

        heap.Add(4);
        // The demo keeps the handle Add returns for 61 and changes that element;
        // it never searches the heap for the value.
        int handle = heap.Add(61);
        heap.Add(19);
        heap.Add(88);
        Console.WriteLine($"push 4, 61, 19, 88 -> peek {heap.Peek()}");
        heap.ChangePriority(handle, 2);
        Console.WriteLine($"change 61 to 2 -> peek {heap.Peek()}, size {heap.Count}");

        Console.WriteLine($"pop until empty: {Drain(heap)} -> size {heap.Count}");

        int[] unsorted = { 9, 3, 7, 1, 8, 2 };
        heap.Heapify(unsorted);
        Console.WriteLine($"heapify 9, 3, 7, 1, 8, 2 -> peek {heap.Peek()}, size {heap.Count}");

        Console.WriteLine($"pop until empty: {Drain(heap)} -> size {heap.Count}");
    }

    private static string Drain(MinHeap heap)
    {
        var priorities = new List<int>();
        while (!heap.IsEmpty)
            priorities.Add(heap.Pop());
        return string.Join(" ", priorities);
    }
}
