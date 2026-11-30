using System;

namespace MyCPlus.Queue.Linked;

// src/LinkedDemo/Program.cs: the article's linked queue demo.
// Build: dotnet build Queue.slnx -c Release
public static class Program
{
    public static void Main()
    {
        var queue = new LinkedQueue<int>();
        Console.WriteLine("linked queue");
        queue.Push(10);
        queue.Push(20);
        queue.Push(30);
        Console.WriteLine($"push 10, 20, 30 -> front {queue.Peek()}, size {queue.Count}");
        Console.WriteLine($"pop -> {queue.Pop()}, front {queue.Peek()}");
        queue.Push(40);
        Console.WriteLine($"push 40 -> front {queue.Peek()}, size {queue.Count}");
        Console.Write("drain ->");
        while (queue.TryPop(out int value))
            Console.Write($" {value}");
        Console.WriteLine();
        Console.WriteLine($"empty -> {(queue.IsEmpty ? "true" : "false")}");
    }
}
