using System;

namespace MyCPlus.DoublyLinkedList;

// src/ListDemo/Program.cs: the article's doubly linked list demo.
// Build: dotnet build DoublyLinkedList.slnx -c Release
public static class Program
{
    public static void Main()
    {
        Console.WriteLine("circular doubly linked list with a sentinel");

        var list = new CircularList<int>();
        list.AddLast(30);
        list.AddLast(10);
        list.AddLast(20);
        Console.WriteLine($"push_back 30, 10, 20 -> size {list.Count}, forward: {string.Join(" ", list.Forward())}");

        list.AddFirst(5);
        Console.WriteLine($"push_front 5 -> size {list.Count}, forward: {string.Join(" ", list.Forward())}");
        Console.WriteLine($"front {list.Front()}, back {list.Back()}");

        list.RemoveValue(30);
        Console.WriteLine($"remove 30 -> size {list.Count}, forward: {string.Join(" ", list.Forward())}, reverse: {string.Join(" ", list.Reverse())}");

        list.InsertBefore(10, 7);
        Console.WriteLine($"insert_before 10 value 7 -> size {list.Count}, forward: {string.Join(" ", list.Forward())}");

        int removedFront = list.RemoveFirst();
        Console.WriteLine($"pop_front -> {removedFront}, size {list.Count}, forward: {string.Join(" ", list.Forward())}");

        int removedBack = list.RemoveLast();
        Console.WriteLine($"pop_back -> {removedBack}, size {list.Count}, forward: {string.Join(" ", list.Forward())}");

        list.RotateLeft(1);
        Console.WriteLine($"rotate_left 1 -> forward: {string.Join(" ", list.Forward())}");

        list.Clear();
        Console.WriteLine($"clear -> size {list.Count}, empty {Lower(list.IsEmpty)}");
    }

    // C# prints bools as True and False; the shared contract is lowercase.
    private static string Lower(bool value) => value ? "true" : "false";
}
