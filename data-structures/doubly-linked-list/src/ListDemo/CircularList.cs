using System;
using System.Collections.Generic;

namespace MyCPlus.DoublyLinkedList;

// src/ListDemo/CircularList.cs: the article's circular doubly linked list with a
// sentinel node. Build: dotnet build DoublyLinkedList.slnx -c Release
/// <summary>
/// A circular doubly linked list of <typeparamref name="T"/> values with one
/// private sentinel node and a maintained count.
///
/// The sentinel is never a stored value. When the list is empty its next and
/// prev links point at itself. Otherwise the sentinel's next is the first node,
/// its prev is the last node, the last node's next points back at the sentinel
/// and the first node's prev points back at the sentinel. Every real node
/// therefore has a previous and a next, so adding and removing at either end
/// runs one code path instead of the four null-checked cases a head/tail list
/// needs.
///
/// A node handle returned by <see cref="Find"/> can be removed in O(1) without
/// searching. A handle is live only while its node is linked; removing the node
/// clears the handle's links and <see cref="RemoveNode"/> rejects a stale handle
/// with false rather than dereferencing it. Not thread-safe.
/// </summary>
public sealed class CircularList<T>
{
    // The sentinel stands in for the missing first and last node. Its value is
    // never stored or returned.
    private readonly Node _sentinel;

    // Maintained by every mutation, never computed by walking the ring.
    private int _count;

    /// <summary>Creates an empty ring whose sentinel points at itself.</summary>
    public CircularList()
    {
        _sentinel = new Node(default!);
        _sentinel.Owner = this;
        _sentinel.Prev = _sentinel;
        _sentinel.Next = _sentinel;
    }

    /// <summary>
    /// An opaque handle to one node of one list. <see cref="Find"/> returns a
    /// handle and <see cref="RemoveNode"/> removes that exact node in O(1)
    /// without searching. The links stay private, so a handle cannot be used to
    /// rewrite the ring.
    /// </summary>
    public sealed class Node
    {
        internal Node(T value)
        {
            Value = value;
        }

        /// <summary>The stored value, which never changes while the node is linked.</summary>
        public T Value { get; }

        // The list the node is linked into, or null once the node is removed.
        internal CircularList<T>? Owner { get; set; }

        // The ring links, null only on a removed node.
        internal Node? Prev { get; set; }

        internal Node? Next { get; set; }
    }

    /// <summary>Number of stored values, maintained by every mutation.</summary>
    public int Count => _count;

    /// <summary>Whether the list holds no values.</summary>
    public bool IsEmpty => _count == 0;

    /// <summary>
    /// The first value. Throws <see cref="InvalidOperationException"/> when the
    /// list is empty.
    /// </summary>
    public T Front()
    {
        if (_count == 0)
            throw new InvalidOperationException("The list is empty.");
        return _sentinel.Next!.Value;
    }

    /// <summary>
    /// The last value. Throws <see cref="InvalidOperationException"/> when the
    /// list is empty.
    /// </summary>
    public T Back()
    {
        if (_count == 0)
            throw new InvalidOperationException("The list is empty.");
        return _sentinel.Prev!.Value;
    }

    /// <summary>Prepends a value: one pointer write set, with no special empty case.</summary>
    public void AddFirst(T value)
    {
        LinkAfter(_sentinel, new Node(value));
    }

    /// <summary>Appends a value: it is inserted between the last node and the sentinel.</summary>
    public void AddLast(T value)
    {
        LinkAfter(_sentinel.Prev!, new Node(value));
    }

    /// <summary>
    /// Removes and returns the first value. Throws
    /// <see cref="InvalidOperationException"/> when the list is empty.
    /// </summary>
    public T RemoveFirst()
    {
        if (_count == 0)
            throw new InvalidOperationException("The list is empty.");
        Node node = _sentinel.Next!;
        Unlink(node);
        return node.Value;
    }

    /// <summary>
    /// Removes and returns the last value. Throws
    /// <see cref="InvalidOperationException"/> when the list is empty.
    /// </summary>
    public T RemoveLast()
    {
        if (_count == 0)
            throw new InvalidOperationException("The list is empty.");
        Node node = _sentinel.Prev!;
        Unlink(node);
        return node.Value;
    }

    /// <summary>
    /// Inserts <paramref name="newValue"/> directly before the first node that
    /// holds <paramref name="value"/> and returns true. Returns false and
    /// changes nothing when no node holds the value.
    /// </summary>
    public bool InsertBefore(T value, T newValue)
    {
        Node? target = Find(value);
        if (target is null)
            return false;

        LinkAfter(target.Prev!, new Node(newValue));
        return true;
    }

