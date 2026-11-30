using System;
using System.Collections.Generic;

namespace MyCPlus.Queue.Deque;

// src/DequeDemo/Program.cs: the article's deque demo.
// .NET 10 ships no Deque<T>, so LinkedList<T> is the double-ended queue.
// Build: dotnet build Queue.slnx -c Release
public static class Program
{
    public static void Main()
    {
        var deque = new LinkedList<int>();
        Console.WriteLine("deque");
        deque.AddFirst(2);
        deque.AddLast(3);
        Console.WriteLine($"push_front 2, push_back 3 -> front {deque.First!.Value}, " +
                          $"back {deque.Last!.Value}, size {deque.Count}");
        deque.AddFirst(1);
        deque.AddLast(4);
        Console.WriteLine($"push_front 1, push_back 4 -> front {deque.First!.Value}, " +
                          $"back {deque.Last!.Value}, size {deque.Count}");
        int front = deque.First!.Value;
        deque.RemoveFirst();
        int back = deque.Last!.Value;
        deque.RemoveLast();
        Console.WriteLine($"pop_front -> {front}, pop_back -> {back}, size {deque.Count}");

        int[] values = [1, 3, -1, -3, 5, 3, 6, 7];
        Console.Write("sliding window max, k = 3:");
        foreach (int maximum in SlidingWindowMax(values, 3))
            Console.Write($" {maximum}");
        Console.WriteLine();
    }

    // Monotonic deque of indices: the front holds the largest value in the
    // current window and every later index is smaller, so the front is the
    // maximum. Each index enters and leaves once, O(n) for the whole array.
    private static List<int> SlidingWindowMax(int[] values, int k)
    {
        var maxima = new List<int>();
        var window = new LinkedList<int>();
        for (int i = 0; i < values.Length; i++)
        {
            while (window.Count > 0 && values[window.Last!.Value] <= values[i])
                window.RemoveLast();
            window.AddLast(i);
            if (window.First!.Value <= i - k)
                window.RemoveFirst();
            if (i >= k - 1)
                maxima.Add(values[window.First!.Value]);
        }
        return maxima;
    }
}
