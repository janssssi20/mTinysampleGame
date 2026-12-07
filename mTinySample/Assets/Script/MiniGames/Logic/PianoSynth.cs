using UnityEngine;

// Mini Games > Piano: two octaves from F (14 white keys, 10 black keys) and
// the voices, made as sound samples (no sound files needed).
public enum PianoVoice { Cat, Dog, Piano, Silly }

public static class PianoSynth
{
    public const int SampleRate = 22050;
    public const float LowestF = 174.614f;             // the F below middle C

    public static readonly string[] WhiteLetters = { "F", "G", "A", "B", "C", "D", "E", "F", "G", "A", "B", "C", "D", "E" };
    public static readonly int[] WhiteSemitones = { 0, 2, 4, 6, 7, 9, 11, 12, 14, 16, 18, 19, 21, 23 };
    // A black key sits to the right of these white keys
    public static readonly int[] BlackAfterWhite = { 0, 1, 2, 4, 5, 7, 8, 9, 11, 12 };

    public static float Frequency(int semitone)
    {
        return LowestF * Mathf.Pow(2f, semitone / 12f);
    }

    public static float Seconds(PianoVoice v)
    {
        switch (v)
        {
            case PianoVoice.Piano: return 1.1f;
            case PianoVoice.Cat: return 0.5f;
            case PianoVoice.Dog: return 0.24f;
            default: return 0.45f;
        }
    }

    // Mono samples in -1..1 (peak at most 0.9)
    public static float[] Make(PianoVoice voice, float freq)
    {
        int n = Mathf.CeilToInt(Seconds(voice) * SampleRate);
        var s = new float[n];
        var rng = new System.Random(Mathf.RoundToInt(freq * 10f));
        double phase = 0, phase2 = 0, phase3 = 0;
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            float u = (float)i / n;
            float v = 0f;
            switch (voice)
            {
                case PianoVoice.Piano:
                {
                    // Bright attack, soft decay: the note plus two overtones
                    phase += 2 * System.Math.PI * freq / SampleRate;
                    phase2 += 2 * System.Math.PI * freq * 2 / SampleRate;
                    phase3 += 2 * System.Math.PI * freq * 3 / SampleRate;
                    float env = Mathf.Min(1f, t / 0.008f) * Mathf.Exp(-t * 3.2f);
                    v = env * (0.75f * Tri(phase) + 0.2f * (float)System.Math.Sin(phase2) * Mathf.Exp(-t * 4f) +
                               0.08f * (float)System.Math.Sin(phase3) * Mathf.Exp(-t * 6f));
                    break;
                }
                case PianoVoice.Cat:
                {
                    // "Mew": slides up, then down, with a nasal tone
                    float glide = u < 0.25f ? Mathf.Lerp(0.9f, 1.25f, u / 0.25f) : Mathf.Lerp(1.25f, 0.85f, (u - 0.25f) / 0.75f);
                    phase += 2 * System.Math.PI * freq * glide / SampleRate;
                    float env = Mathf.Min(1f, t / 0.05f) * Mathf.Pow(1f - u, 1.5f);
                    float raw = (float)(0.6 * System.Math.Sin(phase) + 0.25 * System.Math.Sin(2 * phase) + 0.15 * System.Math.Sin(3 * phase));
                    v = env * raw;
                    break;
                }
                case PianoVoice.Dog:
                {
                    // "Woof": a short drop in pitch with a breathy start
                    float glide = Mathf.Lerp(0.75f, 0.55f, u);
                    phase += 2 * System.Math.PI * freq * glide / SampleRate;
                    float sq = System.Math.Sin(phase) >= 0 ? 1f : -1f;
                    lp += (sq - lp) * 0.25f;                                // soften the square
                    float noise = t < 0.06f ? ((float)rng.NextDouble() * 2f - 1f) * (1f - t / 0.06f) * 0.35f : 0f;
                    float env = Mathf.Min(1f, t / 0.012f) * Mathf.Pow(1f - u, 2f);
                    v = env * (0.7f * lp + noise);
                    break;
                }
                case PianoVoice.Silly:
                {
                    // A wobbly toy horn
                    float wobble = 1f + 0.04f * Mathf.Sin(2f * Mathf.PI * 9f * t);
                    phase += 2 * System.Math.PI * freq * wobble / SampleRate;
                    float sq = System.Math.Sin(phase) >= 0 ? 1f : -1f;
                    lp += (sq - lp) * 0.35f;
                    float env = Mathf.Min(1f, t / 0.02f) * Mathf.Pow(1f - u, 1.2f);
                    v = env * 0.55f * lp;
                    break;
                }
            }
            s[i] = v;
        }

        // Even loudness for every voice, never clipping
        float peak = 0f;
        for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(s[i]));
        if (peak > 0f)
        {
            float k = 0.9f / peak;
            for (int i = 0; i < n; i++) s[i] *= k;
        }
        // Fade the last few milliseconds to avoid a click
        int fade = Mathf.Min(n, SampleRate / 100);
        for (int i = 0; i < fade; i++) s[n - 1 - i] *= (float)i / fade;
        return s;
    }

    private static float Tri(double phase)
    {
        double x = phase / (2 * System.Math.PI);
        x -= System.Math.Floor(x);
        return (float)(x < 0.5 ? 4 * x - 1 : 3 - 4 * x);
    }
}
