using System;
using System.Collections;

using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public enum SOUND
    {
        PLAYER_RUN,
        PLAYER_JUMP,

        PLAYER_ATTACK,
        PLAYER_ROLL,

        PLAYER_GET_HIT,
        PLAYER_DIE,

        MUSIC_MAIN,
        MUSIC_BOSS,

        ITEM_KEY_COLLECT,
        ITEM_KEY_UNLOCK,

        ITEM_GEM_COLLECT,

        ITEM_POTION_COLLECT,
        ITEM_POTION_HEAL_USE,
        ITEM_POTION_LEAP_USE,
        ITEM_POTION_RUSH_USE,

        ENEMY_HIT_SMALL,
        ENEMY_HIT_BIG,
        ENEMY_FINAL_BLOW_SMALL,
        ENEMY_FINAL_BLOW_BIG,

        PROJECTILE_PREPARE,
        PROJECTILE_EXPLODE,

        GROUND_POP_OUT,
        DIVE_DOWN_SWOSH,

        FINISH_GAME,

        BOSS_HEAL
    }

    public static AudioManager Instance { get; private set; }

    public static bool IsReady { get { return Instance != null; } }

    [SerializeField] private float distRolloffMin = 2.4f;
    [SerializeField] private float distRolloffMax = 14.4f;

    private bool allowPlaying;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(this.gameObject);

            return;
        }

        if (Instance != this) Destroy(this.gameObject);
    }

    private void Start()
    {
        allowPlaying = false;
        StartCoroutine(DataSound.WaitUntilReady(() => allowPlaying = true));
    }

    public static IEnumerator WaitUntilReady()
    {
        yield return new WaitUntil(() => IsReady);
    }

    public static IEnumerator WaitUntilReady(Action callback)
    {
        yield return WaitUntilReady();
        callback();
    }

    public AudioSource PlayLocal(SOUND sound, Vector2 position, float delaySecs = 0.0f, bool doLoop = false)
    {
        if (!allowPlaying) return null;

        GameObject container = new($"Sound {sound}");
        container.transform.position = position;

        AudioSource source = container.AddComponent<AudioSource>();

        AudioClip clip = DataSound.GetRandomClip(sound);
        source.clip = clip;

        float volume = DataSound.GetRandomVolume(sound);
        source.volume = volume;

        float pitch = DataSound.GetRandomPitch(sound);
        source.pitch = pitch;

        source.loop = doLoop;
        if (!doLoop) Destroy(container, clip.length / pitch);

        source.spatialBlend = 1.0f;

        source.minDistance = distRolloffMin;
        source.maxDistance = distRolloffMax;

        if (delaySecs == 0.0f) source.Play();
        else source.PlayDelayed(delaySecs);

        AudioAmplifier amplifier = container.AddComponent<AudioAmplifier>();
        amplifier.volume = volume;

        container.SetActive(true);

        return source;
    }

    public AudioSource PlayGlobal(SOUND sound, float delaySecs = 0.0f, bool doLoop = false)
    {
        if (!allowPlaying) return null;

        GameObject container = new($"Sound {sound}");

        AudioSource source = container.AddComponent<AudioSource>();

        AudioClip clip = DataSound.GetRandomClip(sound);
        source.clip = clip;

        float volume = DataSound.GetRandomVolume(sound);
        source.volume = volume;

        float pitch = DataSound.GetRandomPitch(sound);
        source.pitch = pitch;

        source.loop = doLoop;
        if (!doLoop) Destroy(container, clip.length / pitch);

        if (delaySecs == 0.0f) source.Play();
        else source.PlayDelayed(delaySecs);

        AudioAmplifier amplifier = container.AddComponent<AudioAmplifier>();
        amplifier.volume = volume;

        container.SetActive(true);

        return source;
    }

    public void Stop(AudioSource source)
    {
        Destroy(source.gameObject);
    }
}
