using System;

namespace MyCPlus.PriorityQueue;

/// <summary>
/// A priority queue over integer priorities implemented as a minimum binary
/// heap: a smaller number is a higher priority. The heap is a complete tree
/// stored in a 0-based array, where slot <c>i</c> has children
/// <c>2i + 1</c> and <c>2i + 2</c> and parent <c>(i - 1) / 2</c>.
///
/// <see cref="Add"/> returns a handle that stays valid for the life of the
/// element, so <see cref="ChangePriority"/> finds the element through an index
/// map instead of searching the heap. Handles are non-negative and unique for
/// the life of the heap and are never reused, so a handle whose element was
/// popped, or a handle that came from a previous <see cref="Heapify"/> call,
/// stays invalid instead of resolving to a later element. Passing such a
/// handle to <see cref="ChangePriority"/> returns false and leaves the heap
/// unchanged.
///
/// Equal priorities are allowed, but the order between equal priorities is
/// unspecified and may change. <see cref="Peek"/> and <see cref="Pop"/> throw
/// <see cref="InvalidOperationException"/> on an empty heap. Not thread-safe.
/// </summary>
public sealed class MinHeap
{
    // Heap slot -> handle. This is the array a binary heap is built on.
    private int[] _heap = new int[4];

    // Handle -> current priority.
    private int[] _priority = new int[4];

    // Handle -> the heap slot that holds it, or -1 when the element is not in
    // the heap. This map is what makes change of priority O(log n): the handle
    // leads straight to the array position, and every swap repairs both.
    private int[] _slot = new int[4];

    // Number of elements in the heap.
    private int _count;

    // Number of handles issued so far. Handles are never reused.
    private int _handleCount;

    /// <summary>Number of elements in the priority queue.</summary>
    public int Count => _count;

    /// <summary>Whether the priority queue holds no elements.</summary>
    public bool IsEmpty => _count == 0;

    /// <summary>
    /// Inserts a priority and returns a handle that stays valid for the life of
    /// the element.
    /// </summary>
    public int Add(int priority)
    {
        EnsureHandleCapacity(_handleCount + 1);
        EnsureSlotCapacity(_count + 1);

        int handle = _handleCount;
        _handleCount = handle + 1;
        _priority[handle] = priority;
        _slot[handle] = _count;
        _heap[_count] = handle;
        _count++;
        SiftUp(_count - 1);
        return handle;
    }

    /// <summary>
    /// The smallest priority. Throws <see cref="InvalidOperationException"/>
    /// when the heap is empty.
    /// </summary>
    public int Peek()
    {
        if (_count == 0)
            throw new InvalidOperationException("Cannot peek an empty priority queue.");
        return _priority[_heap[0]];
    }

    /// <summary>
    /// Removes and returns the smallest priority. Throws
    /// <see cref="InvalidOperationException"/> when the heap is empty.
    /// </summary>
    public int Pop()
    {
        if (_count == 0)
            throw new InvalidOperationException("Cannot pop an empty priority queue.");

        int handle = _heap[0];
        int priority = _priority[handle];
        _count--;
        if (_count > 0)
        {
            // The last element fills the root slot, then sifts down.
            _heap[0] = _heap[_count];
            _slot[_heap[0]] = 0;
            SiftDown(0);
        }
        _slot[handle] = -1;
        return priority;
    }

    /// <summary>
    /// Moves the element with the given handle to a new priority, in either
    /// direction. Returns false and changes nothing when the handle is not
    /// valid, which includes a handle whose element was already popped.
    /// </summary>
    public bool ChangePriority(int handle, int priority)
    {
        if (handle < 0 || handle >= _handleCount)
            return false;

        int slot = _slot[handle];
        if (slot < 0)
            return false;

        int old = _priority[handle];
        if (priority == old)
            return true;

        _priority[handle] = priority;
        if (priority < old)
            SiftUp(slot);
        else
            SiftDown(slot);
        return true;
    }

    /// <summary>
    /// Replaces the contents of the heap with the given priorities, in O(n),
    /// by copying them into the array and repairing the tree bottom-up. Every
    /// element gets a new handle; handles issued before the call become invalid.
    /// </summary>
    public void Heapify(int[] priorities)
    {
        ArgumentNullException.ThrowIfNull(priorities);

        // The old elements are leaving the heap, so their handles go stale.
        for (int slot = 0; slot < _count; slot++)
            _slot[_heap[slot]] = -1;

        _count = priorities.Length;
        EnsureSlotCapacity(_count);
        EnsureHandleCapacity(_handleCount + _count);

        int firstHandle = _handleCount;
        _handleCount = firstHandle + _count;
        for (int slot = 0; slot < _count; slot++)
        {
            int handle = firstHandle + slot;
            _heap[slot] = handle;
            _priority[handle] = priorities[slot];
            _slot[handle] = slot;
        }

        // Every subtree of height one is a heap already, so start at the last
        // parent and repair towards the root. Each element moves at most once.
        for (int slot = (_count / 2) - 1; slot >= 0; slot--)
            SiftDown(slot);
    }

    private void SiftUp(int slot)
    {
        while (slot > 0)
        {
            int parent = (slot - 1) / 2;
            if (_priority[_heap[slot]] >= _priority[_heap[parent]])
                return;

            Swap(slot, parent);
            slot = parent;
        }
    }

    private void SiftDown(int slot)
    {
        while (true)
        {
            int left = (2 * slot) + 1;
            if (left >= _count)
                return;

            int smallest = left;
            int right = left + 1;
            if (right < _count && _priority[_heap[right]] < _priority[_heap[left]])
                smallest = right;

            if (_priority[_heap[slot]] <= _priority[_heap[smallest]])
                return;

            Swap(slot, smallest);
            slot = smallest;
        }
    }

    private void Swap(int a, int b)
    {
        int temp = _heap[a];
        _heap[a] = _heap[b];
        _heap[b] = temp;
        _slot[_heap[a]] = a;
        _slot[_heap[b]] = b;
    }

    private void EnsureSlotCapacity(int needed)
    {
        if (_heap.Length >= needed)
            return;
        int capacity = _heap.Length;
        while (capacity < needed)
            capacity *= 2;
        Array.Resize(ref _heap, capacity);
    }

    private void EnsureHandleCapacity(int needed)
    {
        if (_priority.Length >= needed)
            return;
        int capacity = _priority.Length;
        while (capacity < needed)
            capacity *= 2;
        Array.Resize(ref _priority, capacity);
        Array.Resize(ref _slot, capacity);
    }
}
