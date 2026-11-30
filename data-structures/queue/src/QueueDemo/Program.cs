using System;

namespace MyCPlus.Queue;

// src/QueueDemo/Program.cs: the article's growable array queue and ring queue demo.
// Build: dotnet build Queue.slnx -c Release
public static class Program
{
    public static void Main()
    {
        var growable = new ArrayQueue<int>();
        Console.WriteLine("growable array queue");
        growable.Push(10);
        growable.Push(20);
        growable.Push(30);
        Console.WriteLine($"push 10, 20, 30 -> front {growable.Peek()}, size {growable.Count}");
        Console.WriteLine($"pop -> {growable.Pop()}, front {growable.Peek()}");
        growable.Push(40);
        Console.WriteLine($"push 40 -> front {growable.Peek()}, size {growable.Count}");
        Console.Write("drain ->");
        while (growable.TryPop(out int value))
            Console.Write($" {value}");
        Console.WriteLine();
        Console.WriteLine($"empty -> {(growable.IsEmpty ? "true" : "false")}");

        var ring = new RingQueue<int>(8);
        Console.WriteLine("ring queue, capacity 8");
        for (int i = 1; i <= 8; i++)
            ring.Push(i);
        Console.WriteLine($"push 1 to 8 -> full {(ring.IsFull ? "true" : "false")}, " +
                          $"size {ring.Count}, front {ring.Peek()}");
        Console.WriteLine($"pop -> {ring.Pop()}, front {ring.Peek()}, size {ring.Count}");
        ring.Push(9);
        Console.WriteLine($"push 9 -> full {(ring.IsFull ? "true" : "false")}, " +
                          $"size {ring.Count}, front {ring.Peek()}");
        Console.Write("drain ->");
        while (ring.TryPop(out int value))
            Console.Write($" {value}");
        Console.WriteLine();
        Console.WriteLine($"empty -> {(ring.IsEmpty ? "true" : "false")}");
    }
}
