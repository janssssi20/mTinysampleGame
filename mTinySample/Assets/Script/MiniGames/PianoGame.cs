using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Mini Games > Piano: mTiny stands beside the keyboard and bounces with
// each note. 14 white keys (F to E, two octaves) and 10 black keys; five
// voices: Cat, Dog, Piano, Silly and ? (a surprise voice on every key).
// Sounds are made when the screen opens (no sound files) and follow the
// Sounds switch in Settings.
public class PianoGame : MonoBehaviour
{
    public PianoKey[] keys;
    public Button[] voiceButtons;            // Cat, Dog, Piano, Silly, Surprise
    public GameObject[] voiceRings;
    public RectTransform mtiny;
    public TMP_Text bubbleText;
    public RectTransform noteRoot;
    public Sprite noteSprite;
    public Color[] letterColors;             // F G A B C D E
    public float volume = 0.8f;

    private const int Surprise = 4;
    private int voice = (int)PianoVoice.Piano;
    private readonly Dictionary<int, AudioClip> clips = new Dictionary<int, AudioClip>();
    private readonly List<AudioSource> sources = new List<AudioSource>();
    private int nextSource;
    private Vector2 mtinyRest;
    private float bobT = 1f;
    private bool wired;
    private SoundSettings sound;

    private void OnEnable()
    {
        if (!wired)
        {
            wired = true;
            for (int i = 0; i < 6; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                sources.Add(s);
            }
            foreach (PianoKey k in keys) k.game = this;
            for (int i = 0; i < voiceButtons.Length; i++)
            {
                int v = i;
                voiceButtons[i].onClick.AddListener(() => PickVoice(v));
            }
            mtinyRest = mtiny.anchoredPosition;
        }
        sound = new SoundSettings(new PlayerPrefsProgressStore());   // picks up a change made in Settings
        PickVoice(voice, silent: true);
    }

    private void PickVoice(int v, bool silent = false)
    {
        voice = v;
        for (int i = 0; i < voiceRings.Length; i++) voiceRings[i].SetActive(i == v);
        StopAllCoroutines();
        StartCoroutine(Prepare(v));
        if (!silent) Play(v == Surprise ? PianoVoice.Cat : (PianoVoice)v, 12);
    }

    // Make the voice's sounds a few per frame, so the first taps don't stutter
    private IEnumerator Prepare(int v)
    {
        int made = 0;
        for (int voiceIndex = 0; voiceIndex < 4; voiceIndex++)
        {
            if (v != Surprise && voiceIndex != v) continue;
            for (int semitone = 0; semitone < 24; semitone++)
            {
                if (Clip((PianoVoice)voiceIndex, semitone, makeIfMissing: false) != null) continue;
                Clip((PianoVoice)voiceIndex, semitone, makeIfMissing: true);
                if (++made % 4 == 0) yield return null;
            }
        }
    }

    private AudioClip Clip(PianoVoice v, int semitone, bool makeIfMissing = true)
    {
        int key = (int)v * 100 + semitone;
        if (clips.TryGetValue(key, out AudioClip c) || !makeIfMissing) return c;
        float[] data = PianoSynth.Make(v, PianoSynth.Frequency(semitone));
        c = AudioClip.Create("piano_" + v + "_" + semitone, data.Length, 1, PianoSynth.SampleRate, false);
        c.SetData(data, 0);
        clips[key] = c;
        return c;
    }

    public void Press(PianoKey key)
    {
        PianoVoice v = voice == Surprise ? (PianoVoice)Random.Range(0, 4) : (PianoVoice)voice;
        Play(v, key.semitone);
        bobT = 0f;
        string word = v == PianoVoice.Cat ? "Meow " : v == PianoVoice.Dog ? "Woof " : v == PianoVoice.Silly ? "Honk " : "";
        if (bubbleText != null) bubbleText.text = word + key.label;
        FlyNote(key.colorIndex);
    }

    private void Play(PianoVoice v, int semitone)
    {
        if (sound != null && !sound.IsOn(SoundChannel.Effects)) return;
        AudioSource s = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Count;
        s.PlayOneShot(Clip(v, semitone), volume);
    }

    private void Update()
    {
        // A happy little bounce for each note
        if (bobT < 1f)
        {
            bobT = Mathf.Min(1f, bobT + Time.deltaTime / 0.35f);
            float h = Mathf.Sin(bobT * Mathf.PI);
            mtiny.anchoredPosition = mtinyRest + new Vector2(0f, h * 22f);
            float s = 1f + h * 0.04f;
            mtiny.localScale = new Vector3(s, s, 1f);
        }
    }

    private void FlyNote(int colorIndex)
    {
        if (noteRoot == null || noteSprite == null) return;
        var go = new GameObject("note", typeof(RectTransform));
        go.transform.SetParent(noteRoot, false);
        var img = go.AddComponent<Image>();
        img.sprite = noteSprite;
        img.raycastTarget = false;
        img.color = letterColors != null && colorIndex < letterColors.Length ? letterColors[colorIndex] : Color.white;
        var rt = img.rectTransform;
        rt.sizeDelta = new Vector2(70f, 70f);
        rt.anchoredPosition = new Vector2(Random.Range(-60f, 60f), 0f);
        StartCoroutine(Fly(rt, img));
    }

    private IEnumerator Fly(RectTransform rt, Image img)
    {
        Vector2 from = rt.anchoredPosition;
        Color c = img.color;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime;
            rt.anchoredPosition = from + new Vector2(40f * t, 160f * t);
            rt.localRotation = Quaternion.Euler(0f, 0f, -20f * t);
            img.color = new Color(c.r, c.g, c.b, 1f - t);
            yield return null;
        }
        Destroy(rt.gameObject);
    }

    private void OnDestroy()
    {
        foreach (AudioClip c in clips.Values) if (c != null) Destroy(c);
    }
}
