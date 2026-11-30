using System;

namespace MyCPlus.HashTable.Chain;

// src/ChainDemo/Program.cs: the article's separate chaining hash map demo.
// Build: dotnet build HashTable.slnx -c Release
public static class Program
{
    public static void Main()
    {
        var map = new ChainMap<string, int>();
        Console.WriteLine("chaining hash table");

        map.Put("alice", 1);
        map.Put("bob", 2);
        map.Put("carol", 3);
        map.Put("dave", 4);
        map.Put("eve", 5);
        Console.WriteLine($"put alice 1, bob 2, carol 3, dave 4, eve 5 -> size {map.Count}");

        Console.WriteLine(Lookup(map, "bob"));
        Console.WriteLine(Lookup(map, "frank"));

        map.Put("bob", 20);
        Console.WriteLine($"put bob 20 -> size {map.Count}");
        Console.WriteLine(Lookup(map, "bob"));

        Console.WriteLine(map.Remove("carol")
            ? $"remove carol -> true, size {map.Count}"
            : $"remove carol -> false, size {map.Count}");
        Console.WriteLine(Lookup(map, "carol"));

        for (int key = 0; key < 100; key++)
            map.Put($"key{key}", key);
        Console.WriteLine($"put key0 to key99 -> size {map.Count}, capacity {map.Capacity}");

        Console.WriteLine(Lookup(map, "key42"));
        Console.WriteLine(Lookup(map, "key142"));
    }

    private static string Lookup(ChainMap<string, int> map, string key)
    {
        return map.TryGet(key, out int value) ? $"get {key} -> {value}" : $"get {key} -> missing";
    }
}
