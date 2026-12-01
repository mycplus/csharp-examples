using System;

namespace MyCPlus.Queue;

/// <summary>A fixed-capacity circular queue. Push returns false when full. Not thread-safe.</summary>
public sealed class RingQueue<T>
{
    private readonly T[] _items;
    private int _head;
    private int _count;

    public RingQueue(int capacity)
    {
        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be positive.");
        _items = new T[capacity];
    }

    public int Capacity => _items.Length;
    public int Count => _count;
    public bool IsEmpty => _count == 0;
    public bool IsFull => _count == _items.Length;

    // The capacity is the number of slots, not one less: all capacity slots
    // are usable because a separate count tells full from empty.
    public bool Push(T value)
    {
        if (_count == _items.Length)
            return false;
        _items[Physical(_count)] = value;
        _count++;
        return true;
    }

    public T Pop()
    {
        T value = Peek();
        _items[_head] = default!;   // drop the reference so the GC can reclaim it
        _head = (_head + 1) % _items.Length;
        _count--;
        return value;
    }

    public bool TryPop(out T value)
    {
        if (_count == 0)
        {
            value = default!;
            return false;
        }
        value = Pop();
        return true;
    }

    public T Peek()
    {
        if (_count == 0)
            throw new InvalidOperationException("Pop or Peek on an empty queue.");
        return _items[_head];
    }

    public bool TryPeek(out T value)
    {
        if (_count == 0)
        {
            value = default!;
            return false;
        }
        value = _items[_head];
        return true;
    }

    // Logical offset to array index, without the int overflow of _head + offset.
    private int Physical(int offset)
    {
        int untilEnd = _items.Length - _head;
        return offset < untilEnd ? _head + offset : offset - untilEnd;
    }
}
