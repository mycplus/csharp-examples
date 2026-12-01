using System;
using System.Collections.Generic;

namespace MyCPlus.HashTable.Open;

/// <summary>
/// A hash map with open addressing and linear probing. A removed slot becomes
/// a tombstone, so lookups keep probing past it, and an insert reuses the first
/// tombstone it meets. Keys and values may not be null. Not thread-safe.
/// </summary>
public sealed class OpenMap<TKey, TValue>
    where TKey : notnull
{
    private enum Slot : byte
    {
        Empty,
        Occupied,
        Tombstone,
    }

    private static readonly EqualityComparer<TKey> s_comparer = EqualityComparer<TKey>.Default;

    private TKey[] _keys = new TKey[8];
    private TValue[] _values = new TValue[8];
    private Slot[] _slots = new Slot[8];
    private int _count;
    private int _tombstones;

    /// <summary>Live entries in the map.</summary>
    public int Count => _count;

    /// <summary>Table slots. Starts at 8 and doubles; always a power of two.</summary>
    public int Capacity => _slots.Length;

    /// <summary>Tombstone slots left by removals; a rehash drops them.</summary>
    public int Tombstones => _tombstones;

    /// <summary>Inserts a new key or overwrites the value of an existing one.</summary>
    public void Put(TKey key, TValue value)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(value);

        int existing = Find(key);
        if (existing >= 0)
        {
            _values[existing] = value;   // an update never grows the table
            return;
        }

        // Grow before the new key goes in, never after: the demo's sizes and
        // the capacity it prints depend on this order. Tombstones count toward
        // the threshold too: double when the live entries need it, otherwise
        // rebuild at the same size to drop the tombstones.
        int limit = (_slots.Length * 3) / 4;
        if (_count + 1 > limit)
            Rehash(_slots.Length * 2);
        else if (_count + _tombstones + 1 > limit)
            Rehash(_slots.Length);

        Insert(key, value);
        _count++;
    }

    /// <summary>
    /// Looks up a key. Returns false when the key is missing and leaves
    /// <paramref name="value"/> at its default value.
    /// </summary>
    public bool TryGet(TKey key, out TValue value)
    {
        ArgumentNullException.ThrowIfNull(key);
        int slot = Find(key);
        if (slot < 0)
        {
            value = default!;
            return false;
        }
        value = _values[slot];
        return true;
    }

    /// <summary>
    /// Removes a key and marks its slot as a tombstone. Returns false when the
    /// key is missing.
    /// </summary>
    public bool Remove(TKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        int slot = Find(key);
        if (slot < 0)
            return false;
        _slots[slot] = Slot.Tombstone;
        _keys[slot] = default!;      // drop the reference so the GC can reclaim it
        _values[slot] = default!;
        _count--;
        _tombstones++;
        return true;
    }

    /// <summary>Reports whether a key is present without copying its value.</summary>
    public bool ContainsKey(TKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return Find(key) >= 0;
    }

    // Walks the probe chain from the key's home slot. A tombstone is skipped: a
    // removed key must not stop the search for a key that was probed past it. An
    // empty slot ends the chain, and a full table ends it after capacity steps,
    // so a broken probe can never loop forever.
    private int Find(TKey key)
    {
        int home = Bucket(key);
        for (int step = 0; step < _slots.Length; step++)
        {
            int slot = (home + step) % _slots.Length;
            if (_slots[slot] == Slot.Empty)
                return -1;
            if (_slots[slot] == Slot.Occupied && s_comparer.Equals(_keys[slot], key))
                return slot;
        }
        return -1;
    }

    // Linear probing for an absent key: reuse the first tombstone on the chain,
    // or take the empty slot that ends it. The loop is bounded by the capacity.
    private void Insert(TKey key, TValue value)
    {
        int home = Bucket(key);
        int target = -1;
        for (int step = 0; step < _slots.Length; step++)
        {
            int slot = (home + step) % _slots.Length;
            if (_slots[slot] == Slot.Empty)
            {
                if (target < 0)
                    target = slot;
                break;
            }
            if (target < 0 && _slots[slot] == Slot.Tombstone)
                target = slot;
        }

        // The load factor policy keeps live entries at or below 3/4 of the
        // slots, so at least one slot on the chain is empty or a tombstone.
        if (target < 0)
            throw new InvalidOperationException("The table is full.");

        if (_slots[target] == Slot.Tombstone)
            _tombstones--;           // the insert reuses the tombstone
        _keys[target] = key;
        _values[target] = value;
        _slots[target] = Slot.Occupied;
    }

    // Rebuilds at newCapacity, the same size or double. Doubling is amortized
    // O(1) per insert. Rehashing copies only live entries, so every tombstone
    // disappears in the new table.
    private void Rehash(int newCapacity)
    {
        TKey[] oldKeys = _keys;
        TValue[] oldValues = _values;
        Slot[] oldSlots = _slots;
        _keys = new TKey[newCapacity];
        _values = new TValue[newCapacity];
        _slots = new Slot[newCapacity];
        _tombstones = 0;
        for (int slot = 0; slot < oldSlots.Length; slot++)
        {
            if (oldSlots[slot] == Slot.Occupied)
                Insert(oldKeys[slot], oldValues[slot]);
        }
    }

    private int Bucket(TKey key)
    {
        // Hash codes can be negative; the unsigned remainder is in [0, capacity).
        uint hash = (uint)s_comparer.GetHashCode(key);
        return (int)(hash % (uint)_slots.Length);
    }
}
