using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.SceneManagement;

[CreateAssetMenu(fileName = "Scene", menuName = "Data/Scene")]
public class DataScene : ScriptableObject
{
    public GameManager.SCENE type;

    public new string name;
    public AudioManager.SOUND soundMusic;

    private static readonly Dictionary<GameManager.SCENE, DataScene> dictType2Data;

    public static bool IsReady { get { return dictType2Data != null && dictType2Data.Count > 0; } }

    static DataScene()
    {
        dictType2Data = new();
    }

    private void OnEnable()
    {
        if (dictType2Data.TryGetValue(type, out DataScene _)) Debug.LogError($"GameManager.SCENE.{type} already exists!");
        else dictType2Data.Add(type, this);
    }

    public static IEnumerator WaitUntilReady()
    {
        if (!IsReady) yield return new WaitUntil(() => IsReady);
    }

    public static IEnumerator WaitUntilReady(Action callback)
    {
        if (!IsReady) yield return WaitUntilReady();
        callback();
    }

    public static string GetName(GameManager.SCENE scene)
    {
        return dictType2Data.TryGetValue(scene, out DataScene data) ? data.name : null;
    }

    public static GameManager.SCENE? GetSceneFromName(string name)
    {
        foreach (var pair in dictType2Data)
            if (pair.Value.name == name) return pair.Key;

        return null;
    }

    public static AudioManager.SOUND? GetSoundMusic(GameManager.SCENE scene)
    {
        return dictType2Data.TryGetValue(scene, out DataScene data) ? data.soundMusic : null;
    }
}
