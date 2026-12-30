using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Stable viewport slots for scenery. Enumerate only batches marked shown, including off-screen casters.</summary>
public sealed class SceneryBatchIndex<T> where T : class
{
    private readonly List<T?> _slots = [];
    private readonly List<ulong> _shown = [];
    private readonly Stack<int> _free = new();

    // Hidden batches still own their slots and keep the viewport subscribed.
    public bool Empty => _slots.Count == _free.Count;

    public int Add(T batch, bool shown)
    {
        // Reuse holes in the same order as the previous hash set.
        if (!_free.TryPop(out var slot))
        {
            slot = _slots.Count;
            _slots.Add(null);
            if ((slot & 63) == 0) _shown.Add(0);
        }

        _slots[slot] = batch;
        SetShown(slot, shown);
        return slot;
    }

    public void SetShown(int slot, bool shown)
    {
        var bit = 1UL << (slot & 63);
        if (shown) _shown[slot >> 6] |= bit;
        else _shown[slot >> 6] &= ~bit;
    }

    public void Remove(int slot)
    {
        SetShown(slot, false);
        _slots[slot] = null;
        _free.Push(slot);
    }

    public Enumerator GetEnumerator() => new(this);

    // Keep the per-camera walk allocation-free and independent of hide/show order.
    public struct Enumerator
    {
        private readonly SceneryBatchIndex<T> _index;
        private int _word;
        private ulong _bits;

        internal Enumerator(SceneryBatchIndex<T> index)
        {
            _index = index;
            _word = -1;
        }

        public T Current { get; private set; } = null!;

        public bool MoveNext()
        {
            while (_bits == 0)
            {
                if (++_word >= _index._shown.Count) return false;
                _bits = _index._shown[_word];
            }

            var bit = BitOperations.TrailingZeroCount(_bits);
            _bits &= _bits - 1;
            Current = _index._slots[(_word << 6) + bit]!;
            return true;
        }
    }
}
