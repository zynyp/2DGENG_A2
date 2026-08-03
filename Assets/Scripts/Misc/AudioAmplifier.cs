using UnityEngine;

public class AudioAmplifier : MonoBehaviour
{
    [HideInInspector] public float volume = 1.0f;

    private void OnAudioFilterRead(float[] data, int channels)
    {
        if (volume <= 1.0f) return; // skip since native audio source will handle it.
        for (int i = 0; i < data.Length; i++) data[i] *= volume;
    }
}
