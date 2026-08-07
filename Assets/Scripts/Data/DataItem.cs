using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;

[CreateAssetMenu(fileName = "Item", menuName = "Data/Item")]
public class DataItem : ScriptableObject
{
    public Item.TYPE type;

    public Sprite sprite;

    public AudioManager.SOUND soundCollect;
    public AudioManager.SOUND soundUse;

    private static readonly Dictionary<Item.TYPE, DataItem> dictType2Data;

    public static bool IsReady { get { return dictType2Data != null && dictType2Data.Count > 0; } }

    static DataItem()
    {
        dictType2Data = new();
    }

    //private void OnEnable()
    //{
    //    if (dictType2Data.TryGetValue(type, out DataItem _))
    //    {
    //        Debug.LogWarning($"Item.TYPE.{type} already exists!");
    //        dictType2Data[type] = this;
    //    }
    //    else dictType2Data.Add(type, this);
    //}

    public static IEnumerator WaitUntilReady()
    {
        if (!IsReady) yield return new WaitUntil(() => IsReady);
    }

    public static IEnumerator WaitUntilReady(Action callback)
    {
        if (!IsReady) yield return WaitUntilReady();
        callback();
    }

    public static void AddEntry(Item.TYPE item, DataItem data)
    {
        if (dictType2Data.TryGetValue(item, out DataItem _))
        {
            Debug.LogWarning($"Item.TYPE.{item} already exists!");
            dictType2Data[item] = data;
        }
        else dictType2Data.Add(item, data);
    }

    public static Sprite GetSprite(Item.TYPE item)
    {
        return dictType2Data.TryGetValue(item, out DataItem data) ? data.sprite : null;
    }

    public static AudioManager.SOUND? GetSoundCollect(Item.TYPE item)
    {
        return dictType2Data.TryGetValue(item, out DataItem data) ? data.soundCollect : null;
    }

    public static AudioManager.SOUND? GetSoundUse(Item.TYPE item)
    {
        return dictType2Data.TryGetValue(item, out DataItem data) ? data.soundUse : null;
    }

    public static DataItem GetDataItem(Item.TYPE item)
    {
        return dictType2Data.TryGetValue(item, out DataItem data) ? data : null;
    }
}
