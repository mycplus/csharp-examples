using System;

namespace MyCPlus.HashTable.Open;

// src/OpenDemo/Program.cs: the article's open addressing hash map demo.
// Build: dotnet build HashTable.slnx -c Release
public static class Program
{
    public static void Main()
    {
        var map = new OpenMap<int, int>();
        Console.WriteLine($"open addressing, linear probing, capacity {map.Capacity}");

        map.Put(3, 3);
        map.Put(11, 11);
        map.Put(19, 19);
        map.Put(4, 4);
        map.Put(12, 12);
        Console.WriteLine($"put 3, 11, 19, 4, 12 -> size {map.Count}");

        _ = map.TryGet(11, out int eleven);
        _ = map.TryGet(19, out int nineteen);
        Console.WriteLine($"get 11 -> {eleven}, get 19 -> {nineteen}");

        Console.WriteLine(map.Remove(11)
            ? $"remove 11 -> true, size {map.Count}"
            : $"remove 11 -> false, size {map.Count}");

        Console.WriteLine(Lookup(map, 19));
        Console.WriteLine(Lookup(map, 11));

        map.Put(27, 27);
        Console.WriteLine($"put 27 -> size {map.Count}");

        for (int key = 0; key < 100; key++)
            map.Put(key, key);
        Console.WriteLine($"put 0 to 99 -> size {map.Count}, capacity {map.Capacity}");

        Console.WriteLine(Lookup(map, 42));
        Console.WriteLine(Lookup(map, 142));
    }

    private static string Lookup(OpenMap<int, int> map, int key)
    {
        return map.TryGet(key, out int value) ? $"get {key} -> {value}" : $"get {key} -> missing";
    }
}
