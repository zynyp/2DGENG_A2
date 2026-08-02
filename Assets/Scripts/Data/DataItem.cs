using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Item", menuName = "Data/Item")]
public class DataItem : ScriptableObject
{
    public Item.TYPE type;
    public Sprite sprite;

    private static readonly Dictionary<Item.TYPE, DataItem> dictType2Data;

    private void Awake()
    {
        dictType2Data.Add(type, this);
    }

    static DataItem()
    {
        dictType2Data = new();
    }

    public static Sprite GetSprite(Item.TYPE item)
    {
        return dictType2Data.TryGetValue(item, out DataItem data) ? data.sprite : null;
    }
}
