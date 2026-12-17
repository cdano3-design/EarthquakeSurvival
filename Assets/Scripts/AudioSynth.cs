using UnityEngine;

/// <summary>
/// Generates all sound effects in code (no audio files needed).
/// You can later replace these with real .wav/.mp3 clips if you want.
/// </summary>
public static class AudioSynth
{
    const int SR = 22050;

    static AudioClip Make(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, SR, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static AudioClip Tone(string name, float freq, float dur, float vol)
    {
        int n = (int)(SR * dur);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            float env = Mathf.Clamp01(1f - (float)i / n);
            d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * vol;
        }
        return Make(name, d);
    }

    public static AudioClip Arpeggio(string name, float[] freqs, float noteDur, float vol)
    {
        int per = (int)(SR * noteDur);
        var d = new float[per * freqs.Length];
        for (int k = 0; k < freqs.Length; k++)
        {
            for (int i = 0; i < per; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.Clamp01(1f - (float)i / per);
                float s = Mathf.Sin(2f * Mathf.PI * freqs[k] * t) + 0.4f * Mathf.Sin(4f * Mathf.PI * freqs[k] * t);
                d[k * per + i] = s * env * vol * 0.6f;
            }
        }
        return Make(name, d);
    }

    /// <summary>Low rumbling noise for the earthquake (loopable).</summary>
    public static AudioClip Rumble(string name, float dur)
    {
        int n = (int)(SR * dur);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            float noise = Random.value * 2f - 1f;
            lp += (noise - lp) * 0.03f;
            float rumble = Mathf.Sin(2f * Mathf.PI * 40f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.35f;
            float wob = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 3f * t);
            d[i] = (lp * 6f + rumble) * wob * 0.5f;
        }
        return Make(name, d);
    }

    /// <summary>Soft wind / ambient noise (loopable).</summary>
    public static AudioClip Wind(string name, float dur)
    {
        int n = (int)(SR * dur);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            float noise = Random.value * 2f - 1f;
            lp += (noise - lp) * 0.02f;
            d[i] = lp * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 0.5f * t)) * 1.5f;
        }
        return Make(name, d);
    }

    /// <summary>Short impact / thud.</summary>
    public static AudioClip Thud(string name)
    {
        int n = (int)(SR * 0.35f);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = (float)i / n;
            float f = Mathf.Lerp(140f, 40f, k);
            phase += 2f * Mathf.PI * f / SR;
            float env = Mathf.Pow(1f - k, 2f);
            float noise = (Random.value * 2f - 1f) * Mathf.Pow(1f - k, 6f);
            d[i] = (Mathf.Sin(phase) * 0.8f + noise * 0.6f) * env;
        }
        return Make(name, d);
    }

    /// <summary>Two-tone alert used for warnings / phase changes.</summary>
    public static AudioClip Alert(string name)
    {
        float[] f = { 880f, 660f, 880f, 660f };
        return Arpeggio(name, f, 0.16f, 0.5f);
    }

    public static AudioClip Click(string name)
    {
        return Tone(name, 520f, 0.06f, 0.4f);
    }
}
