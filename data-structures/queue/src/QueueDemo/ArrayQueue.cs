using System;

namespace MyCPlus.Queue;

/// <summary>A growable circular array queue. Not thread-safe.</summary>
public sealed class ArrayQueue<T>
{
    private T[] _items = new T[8];
    private int _head;    // index of the front element
    private int _count;

    public int Count => _count;
    public bool IsEmpty => _count == 0;

    public void Push(T value)
    {
        if (_count == _items.Length)
            Grow();
        _items[Physical(_count)] = value;
        _count++;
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

    // Doubling copies the queue in logical order, from the head through both
    // wrapped runs. Copying the buffer in physical order would rotate the
    // elements once the head has moved.
    private void Grow()
    {
        // Doubling in long arithmetic cannot wrap; Array.MaxLength caps it.
        int newLength = (int)Math.Min(2L * _items.Length, Array.MaxLength);
        if (newLength == _items.Length)
            throw new InvalidOperationException("Queue is full.");
        var grown = new T[newLength];
        for (int i = 0; i < _count; i++)
            grown[i] = _items[Physical(i)];
        _items = grown;
        _head = 0;
    }

    // Logical offset (0 is the front) to array index, without computing
    // _head + offset, which could overflow near Array.MaxLength.
    private int Physical(int offset)
    {
        int untilEnd = _items.Length - _head;
        return offset < untilEnd ? _head + offset : offset - untilEnd;
    }
}
