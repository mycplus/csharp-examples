using System;

namespace MyCPlus.Queue.Linked;

/// <summary>A queue built on a singly linked list with head and tail pointers. Not thread-safe.</summary>
public sealed class LinkedQueue<T>
{
    private sealed class Node(T value)
    {
        public T Value { get; } = value;
        public Node? Next { get; set; }   // the node behind this one
    }

    private Node? _head;
    private Node? _tail;

    public int Count { get; private set; }
    public bool IsEmpty => _head is null;

    public void Push(T value)
    {
        var node = new Node(value);
        if (_tail is null)
            _head = node;
        else
            _tail.Next = node;
        _tail = node;
        Count++;
    }

    public T Pop()
    {
        T value = Peek();
        _head = _head!.Next;
        if (_head is null)
            _tail = null;
        Count--;
        return value;
    }

    public bool TryPop(out T value)
    {
        if (_head is null)
        {
            value = default!;
            return false;
        }
        value = Pop();
        return true;
    }

    public T Peek()
    {
        if (_head is null)
            throw new InvalidOperationException("Pop or Peek on an empty queue.");
        return _head.Value;
    }

    public bool TryPeek(out T value)
    {
        if (_head is null)
        {
            value = default!;
            return false;
        }
        value = _head.Value;
        return true;
    }
}
