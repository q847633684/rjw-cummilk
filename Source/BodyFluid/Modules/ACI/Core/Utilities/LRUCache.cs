using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace BodyFluid.ACI.Core.Utilities;

public class LRUCache<TKey, TValue> where TKey : notnull where TValue : notnull
{
    private readonly Dictionary<TKey, LinkedListNode<(TKey key, TValue value)>> _dictionary;

    private readonly LinkedList<(TKey key, TValue value)> _linkedList;

    private readonly int _maxSize;

    private readonly Action<TKey, TValue>? _onEvict;

    public IEnumerable<TKey> Keys => _dictionary.Keys;

    public int Count => _dictionary.Count;

    public int Capacity => _maxSize;

    public bool IsFull => Count >= _maxSize;

    public LRUCache(int maxSize, Action<TKey, TValue>? onEvict = null)
    {
        LogUtility.ValidateRange(maxSize, 1, 10000, "maxSize");
        _maxSize = maxSize;
        _onEvict = onEvict;
        _dictionary = new Dictionary<TKey, LinkedListNode<(TKey, TValue)>>(maxSize);
        _linkedList = new LinkedList<(TKey, TValue)>();
    }

    public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        if (_dictionary.TryGetValue(key, out LinkedListNode<(TKey, TValue)> value2))
        {
            _linkedList.Remove(value2);
            _linkedList.AddFirst(value2);
            value = value2.Value.Item2;
            return true;
        }
        value = default(TValue);
        return false;
    }

    public void Set(TKey key, TValue value)
    {
        if (_dictionary.TryGetValue(key, out LinkedListNode<(TKey, TValue)> value2))
        {
            value2.Value = (key, value);
            _linkedList.Remove(value2);
            _linkedList.AddFirst(value2);
            return;
        }
        if (_dictionary.Count >= _maxSize)
        {
            LinkedListNode<(TKey, TValue)> last = _linkedList.Last;
            _onEvict?.Invoke(last.Value.Item1, last.Value.Item2);
            _linkedList.RemoveLast();
            _dictionary.Remove(last.Value.Item1);
        }
        LinkedListNode<(TKey, TValue)> value3 = _linkedList.AddFirst((key, value));
        _dictionary[key] = value3;
    }

    public void Clear()
    {
        _dictionary.Clear();
        _linkedList.Clear();
    }

    public bool Remove(TKey key)
    {
        if (_dictionary.TryGetValue(key, out LinkedListNode<(TKey, TValue)> value))
        {
            _linkedList.Remove(value);
            _dictionary.Remove(key);
            return true;
        }
        return false;
    }
}
