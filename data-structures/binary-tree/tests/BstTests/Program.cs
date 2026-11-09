using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MyCPlus.BinaryTree.Tests;

// Dependency-free tests: dotnet run --project tests/BstTests
public static class Program
{
    private static int s_failures;
    private static readonly int[] s_keys = [50, 30, 70, 20, 40, 60, 80, 35, 45, 65];

    private static void Check(bool ok, string what)
    {
        if (!ok)
        {
            Console.Error.WriteLine($"CHECK failed: {what}");
            s_failures++;
        }
    }

    private static BinarySearchTree<int> DemoTree()
    {
        var t = new BinarySearchTree<int>();
        foreach (int k in s_keys)
            Check(t.Insert(k), $"insert {k}");
        return t;
    }

    private static void Traversals()
    {
        var t = DemoTree();
        Check(!t.Insert(40), "duplicate insert");
        Check(t.Preorder().SequenceEqual([50, 30, 20, 40, 35, 45, 70, 60, 65, 80]), "preorder");
        Check(t.Inorder().SequenceEqual([20, 30, 35, 40, 45, 50, 60, 65, 70, 80]), "inorder");
        Check(t.Postorder().SequenceEqual([20, 35, 45, 40, 30, 65, 60, 80, 70, 50]), "postorder");
        Check(t.LevelOrder().SequenceEqual(s_keys), "level order");
        Check(t.Height() == 3 && t.Count == 10, "height and count");
        foreach (int k in new[] { 65, 40, 45, 70, 80, 30, 50 })   // every removal case
            Check(t.Remove(k), $"remove {k}");
        Check(!t.Remove(50), "remove missing");
        Check(t.Inorder().SequenceEqual([20, 35, 60]) && t.Count == 3, "after removals");
    }

    private static void EmptyAndComparer()
    {
        var e = new BinarySearchTree<int>();
        Check(e.Count == 0 && e.Height() == -1 && !e.Contains(1) && !e.Remove(1), "empty tree");
        Check(!e.Preorder().Any() && !e.Inorder().Any() && !e.Postorder().Any() && !e.LevelOrder().Any(), "empty walks");
        var words = new BinarySearchTree<string>(StringComparer.Ordinal);
        foreach (string w in new[] { "pear", "apple", "fig", "kiwi", "apple" })
            words.Insert(w);
        Check(words.Inorder().SequenceEqual(["apple", "fig", "kiwi", "pear"]), "strings");
        bool threw = false;
        try
        {
            words.Insert(null!);
        }
        catch (ArgumentNullException)
        {
            threw = true;
        }
        Check(threw, "null key rejected");
    }

    private static void AgainstSortedSet()
    {
        ulong x = 2463534242UL;
        var t = new BinarySearchTree<int>();
        var model = new SortedSet<int>();
        for (int op = 0; op < 200_000; op++)
        {
            x ^= x << 13;
            x ^= x >> 7;
            x ^= x << 17;
            int i = (int)(x % 2000);
            int key = i == 0 ? int.MinValue : i == 1999 ? int.MaxValue : (i * 1000003) - 1000000000;
            switch ((x >> 32) % 3)
            {
                case 0: Check(t.Insert(key) == model.Add(key), "insert"); break;
                case 1: Check(t.Remove(key) == model.Remove(key), "remove"); break;
                default: Check(t.Contains(key) == model.Contains(key), "contains"); break;
            }
            if (op % 1000 == 0)
            {
                Check(t.Count == model.Count, "count");
                Check(t.Inorder().SequenceEqual(model), "inorder vs SortedSet");
            }
        }
    }

    // 20,000 sorted keys make a chain. Walking it on a thread with a 256 KiB
    // stack shows the traversals do not recurse: a stack overflow there
    // would end the test process.
    private static void DeepChain()
    {
        var t = new BinarySearchTree<int>();
        for (int k = 0; k < 20_000; k++)
            t.Insert(k);
        bool done = false;
        var small = new System.Threading.Thread(() =>
        {
            Check(t.Height() == 19_999, "chain height");
            Check(t.Inorder().Count() == 20_000 && t.Postorder().First() == 19_999, "chain walks");
            Check(t.Preorder().First() == 0 && t.LevelOrder().Count() == 20_000, "chain preorder and level order");
            done = true;
        }, 256 * 1024);
        small.Start();
        small.Join();
        Check(done, "walks on a 256 KiB stack finished");
    }

    private static void DemoOutput()
    {
        var writer = new StringWriter { NewLine = "\n" };
        TextWriter original = Console.Out;
        Console.SetOut(writer);
        try
        {
            MyCPlus.BinaryTree.Program.Main();
        }
        finally
        {
            Console.SetOut(original);
        }
        string expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "BstDemo.txt")).Replace("\r", "", StringComparison.Ordinal);
        Check(writer.ToString() == expected, "demo output matches tests/expected/BstDemo.txt");
    }

    public static int Main()
    {
        Traversals();
        EmptyAndComparer();
        AgainstSortedSet();
        DeepChain();
        DemoOutput();
        if (s_failures > 0)
        {
            Console.Error.WriteLine($"{s_failures} check(s) failed");
            return 1;
        }
        Console.WriteLine("all binary tree tests passed");
        return 0;
    }
}
