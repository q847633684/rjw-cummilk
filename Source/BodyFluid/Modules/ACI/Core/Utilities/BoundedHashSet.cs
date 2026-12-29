using System.Collections.Generic;

namespace BodyFluid.ACI.Core.Utilities;

public class BoundedHashSet<T> where T : notnull
{
    private readonly HashSet<T> _hashSet;

    private readonly Queue<T> _insertionOrder;

    private readonly int _maxSize;

    public int Count => _hashSet.Count;

    public int Capacity => _maxSize;

    public BoundedHashSet(int maxSize)
    {
        LogUtility.ValidateRange(maxSize, 1, 10000, "maxSize");
        _maxSize = maxSize;
        _hashSet = new HashSet<T>(maxSize);
        _insertionOrder = new Queue<T>(maxSize);
    }

    public bool Add(T item)
    {
        if (_hashSet.Contains(item))
        {
            return false;
        }
        if (_hashSet.Count >= _maxSize)
        {
            T item2 = _insertionOrder.Dequeue();
            _hashSet.Remove(item2);
        }
        _hashSet.Add(item);
        _insertionOrder.Enqueue(item);
        return true;
    }

    public bool Contains(T item)
    {
        return _hashSet.Contains(item);
    }

    public void Clear()
    {
        _hashSet.Clear();
        _insertionOrder.Clear();
    }
}
