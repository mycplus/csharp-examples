using System;
using System.Collections.Generic;

namespace MyCPlus.BinaryTree;

/// <summary>
/// A binary search tree with unique keys. Insert, search, remove and the
/// traversals use loops, an explicit stack or a queue, so a tree as deep as
/// it is large cannot overflow the call stack. Not thread-safe.
/// </summary>
public sealed class BinarySearchTree<T>
{
    private sealed class Node(T key)
    {
        public T Key { get; set; } = key;
        public Node? Left { get; set; }    // keys that compare before Key
        public Node? Right { get; set; }   // keys that compare after Key
    }

    private readonly IComparer<T> _cmp;
    private Node? _root;

    public BinarySearchTree() : this(Comparer<T>.Default) { }

    public BinarySearchTree(IComparer<T> comparer)
    {
        ArgumentNullException.ThrowIfNull(comparer);
        _cmp = comparer;
    }

    public int Count { get; private set; }

    /// <summary>Returns false if an equal key was already present.</summary>
    public bool Insert(T key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (_root is null)
        {
            _root = new Node(key);
            Count++;
            return true;
        }
        Node n = _root;
        while (true)
        {
            int c = _cmp.Compare(key, n.Key);
            if (c == 0)
                return false;
            Node? next = c < 0 ? n.Left : n.Right;
            if (next is null)
            {
                if (c < 0)
                    n.Left = new Node(key);
                else
                    n.Right = new Node(key);
                Count++;
                return true;
            }
            n = next;
        }
    }

    public bool Contains(T key)
    {
        Node? n = _root;
        while (n is not null)
        {
            int c = _cmp.Compare(key, n.Key);
            if (c == 0)
                return true;
            n = c < 0 ? n.Left : n.Right;
        }
        return false;
    }

    /// <summary>Returns false if the key was not present.</summary>
    public bool Remove(T key)
    {
        Node? parent = null;
        Node? n = _root;
        int c;
        while (n is not null && (c = _cmp.Compare(key, n.Key)) != 0)
        {
            parent = n;
            n = c < 0 ? n.Left : n.Right;
        }
        if (n is null)
            return false;
        if (n.Left is not null && n.Right is not null)
        {
            // Two children: copy the successor's key in, then remove the
            // successor, which has no left child.
            Node succParent = n;
            Node succ = n.Right;
            while (succ.Left is not null)
            {
                succParent = succ;
                succ = succ.Left;
            }
            n.Key = succ.Key;
            parent = succParent;
            n = succ;
        }
        Node? child = n.Left ?? n.Right;
        if (parent is null)
            _root = child;
        else if (parent.Left == n)
            parent.Left = child;
        else
            parent.Right = child;
        Count--;
        return true;
    }

    public IEnumerable<T> Preorder()
    {
        var stack = new Stack<Node>();
        if (_root is not null)
            stack.Push(_root);
        while (stack.Count > 0)
        {
            Node n = stack.Pop();
            yield return n.Key;
            if (n.Right is not null)
                stack.Push(n.Right);    // pushed first, so visited second
            if (n.Left is not null)
                stack.Push(n.Left);
        }
    }

    public IEnumerable<T> Inorder()
    {
        var stack = new Stack<Node>();
        Node? n = _root;
        while (n is not null || stack.Count > 0)
        {
            if (n is not null)
            {
                stack.Push(n);
                n = n.Left;
            }
            else
            {
                n = stack.Pop();
                yield return n.Key;
                n = n.Right;
            }
        }
    }

    /// <summary>Preorder with the children swapped, reversed.</summary>
    public IEnumerable<T> Postorder()
    {
        var stack = new Stack<Node>();
        var output = new Stack<T>();
        if (_root is not null)
            stack.Push(_root);
        while (stack.Count > 0)
        {
            Node n = stack.Pop();
            output.Push(n.Key);
            if (n.Left is not null)
                stack.Push(n.Left);
            if (n.Right is not null)
                stack.Push(n.Right);
        }
        return output;
    }

    public IEnumerable<T> LevelOrder()
    {
        var queue = new Queue<Node>();
        if (_root is not null)
            queue.Enqueue(_root);
        while (queue.Count > 0)
        {
            Node n = queue.Dequeue();
            yield return n.Key;
            if (n.Left is not null)
                queue.Enqueue(n.Left);
            if (n.Right is not null)
                queue.Enqueue(n.Right);
        }
    }

    /// <summary>Height in edges: -1 for an empty tree. Counts levels.</summary>
    public int Height()
    {
        var level = new List<Node>();
        if (_root is not null)
            level.Add(_root);
        int h = -1;
        while (level.Count > 0)
        {
            h++;
            var next = new List<Node>();
            foreach (Node n in level)
            {
                if (n.Left is not null)
                    next.Add(n.Left);
                if (n.Right is not null)
                    next.Add(n.Right);
            }
            level = next;
        }
        return h;
    }
}
