using System;

namespace MyCPlus.Bst;

// src/BstDemo/Program.cs: the article's ordered operations demo.
// Build: dotnet build BinarySearchTree.slnx -c Release
public static class Program
{
    public static void Main()
    {
        var tree = new BinarySearchTree<int>();
        Console.WriteLine("binary search tree, ordered operations");

        foreach (int key in new[] { 50, 30, 70, 20, 40, 60, 80, 25 })
            tree.Insert(key);
        Console.WriteLine($"insert 50, 30, 70, 20, 40, 60, 80, 25 -> size {tree.Count}, height {tree.Height()}");

        if (tree.TryMin(out int min) && tree.TryMax(out int max))
            Console.WriteLine($"min {min}, max {max}");

        Console.WriteLine($"contains 40 -> {Flag(tree.Contains(40))}, contains 45 -> {Flag(tree.Contains(45))}");

        if (tree.TryFloor(45, out int floor) && tree.TryCeiling(45, out int ceiling))
            Console.WriteLine($"floor 45 -> {floor}, ceiling 45 -> {ceiling}");

        if (tree.TrySelect(3, out int selected))
            Console.WriteLine($"rank 40 -> {tree.Rank(40)}, select 3 -> {selected}");

        Console.WriteLine($"in-order: {string.Join(" ", tree.InOrder())}");

        if (tree.TrySuccessor(40, out int successor) && tree.TryPredecessor(40, out int predecessor))
            Console.WriteLine($"successor 40 -> {successor}, predecessor 40 -> {predecessor}");

        tree.Remove(20);
        Console.WriteLine($"delete 20 (one child) -> size {tree.Count}, in-order: {string.Join(" ", tree.InOrder())}");
        tree.Remove(25);
        Console.WriteLine($"delete 25 (leaf) -> size {tree.Count}, in-order: {string.Join(" ", tree.InOrder())}");
        tree.Remove(50);
        Console.WriteLine($"delete 50 (two children) -> size {tree.Count}, in-order: {string.Join(" ", tree.InOrder())}");

        // 60 survived the two-child delete, so this insert changes nothing.
        tree.Insert(60);
        Console.WriteLine($"insert 60 -> size {tree.Count}");
    }

    private static string Flag(bool value) => value ? "true" : "false";
}
