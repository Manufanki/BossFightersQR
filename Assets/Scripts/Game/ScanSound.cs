using UnityEngine;

// The short tone after a QR code was recognized. It is computed, so it needs no audio file.
public static class ScanSound
{
    private const int SampleRate = 44100;
    private const float Volume = 0.6f;

    // Two rising notes: pitch in hertz and length in seconds.
    private static readonly (float Pitch, float Length)[] Notes = { (988f, 0.07f), (1319f, 0.16f) };

    private static AudioSource _source;

    public static void Play()
    {
        // Lives on in the next scene, so that a scan is never cut off.
        if (_source == null)
        {
            var owner = new GameObject("ScanSound");
            Object.DontDestroyOnLoad(owner);
            _source = owner.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.volume = Volume;
            _source.clip = CreateClip();
        }
        _source.Play();
    }

    private static AudioClip CreateClip()
    {
        int total = 0;
        foreach ((float _, float length) in Notes)
            total += Mathf.RoundToInt(length * SampleRate);

        var samples = new float[total];
        int start = 0;
        foreach ((float pitch, float length) in Notes)
        {
            int count = Mathf.RoundToInt(length * SampleRate);
            for (int i = 0; i < count; i++)
            {
                float phase = 2 * Mathf.PI * pitch * i / SampleRate;
                // Fades in and out, otherwise it clicks.
                float envelope = Mathf.Min(1, i / 200f) * Mathf.Pow(1 - (float)i / count, 1.5f);
                samples[start + i] = envelope * (0.8f * Mathf.Sin(phase) + 0.2f * Mathf.Sin(2 * phase));
            }
            start += count;
        }

        AudioClip clip = AudioClip.Create("ScanSound", total, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
