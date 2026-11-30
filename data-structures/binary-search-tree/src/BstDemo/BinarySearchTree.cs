using System;
using System.Collections.Generic;

namespace MyCPlus.Bst;

/// <summary>
/// A binary search tree with unique keys, ordered by the natural
/// <see cref="IComparable{T}"/> comparison of <typeparamref name="TKey"/>.
/// Every node also stores the size of its subtree, which is what makes
/// <see cref="Rank"/> and <see cref="TrySelect"/> run in O(height) without
/// walking the keys. Height is counted in edges: -1 for an empty tree, 0 for
/// a single node. Optional results use the Try pattern, a duplicate insert is
/// a no-op that returns false, and keys may not be null. Not thread-safe.
/// </summary>
public sealed class BinarySearchTree<TKey>
    where TKey : IComparable<TKey>
{
    private sealed class Node(TKey key)
    {
        public TKey Key { get; set; } = key;

        public Node? Left { get; set; }

        public Node? Right { get; set; }

        // Number of keys in this subtree, this node included.
        public int Size { get; set; } = 1;
    }

    private Node? _root;

    /// <summary>Number of keys in the tree.</summary>
    public int Count => _root?.Size ?? 0;

    /// <summary>
    /// Inserts a key. Returns false when the key was already present, in which
    /// case nothing changes.
    /// </summary>
    public bool Insert(TKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (_root is null)
        {
            _root = new Node(key);
            return true;
        }

        // Nodes on the search path: each of them gains one key in its subtree.
        var path = new List<Node>();
        Node node = _root;
        while (true)
        {
            int order = key.CompareTo(node.Key);
            if (order == 0)
                return false;

            path.Add(node);
            if (order < 0)
            {
                if (node.Left is null)
                {
                    node.Left = new Node(key);
                    break;
                }
                node = node.Left;
            }
            else
            {
                if (node.Right is null)
                {
                    node.Right = new Node(key);
                    break;
                }
                node = node.Right;
            }
        }

        foreach (Node ancestor in path)
            ancestor.Size++;
        return true;
    }

    /// <summary>Reports whether the key is present.</summary>
    public bool Contains(TKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        Node? node = _root;
        while (node is not null)
        {
            int order = key.CompareTo(node.Key);
            if (order == 0)
                return true;
            node = order < 0 ? node.Left : node.Right;
        }
        return false;
    }

    /// <summary>
    /// Removes a key, covering the leaf, one-child and two-child cases. The
    /// two-child case copies the in-order successor's key into the node and
    /// unlinks the successor node instead. Returns false when the key was
    /// already missing.
    /// </summary>
    public bool Remove(TKey key)
    {
        ArgumentNullException.ThrowIfNull(key);

        // Ancestors of the node that is actually unlinked, root first. Every
        // one of them loses one key from its subtree size.
        var ancestors = new List<Node>();
        Node? node = _root;
        while (node is not null)
        {
            int order = key.CompareTo(node.Key);
            if (order == 0)
                break;
            ancestors.Add(node);
            node = order < 0 ? node.Left : node.Right;
        }
        if (node is null)
            return false;

        if (node.Left is not null && node.Right is not null)
        {
            // Two children: move to the in-order successor, the leftmost node
            // of the right subtree, then unlink the successor. It has no left
            // child, so unlinking it is the easy case.
            Node successorParent = node;
            Node successor = node.Right;
            node.Size--;
            while (successor.Left is not null)
            {
                successorParent = successor;
                successorParent.Size--;
                successor = successor.Left;
            }
            node.Key = successor.Key;
            Node? child = successor.Right;
            if (successorParent == node)
                successorParent.Right = child;
            else
                successorParent.Left = child;
        }
        else
        {
            Node? child = node.Left ?? node.Right;
            if (ancestors.Count == 0)
                _root = child;
            else if (ancestors[^1].Left == node)
                ancestors[^1].Left = child;
            else
                ancestors[^1].Right = child;
        }

        foreach (Node ancestor in ancestors)
            ancestor.Size--;
        return true;
    }

    /// <summary>
    /// Height in edges: -1 for an empty tree, 0 for a single node. The walk is
    /// level by level, so a tree as deep as it is large cannot overflow the
    /// call stack.
    /// </summary>
    public int Height()
    {
        if (_root is null)
            return -1;
        int height = -1;
        var level = new List<Node> { _root };
        while (level.Count > 0)
        {
            height++;
            var next = new List<Node>();
            foreach (Node node in level)
            {
                if (node.Left is not null)
                    next.Add(node.Left);
                if (node.Right is not null)
                    next.Add(node.Right);
            }
            level = next;
        }
        return height;
    }

    /// <summary>
    /// Every key in ascending order. Yields without recursion.
    /// </summary>
    public IEnumerable<TKey> InOrder()
    {
        var stack = new Stack<Node>();
        Node? node = _root;
        while (node is not null || stack.Count > 0)
        {
            while (node is not null)
            {
                stack.Push(node);
                node = node.Left;
            }
            node = stack.Pop();
            yield return node.Key;
            node = node.Right;
        }
    }

    /// <summary>Smallest key. Returns false and leaves the key at its default when empty.</summary>
    public bool TryMin(out TKey key)
    {
        Node? node = _root;
        if (node is null)
        {
            key = default!;
            return false;
        }
        while (node.Left is not null)
            node = node.Left;
        key = node.Key;
        return true;
    }

    /// <summary>Largest key. Returns false and leaves the key at its default when empty.</summary>
    public bool TryMax(out TKey key)
    {
        Node? node = _root;
        if (node is null)
        {
            key = default!;
            return false;
        }
        while (node.Right is not null)
            node = node.Right;
        key = node.Key;
        return true;
    }

    /// <summary>
    /// The smallest stored key greater than <paramref name="key"/>, the same
    /// answer whether or not that key is stored. Returns false when no stored
    /// key is greater.
    /// </summary>
    public bool TrySuccessor(TKey key, out TKey successor)
    {
        ArgumentNullException.ThrowIfNull(key);
        Node? candidate = null;
        Node? node = _root;
        while (node is not null)
        {
            if (key.CompareTo(node.Key) < 0)
            {
                candidate = node;
                node = node.Left;
            }
            else
            {
                node = node.Right;
            }
        }
        successor = candidate is null ? default! : candidate.Key;
        return candidate is not null;
    }

    /// <summary>
    /// The largest stored key smaller than <paramref name="key"/>, the same
    /// answer whether or not that key is stored. Returns false when no stored
    /// key is smaller.
    /// </summary>
    public bool TryPredecessor(TKey key, out TKey predecessor)
    {
        ArgumentNullException.ThrowIfNull(key);
        Node? candidate = null;
        Node? node = _root;
        while (node is not null)
        {
            if (key.CompareTo(node.Key) > 0)
            {
                candidate = node;
                node = node.Right;
            }
            else
            {
                node = node.Left;
            }
        }
        predecessor = candidate is null ? default! : candidate.Key;
        return candidate is not null;
    }

    /// <summary>
    /// The largest stored key less than or equal to <paramref name="key"/>.
    /// Returns false when no stored key is small enough.
    /// </summary>
    public bool TryFloor(TKey key, out TKey floor)
    {
        ArgumentNullException.ThrowIfNull(key);
        Node? candidate = null;
        Node? node = _root;
        while (node is not null)
        {
            if (key.CompareTo(node.Key) >= 0)
            {
                candidate = node;
                node = node.Right;
            }
            else
            {
                node = node.Left;
            }
        }
        floor = candidate is null ? default! : candidate.Key;
        return candidate is not null;
    }

    /// <summary>
    /// The smallest stored key greater than or equal to <paramref name="key"/>.
    /// Returns false when no stored key is large enough.
    /// </summary>
    public bool TryCeiling(TKey key, out TKey ceiling)
    {
        ArgumentNullException.ThrowIfNull(key);
        Node? candidate = null;
        Node? node = _root;
        while (node is not null)
        {
            if (key.CompareTo(node.Key) <= 0)
            {
                candidate = node;
                node = node.Left;
            }
            else
            {
                node = node.Right;
            }
        }
        ceiling = candidate is null ? default! : candidate.Key;
        return candidate is not null;
    }

    /// <summary>Number of stored keys strictly less than <paramref name="key"/>.</summary>
    public int Rank(TKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        int rank = 0;
        Node? node = _root;
        while (node is not null)
        {
            int order = key.CompareTo(node.Key);
            if (order <= 0)
            {
                node = node.Left;
            }
            else
            {
                rank += Size(node.Left) + 1;
                node = node.Right;
            }
        }
        return rank;
    }

    /// <summary>
    /// The key with exactly <paramref name="rank"/> stored keys smaller than it.
    /// The rank is 0-based: rank 0 is the minimum and Count - 1 is the maximum.
    /// Returns false when the rank is outside that range.
    /// </summary>
    public bool TrySelect(int rank, out TKey key)
    {
        if (rank < 0 || rank >= Count)
        {
            key = default!;
            return false;
        }
        Node node = _root!;
        while (true)
        {
            int leftSize = Size(node.Left);
            if (rank < leftSize)
            {
                node = node.Left!;
            }
            else if (rank == leftSize)
            {
                key = node.Key;
                return true;
            }
            else
            {
                rank -= leftSize + 1;
                node = node.Right!;
            }
        }
    }

    private static int Size(Node? node) => node?.Size ?? 0;
}
