using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Mini Games > Draw: tap drawing blocks to fill the bar, press Play, and
// mTiny drives each block on the white paper, drawing while the pen is down.
public class DrawGame : MonoBehaviour
{
    [Header("Paper")]
    public RectTransform paper;            // bottom-left anchored children use paper units
    public RectTransform inkRoot;
    public RawImage paperDots;             // the dot pattern, repeated
    public RectTransform mtiny;
    public RectTransform mtinyPicture;     // turns with mTiny's heading
    public RectTransform pen;              // stays upright, rides on mTiny
    public MiniBubble bubble;

    [Header("Blocks")]
    public Button[] paletteButtons;
    public DrawBlock[] paletteBlocks;
    public Sprite[] blockSprites;          // index = (int)DrawBlock
    public SequenceUIManager sequence;     // the Mission's sequence bar
    public Image[] barBlocks;              // (only if there is no sequence bar)
    public Button playButton, undoButton, clearButton;
    public Button[] colorButtons;
    public Color[] colors;
    public GameObject[] colorRings;

    [Header("Feel")]
    public float stepsPerSecond = 60f;
    public float inkWidth = 12f;

    public const int MaxBlocks = 20;       // the bar scrolls, as in Missions
    private const int MaxInkPieces = 20;     // 20 x 400 segments

    private readonly List<DrawBlock> program = new List<DrawBlock>();
    private readonly List<InkStrokes> ink = new List<InkStrokes>();
    private DrawState state;
    private Color color;
    private bool running, penMounted, wired;

    private void OnEnable()
    {
        Wire();
        if (paperDots != null) paperDots.uvRect = new Rect(0f, 0f, paper.rect.width / 40f, paper.rect.height / 40f);
        if (!penMounted) StartCoroutine(MountPen());
        Place();
        RefreshBar(-1);
    }

    private void Wire()
    {
        if (wired) return;
        wired = true;
        color = colors != null && colors.Length > 0 ? colors[0] : Color.blue;
        state = new DrawState(Centre(), 90f, false);
        for (int i = 0; i < paletteButtons.Length; i++)
        {
            DrawBlock b = paletteBlocks[i];
            paletteButtons[i].onClick.AddListener(() => AddBlock(b));
        }
        for (int i = 0; i < colorButtons.Length; i++)
        {
            int k = i;
            colorButtons[i].onClick.AddListener(() => PickColor(k));
        }
        playButton.onClick.AddListener(() => { if (!running) StartCoroutine(Run()); });
        RefreshPalette();
        undoButton.onClick.AddListener(Undo);
        clearButton.onClick.AddListener(ClearPaper);
        PickColor(0, silent: true);
    }

    private Vector2 Centre() => paper.rect.size * 0.5f;

    // ---------- the bar ----------

    private void AddBlock(DrawBlock b)
    {
        if (running) return;
        if (!DrawPath.CanAdd(program, b))
        {
            AudioManager.Play(Sfx.Oops);
            Say(b == DrawBlock.Start ? "Already started!" : "Press the start flag first!");
            return;
        }
        if (program.Count >= MaxBlocks) { AudioManager.Play(Sfx.Oops); Say("The bar is full!"); return; }
        program.Add(b);
        AudioManager.Play(b == DrawBlock.Start ? Sfx.Start : Sfx.Tap);
        RefreshBar(-1);
        RefreshPalette();
    }

    private void Undo()
    {
        if (running || program.Count == 0) return;
        program.RemoveAt(program.Count - 1);
        AudioManager.Play(Sfx.Tap);
        RefreshBar(-1);
        RefreshPalette();
    }

    // As in Missions: before the start flag only the flag can be pressed (it
    // pulses); after it the flag greys out and the other blocks wake up
    private void RefreshPalette()
    {
        bool started = DrawPath.HasStarted(program);
        for (int i = 0; i < paletteButtons.Length; i++)
        {
            bool isStart = paletteBlocks[i] == DrawBlock.Start;
            paletteButtons[i].interactable = isStart ? !started : started;
            var pulse = paletteButtons[i].GetComponent<PulseScale>();
            if (pulse != null)
            {
                pulse.enabled = isStart && !started;
                if (!pulse.enabled) paletteButtons[i].transform.localScale = Vector3.one;
            }
        }
    }

    // The bar is the Mission's own sequence bar (SequenceUIManager): blocks
    // line up with a dashed slot for the next one, it scrolls when long, and
    // while mTiny runs the current block grows with a green ring
    private void RefreshBar(int active)
    {
        if (sequence != null)
        {
            while (sequence.IconCount > program.Count) sequence.RemoveLastBlock();
            while (sequence.IconCount < program.Count) sequence.AddVisualBlock(blockSprites[(int)program[sequence.IconCount]]);
            if (active >= 0) sequence.Highlight(active, 1);
            else sequence.ClearHighlight();
            return;
        }
        for (int i = 0; i < barBlocks.Length; i++)
        {
            Image img = barBlocks[i];
            bool used = i < program.Count;
            img.gameObject.SetActive(used);
            if (!used) continue;
            img.sprite = blockSprites[(int)program[i]];
            img.rectTransform.anchoredPosition = new Vector2(img.rectTransform.anchoredPosition.x, i == active ? 10f : 0f);
            img.color = i == active || active < 0 ? Color.white : new Color(1f, 1f, 1f, 0.75f);
        }
    }