    /// <summary>
    /// Inserts <paramref name="newValue"/> directly after the first node that
    /// holds <paramref name="value"/> and returns true. Returns false and
    /// changes nothing when no node holds the value.
    /// </summary>
    public bool InsertAfter(T value, T newValue)
    {
        Node? target = Find(value);
        if (target is null)
            return false;

        LinkAfter(target, new Node(newValue));
        return true;
    }

    /// <summary>
    /// Removes the first node that holds <paramref name="value"/> and returns
    /// true. Returns false and changes nothing when no node holds the value.
    /// </summary>
    public bool RemoveValue(T value)
    {
        Node? node = Find(value);
        if (node is null)
            return false;

        Unlink(node);
        return true;
    }

    /// <summary>
    /// The first handle that holds <paramref name="value"/>, or null when no
    /// node holds it. The handle stays live until its node is removed.
    /// </summary>
    public Node? Find(T value)
    {
        for (Node node = _sentinel.Next!; !ReferenceEquals(node, _sentinel); node = node.Next!)
        {
            if (EqualityComparer<T>.Default.Equals(node.Value, value))
                return node;
        }
        return null;
    }

    /// <summary>
    /// Removes the node behind a live handle in O(1), without searching, and
    /// returns true. Returns false and changes nothing when the handle is stale
    /// or belongs to another list. Throws <see cref="ArgumentNullException"/>
    /// when the handle is null.
    /// </summary>
    public bool RemoveNode(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (!ReferenceEquals(node.Owner, this))
            return false;

        Unlink(node);
        return true;
    }

    /// <summary>
    /// Moves the first <paramref name="k"/> values to the end in O(k) pointer
    /// moves, cutting the ring at one node and splicing the two pieces back
    /// together. A k of 0, a multiple of the current count, or a list of fewer
    /// than two values changes nothing. Throws
    /// <see cref="ArgumentOutOfRangeException"/> when k is negative.
    /// </summary>
    public void RotateLeft(int k)
    {
        if (k < 0)
            throw new ArgumentOutOfRangeException(nameof(k), k, "The rotation count cannot be negative.");
        if (_count < 2)
            return;

        k %= _count;
        if (k == 0)
            return;

        // Walk to the last moved node, then cut the ring after it.
        Node lastMoved = _sentinel.Next!;
        for (int step = 1; step < k; step++)
            lastMoved = lastMoved.Next!;

        Node firstMoved = _sentinel.Next!;
        Node newFirst = lastMoved.Next!;
        Node oldLast = _sentinel.Prev!;

        // The sentinel now sits between the old last node and the new first
        // node, and the two cut ends are joined to close the ring again.
        _sentinel.Next = newFirst;
        newFirst.Prev = _sentinel;
        _sentinel.Prev = lastMoved;
        lastMoved.Next = _sentinel;
        oldLast.Next = firstMoved;
        firstMoved.Prev = oldLast;
    }

    /// <summary>Values from first to last as a new array.</summary>
    public T[] Forward()
    {
        var values = new T[_count];
        int index = 0;
        for (Node node = _sentinel.Next!; !ReferenceEquals(node, _sentinel); node = node.Next!)
            values[index++] = node.Value;
        return values;
    }

    /// <summary>
    /// Values from last to first as a new array. This walk follows prev links,
    /// so it checks the pointers the forward walk does not read.
    /// </summary>
    public T[] Reverse()
    {
        var values = new T[_count];
        int index = 0;
        for (Node node = _sentinel.Prev!; !ReferenceEquals(node, _sentinel); node = node.Prev!)
            values[index++] = node.Value;
        return values;
    }

    /// <summary>Removes every node and leaves the empty ring.</summary>
    public void Clear()
    {
        Node node = _sentinel.Next!;
        while (!ReferenceEquals(node, _sentinel))
        {
            Node next = node.Next!;
            node.Owner = null;
            node.Prev = null;
            node.Next = null;
            node = next;
        }

        _sentinel.Next = _sentinel;
        _sentinel.Prev = _sentinel;
        _count = 0;
    }

    // The sentinel, exposed to the test assembly only so the ring invariants
    // can be checked directly.
    internal Node Sentinel => _sentinel;

    // Links a fresh node between previous and its current next: the one
    // primitive that both ends of the list and both insert operations share.
    private void LinkAfter(Node previous, Node node)
    {
        Node next = previous.Next!;
        node.Owner = this;
        node.Prev = previous;
        node.Next = next;
        previous.Next = node;
        next.Prev = node;
        _count++;
    }

    // Removes a linked node and clears its links, so the handle cannot be used
    // to reach the ring it just left.
    private void Unlink(Node node)
    {
        node.Prev!.Next = node.Next;
        node.Next!.Prev = node.Prev;
        node.Owner = null;
        node.Prev = null;
        node.Next = null;
        _count--;
    }
}
