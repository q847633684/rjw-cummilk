using System;
using System.Collections.Generic;

namespace ACI.Core.Utilities;

public static class ObjectPoolUtility
{
	[ThreadStatic]
	private static Dictionary<Type, Stack<object>>? _threadLocalPools;

	private const int MaxListCapacityToPool = 1024;

	private const int MaxPoolStackSize = 16;

	private static Dictionary<Type, Stack<object>> ThreadLocalPools => _threadLocalPools ?? (_threadLocalPools = new Dictionary<Type, Stack<object>>());

	public static List<T> RentList<T>()
	{
		Type typeFromHandle = typeof(List<T>);
		if (ThreadLocalPools.TryGetValue(typeFromHandle, out Stack<object> value) && value.Count > 0)
		{
			return (List<T>)value.Pop();
		}
		return new List<T>(32);
	}

	public static void ReturnList<T>(List<T> list)
	{
		if (list != null && list.Capacity <= 1024)
		{
			list.Clear();
			Type typeFromHandle = typeof(List<T>);
			if (!ThreadLocalPools.TryGetValue(typeFromHandle, out Stack<object> value))
			{
				value = new Stack<object>();
				ThreadLocalPools[typeFromHandle] = value;
			}
			if (value.Count < 16)
			{
				value.Push(list);
			}
		}
	}
}
