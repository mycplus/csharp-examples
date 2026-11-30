using System;
using System.Collections.Generic;

namespace MyCPlus.HashTable.Chain;

/// <summary>
/// A hash map with separate chaining: one singly linked list per bucket.
/// Keys and values may not be null. Not thread-safe.
/// </summary>
public sealed class ChainMap<TKey, TValue>
    where TKey : notnull
{
    private sealed class Node
    {
        public Node(TKey key, TValue value)
        {
            Key = key;
            Value = value;
        }

        public TKey Key { get; }

        public TValue Value { get; set; }

        public Node? Next { get; set; }
    }

    private static readonly EqualityComparer<TKey> s_comparer = EqualityComparer<TKey>.Default;

    private Node?[] _buckets = new Node?[8];
    private int _count;

    /// <summary>Live entries in the map.</summary>
    public int Count => _count;

    /// <summary>Bucket slots. Starts at 8 and doubles; always a power of two.</summary>
    public int Capacity => _buckets.Length;

    /// <summary>Inserts a new key or overwrites the value of an existing one.</summary>
    public void Put(TKey key, TValue value)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(value);

        int bucket = Bucket(key);
        for (Node? node = _buckets[bucket]; node is not null; node = node.Next)
        {
            if (s_comparer.Equals(node.Key, key))
            {
                node.Value = value;   // an update never grows the table
                return;
            }
        }

        // Grow before the new key goes in, never after: the demo's sizes and
        // the capacity it prints depend on this order.
        if (_count + 1 > (_buckets.Length * 3) / 4)
            Grow();

        bucket = Bucket(key);
        _buckets[bucket] = new Node(key, value) { Next = _buckets[bucket] };
        _count++;
    }

    /// <summary>
    /// Looks up a key. Returns false when the key is missing and leaves
    /// <paramref name="value"/> at its default value.
    /// </summary>
    public bool TryGet(TKey key, out TValue value)
    {
        ArgumentNullException.ThrowIfNull(key);
        for (Node? node = _buckets[Bucket(key)]; node is not null; node = node.Next)
        {
            if (s_comparer.Equals(node.Key, key))
            {
                value = node.Value;
                return true;
            }
        }
        value = default!;
        return false;
    }

    /// <summary>Removes a key. Returns false when the key is missing.</summary>
    public bool Remove(TKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        int bucket = Bucket(key);
        Node? previous = null;
        for (Node? node = _buckets[bucket]; node is not null; node = node.Next)
        {
            if (s_comparer.Equals(node.Key, key))
            {
                if (previous is null)
                    _buckets[bucket] = node.Next;
                else
                    previous.Next = node.Next;
                _count--;
                return true;
            }
            previous = node;
        }
        return false;
    }

    /// <summary>Reports whether a key is present without copying its value.</summary>
    public bool ContainsKey(TKey key)
    {
        return TryGet(key, out _);
    }

    // Doubling is amortized O(1) per insert. Only live entries are rehashed,
    // and each node keeps its identity, so nothing is allocated per entry.
    private void Grow()
    {
        var grown = new Node?[_buckets.Length * 2];
        foreach (Node? head in _buckets)
        {
            Node? node = head;
            while (node is not null)
            {
                Node? next = node.Next;
                int bucket = Bucket(node.Key, grown.Length);
                node.Next = grown[bucket];
                grown[bucket] = node;
                node = next;
            }
        }
        _buckets = grown;
    }

    private int Bucket(TKey key)
    {
        return Bucket(key, _buckets.Length);
    }

    private static int Bucket(TKey key, int capacity)
    {
        // Hash codes can be negative; the unsigned remainder is in [0, capacity).
        uint hash = (uint)s_comparer.GetHashCode(key);
        return (int)(hash % (uint)capacity);
    }
}
