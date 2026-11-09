using System;
using System.Collections.Generic;

namespace MyCPlus.BinaryTree;

/// <summary>The article's demo tree; prints the same output as the C version.</summary>
public static class Program
{
    private static void Print(string label, IEnumerable<int> keys) =>
        Console.WriteLine($"{label,-13}" + string.Join(" ", keys));

    public static void Main()
    {
        var tree = new BinarySearchTree<int>();
        foreach (int key in new[] { 50, 30, 70, 20, 40, 60, 80, 35, 45, 65 })
            tree.Insert(key);
        Console.WriteLine("inserted:    50 30 70 20 40 60 80 35 45 65");
        Print("preorder:", tree.Preorder());
        Print("inorder:", tree.Inorder());
        Print("postorder:", tree.Postorder());
        Print("level order:", tree.LevelOrder());
        Console.WriteLine($"size {tree.Count}, height {tree.Height()}");
        Console.WriteLine($"contains 45: {(tree.Contains(45) ? "yes" : "no")}, "
                          + $"contains 55: {(tree.Contains(55) ? "yes" : "no")}");
        Console.WriteLine($"insert 40 again: {(tree.Insert(40) ? 1 : 0)}");

        tree.Remove(30);
        Console.WriteLine("\nremove 30 (two children)");
        Print("inorder:", tree.Inorder());
        Print("level order:", tree.LevelOrder());

        tree.Remove(50);
        tree.Remove(20);
        Console.WriteLine("\nremove 50 (root), 20 (leaf)");
        Print("inorder:", tree.Inorder());
        Print("level order:", tree.LevelOrder());
        Console.WriteLine($"size {tree.Count}, height {tree.Height()}");
        Console.WriteLine($"remove 99: {(tree.Remove(99) ? "removed" : "not found")}");
    }
}