    private void PickColor(int k, bool silent = false)
    {
        color = colors[k];
        for (int i = 0; i < colorRings.Length; i++) colorRings[i].SetActive(i == k);
        if (!silent) AudioManager.Play(Sfx.Tap);
    }

    // Reset, as in Missions: the paper, mTiny and the sequence start over
    // (the start flag is needed again)
    private void ClearPaper()
    {
        if (running) return;
        foreach (InkStrokes s in ink) if (s != null) Destroy(s.gameObject);
        ink.Clear();
        program.Clear();
        state = new DrawState(Centre(), 90f, false);
        Place();
        RefreshBar(-1);
        RefreshPalette();
        AudioManager.Play(Sfx.Tap);
    }

    // ---------- driving ----------

    private IEnumerator Run()
    {
        if (!DrawPath.HasStarted(program)) { AudioManager.Play(Sfx.Oops); Say("Press the start flag first!"); yield break; }
        if (program.Count < 2) { AudioManager.Play(Sfx.Oops); Say("Add some blocks after the flag!"); yield break; }
        running = true;
        bool tried = false, drew = false;
        float budget = 0f;
        Rect area = paper.rect;

        for (int i = 0; i < program.Count; i++)
        {
            DrawBlock b = program[i];
            RefreshBar(i);
            if (b == DrawBlock.Start) { yield return new WaitForSeconds(0.3f); continue; }
            if (b == DrawBlock.PenDown || b == DrawBlock.PenUp)
            {
                DrawPath.Steps(b, state, out state);
                Place();
                AudioManager.Play(Sfx.Tap);
                Say(b == DrawBlock.PenDown ? "Pen down" : "Pen up", 0.9f);
                yield return new WaitForSeconds(0.5f);
                continue;
            }
            if (DrawPath.Moves(b)) tried = true;

            List<DrawStep> steps = DrawPath.Steps(b, state, out DrawState end);
            int s = 0;
            while (s < steps.Count)
            {
                budget += Time.deltaTime * stepsPerSecond;
                while (budget >= 1f && s < steps.Count)
                {
                    budget -= 1f;
                    DrawStep step = steps[s++];
                    Vector2 to = Clamp(step.position, area);
                    if (step.draws && (to - state.position).sqrMagnitude > 0.01f)
                    {
                        Ink(state.position, to);
                        drew = true;
                    }
                    state = new DrawState(to, step.heading, state.penDown);
                }
                Place();
                yield return null;
            }
            state = new DrawState(state.position, end.heading, end.penDown);
            Place();
            yield return new WaitForSeconds(0.15f);
        }

        RefreshBar(-1);
        running = false;
        if (tried && !drew) { AudioManager.Play(Sfx.Oops); Say("Oops! Put the pen down first", 2.6f); }
        else if (drew) { AudioManager.Play(Sfx.Cheer); Say("Ta-da!", 1.6f); }
    }

    private static Vector2 Clamp(Vector2 p, Rect area)
    {
        const float m = 60f;
        return new Vector2(Mathf.Clamp(p.x, m, area.width - m), Mathf.Clamp(p.y, m, area.height - m));
    }

    private void Ink(Vector2 from, Vector2 to)
    {
        InkStrokes piece = ink.Count > 0 ? ink[ink.Count - 1] : null;
        if (piece == null || piece.IsFull)
        {
            if (ink.Count >= MaxInkPieces) return;      // the paper is full; Clear starts again
            var go = new GameObject("ink", typeof(RectTransform));
            go.transform.SetParent(inkRoot, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = paper.rect.size;
            piece = go.AddComponent<InkStrokes>();
            piece.raycastTarget = false;
            piece.width = inkWidth;
            ink.Add(piece);
        }
        piece.Add(from, to, color);
    }

    private void Place()
    {
        mtiny.anchoredPosition = state.position;
        // the picture faces up when heading is 90
        mtinyPicture.localRotation = Quaternion.Euler(0f, 0f, state.heading - 90f);
        if (pen != null) pen.anchoredPosition = new Vector2(0f, penMounted ? (state.penDown ? 30f : 60f) : 600f);
    }

    private IEnumerator MountPen()
    {
        // The pen drops onto mTiny and clicks into place
        pen.anchoredPosition = new Vector2(0f, 600f);
        yield return new WaitForSeconds(0.3f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.6f;
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
            float bounce = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.15f;
            pen.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(600f, 60f, e + bounce * (1f - e)));
            yield return null;
        }
        penMounted = true;
        Place();
        AudioManager.Play(Sfx.Tap);
        Say("Pen ready!");
    }

    private void Say(string message, float seconds = 1.8f)
    {
        if (bubble == null) return;
        Vector2 p = state.position + new Vector2(0f, 120f);
        Rect r = paper.rect;
        p.x = Mathf.Clamp(p.x, 180f, r.width - 180f);
        p.y = Mathf.Min(p.y, r.height - 50f);
        bubble.Say(message, p, seconds);
    }
}
