using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;

using Random = UnityEngine.Random;

[CreateAssetMenu(fileName = "Sound", menuName = "Data/Sound")]
public class DataSound : ScriptableObject
{
    public AudioManager.SOUND type;

    public List<AudioClip> clips;

    public float volMin = 1.0f;
    public float volMax = 1.0f;

    public float pitchMin = 1.0f;
    public float pitchMax = 1.0f;

    private static readonly Dictionary<AudioManager.SOUND, DataSound> dictType2Data;

    public static bool IsReady { get { return dictType2Data != null && dictType2Data.Count > 0; } }

    static DataSound()
    {
        dictType2Data = new();
    }

    //private void OnEnable()
    //{
    //    if (dictType2Data.TryGetValue(type, out DataSound _))
    //    {
    //        Debug.LogWarning($"AudioManager.SOUND.{type} already exists!");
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

    public static void AddEntry(AudioManager.SOUND sound, DataSound data)
    {
        if (dictType2Data.TryGetValue(sound, out DataSound _))
        {
            Debug.LogWarning($"AudioManager.SOUND.{sound} already exists!");
            dictType2Data[sound] = data;
        }
        else dictType2Data.Add(sound, data);
    }

    public static AudioClip GetRandomClip(AudioManager.SOUND sound)
    {
        return dictType2Data.TryGetValue(sound, out DataSound data) ? data.clips[Mathf.FloorToInt(Random.Range(0, data.clips.Count))] : null;
    }

    public static float GetRandomVolume(AudioManager.SOUND sound)
    {
        return dictType2Data.TryGetValue(sound, out DataSound data) ? Random.Range(data.volMin, data.volMax) : 1.0f;
    }

    public static float GetRandomPitch(AudioManager.SOUND sound)
    {
        return dictType2Data.TryGetValue(sound, out DataSound data) ? Random.Range(data.pitchMin, data.pitchMax) : 1.0f;
    }
}
