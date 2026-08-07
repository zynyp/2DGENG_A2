using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;

[CreateAssetMenu(fileName = "DataKingBossAnim", menuName = "Data/KingBossAnim")]
public class DataKingBossAnim : ScriptableObject
{
    public List<AnimationClip> clips;
    public Vector2 posOffset;

    private static readonly Dictionary<string, Vector2> mapClip2PosOffset;

    public static bool IsReady { get { return mapClip2PosOffset != null && mapClip2PosOffset.Count > 0; } }

    static DataKingBossAnim()
    {
        mapClip2PosOffset = new();
    }

    //private void OnEnable()
    //{
    //    foreach (AnimationClip clip in clips)
    //    {
    //        string name = clip.name;

    //        if (mapClip2PosOffset.TryGetValue(name, out Vector2 _))
    //        {
    //            Debug.LogWarning($"Animation Clip '{name}' already exists!");
    //            mapClip2PosOffset[name] = posOffset;
    //        }
    //        else mapClip2PosOffset.Add(name, posOffset);
    //    }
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

    public static void AddEntry(AnimationClip clip, Vector2 posOffset)
    {
        string name = clip.name;

        if (mapClip2PosOffset.TryGetValue(name, out Vector2 _))
        {
            Debug.LogWarning($"Animation Clip '{name}' already exists!");
            mapClip2PosOffset[name] = posOffset;
        }
        else mapClip2PosOffset.Add(name, posOffset);
    }

    public static Vector2? GetPosOffset(string name)
    {
        return mapClip2PosOffset.TryGetValue(name, out Vector2 posOffset) ? posOffset : null;
    }

    public static Vector2? GetPosOffset(AnimationClip clip)
    {
        return GetPosOffset(clip.name);
    }
}
