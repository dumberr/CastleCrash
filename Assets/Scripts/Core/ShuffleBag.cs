using System.Collections.Generic;
using UnityEngine;

public class ShuffleBag<T>
{
    private readonly List<T> items = new();
    private int cursor = -1;

    public void Add(T item, int count = 1)
    {
        for (int i = 0; i < count; i++) items.Add(item);
    }

    public T Next()
    {
        if (cursor < 0) Shuffle();
        return items[cursor--];
    }

    private void Shuffle()
    {
        for (int i = items.Count - 1; i > 0; i--) // Fisher-Yates
        {
            int j = Random.Range(0, i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
        cursor = items.Count - 1;
    }
}
