using System;
using System.Globalization;

namespace MyCPlus.BinaryTree.RecursiveHeight;

/// <summary>
/// A recursive height on a chain of N nodes, the shape sorted insertion
/// gives a binary search tree. A stack overflow in .NET cannot be caught:
/// it ends the process.
/// </summary>
public static class Program
{
    private sealed class Node(Node? right)
    {
        public Node? Left { get; }
        public Node? Right { get; } = right;
    }

    // The same function as the C version: both subtrees, recursively.
    private static int Height(Node? n) => n is null ? -1 : 1 + Math.Max(Height(n.Left), Height(n.Right));

    public static int Main(string[] args)
    {
        if (args.Length != 1 || !int.TryParse(args[0], NumberStyles.None, CultureInfo.InvariantCulture, out int size) || size < 1)
        {
            Console.Error.WriteLine("usage: RecursiveHeight N");
            return 2;
        }
        Node? root = null;
        for (int i = 0; i < size; i++)     // linked directly: no O(n^2) insertion
            root = new Node(root);
        Console.Out.Flush();
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"n = {size:N0}: height {Height(root):N0}"));
        return 0;
    }
}
