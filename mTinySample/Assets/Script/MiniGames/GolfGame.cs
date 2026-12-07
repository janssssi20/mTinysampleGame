using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Mini Games > Golf: no ball, mTiny is the ball. It spins on the START card;
// tap Aim! to stop it facing the flag. The timing bar then sweeps between 0
// and 3 seconds: tap Go! and mTiny drives straight at normal speed for that
// long. Stop on the FINISH card to win; a miss spins again where it stopped.
public class GolfGame : MonoBehaviour
{
    [Header("Field (children use field units, bottom-left = 0,0)")]
    public RectTransform field;
    public RectTransform startCard, finishCard;
    public RectTransform mtiny, mtinyPicture;
    public RectTransform aimLine, aimHead;
    public RectTransform trailRoot;
    public Sprite trailDot;
    public MiniBubble bubble;

    [Header("Timing bar")]
    public Image barFill;
    public RectTransform barZone, barMarker;
    public TMP_Text secondsText;
    public CanvasGroup barGroup;

    [Header("Buttons and score")]
    public Button actionButton;
    public TMP_Text actionLabel;
    public Image actionFace;
    public Button newHoleButton;
    public TMP_Text triesText;
    public GameObject celebration;
    public TMP_Text celebrationTitle, celebrationLine;

    public float spinDegreesPerSecond = 110f;
    public float barSweepPerSecond = 0.55f;

    private enum Phase { Spin, Timing, Drive, Done }
    private Phase phase;
    private float heading, bar, barDir = 1f;
    private int tries;
    private Vector2 pos, start, finish;
    private readonly System.Random rng = new System.Random();
    private readonly List<Image> dots = new List<Image>();
    private bool wired;

    private static readonly Color Go = new Color32(0x3D, 0xBE, 0x6B, 255), Orange = new Color32(0xFF, 0x8A, 0x5B, 255);
    private static readonly Color Blue = new Color32(0x4A, 0x9D, 0xFF, 255), Grey = new Color32(0x9C, 0x97, 0xB5, 255);

    private Rect Area => field.rect;

    private void OnEnable()
    {
        if (!wired)
        {
            wired = true;
            actionButton.onClick.AddListener(Act);
            newHoleButton.onClick.AddListener(() => { NewHole(true); AudioManager.Play(Sfx.Tap); });
        }
        NewHole(true);
    }

    private void NewHole(bool moveFlag)
    {
        StopAllCoroutines();
        Rect a = Area;
        start = new Vector2(a.width * 0.17f, a.height * 0.5f);
        startCard.anchoredPosition = start;
        if (moveFlag)
        {
            finish = GolfRules.RandomFinish(rng, start, new Rect(0f, 0f, a.width, a.height));
            finishCard.anchoredPosition = finish;
        }
        pos = start;
        tries = 0;
        bar = 0f;
        ClearTrail();
        if (celebration != null) celebration.SetActive(false);
        SetPhase(Phase.Spin);
        Draw();
    }

    private void Act()
    {
        switch (phase)
        {
            case Phase.Spin:
                bar = 0f; barDir = 1f;
                ClearTrail();
                SetPhase(Phase.Timing);
                AudioManager.Play(Sfx.Tap);
                break;
            case Phase.Timing:
                StartCoroutine(Drive(bar * GolfRules.MaxSeconds));
                break;
            case Phase.Done:
                NewHole(true);
                AudioManager.Play(Sfx.Tap);
                break;
        }
    }

    private void SetPhase(Phase p)
    {
        phase = p;
        switch (p)
        {
            case Phase.Spin: actionLabel.text = "Aim!"; actionFace.color = Go; break;
            case Phase.Timing: actionLabel.text = "Go!"; actionFace.color = Orange; break;
            case Phase.Done: actionLabel.text = "Play again"; actionFace.color = Blue; break;
            default: actionLabel.text = "..."; actionFace.color = Grey; break;
        }
        actionButton.interactable = p != Phase.Drive;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (phase == Phase.Spin) heading = DrawPath.Normalize(heading + spinDegreesPerSecond * dt);
        if (phase == Phase.Timing)
        {
            bar += barDir * barSweepPerSecond * dt;
            if (bar > 1f) { bar = 1f; barDir = -1f; }
            if (bar < 0f) { bar = 0f; barDir = 1f; }
        }
        Draw();
    }

    private IEnumerator Drive(float seconds)
    {
        SetPhase(Phase.Drive);
        tries++;
        AudioManager.Play(Sfx.Start);
        Vector2 from = pos;
        Rect a = Area;
        const float margin = 90f;
        bool edge = false;
        float t = 0f, nextDot = 0f;
        while (t < seconds && !edge)
        {
            t = Mathf.Min(seconds, t + Time.deltaTime);
            Vector2 p = GolfRules.EndPoint(from, heading, t);
            Vector2 c = new Vector2(Mathf.Clamp(p.x, margin, a.width - margin), Mathf.Clamp(p.y, margin, a.height - margin));
            if (c != p) edge = true;
            pos = c;
            bar = Mathf.Max(0f, (seconds - t) / GolfRules.MaxSeconds);
            if (Vector2.Distance(from, pos) >= nextDot) { AddDot(pos); nextDot += 34f; }
            yield return null;
        }
        bar = 0f;

        GolfVerdict v = GolfRules.Judge(from, pos, finish, heading, edge);
        if (v == GolfVerdict.Made)
        {
            pos = finish;
            SetPhase(Phase.Done);
            AudioManager.Play(Sfx.Cheer);
            if (celebration != null)
            {
                celebration.SetActive(true);
                celebration.transform.SetAsLastSibling();
                celebrationTitle.text = tries == 1 ? "First try!" : "You made it!";
                celebrationLine.text = "mTiny reached the finish in " + tries + (tries == 1 ? " try" : " tries");
            }
            yield break;
        }

        AudioManager.Play(v == GolfVerdict.Edge ? Sfx.Bonk : Sfx.Oops);
        Say(GolfRules.Say(v), 1.5f);
        yield return new WaitForSeconds(1.1f);
        SetPhase(Phase.Spin);
        Say("Spin and try again!", 1.3f);
    }

    private void Draw()
    {
        mtiny.anchoredPosition = pos;
        mtinyPicture.localRotation = Quaternion.Euler(0f, 0f, heading - 90f);

        bool aiming = phase == Phase.Spin || phase == Phase.Timing;
        aimLine.gameObject.SetActive(aiming);
        aimHead.gameObject.SetActive(aiming);
        if (aiming)
        {
            Vector2 dir = DrawPath.Dir(heading);
            float len = phase == Phase.Timing ? 300f : 190f;
            aimLine.anchoredPosition = pos + dir * 95f;
            aimLine.sizeDelta = new Vector2(len, aimLine.sizeDelta.y);
            aimLine.localRotation = Quaternion.Euler(0f, 0f, heading);
            aimHead.anchoredPosition = pos + dir * (95f + len + 20f);
            aimHead.localRotation = Quaternion.Euler(0f, 0f, heading);
        }

        // The green zone: drive times that end on the card from here
        float need = GolfRules.NeedSeconds(pos, finish) / GolfRules.MaxSeconds;
        float tol = GolfRules.CardRadius / GolfRules.Speed / GolfRules.MaxSeconds;
        float lo = Mathf.Clamp01(need - tol), hi = Mathf.Clamp01(need + tol);
        var zoneParent = (RectTransform)barZone.parent;
        float w = zoneParent.rect.width;
        barZone.gameObject.SetActive(hi > lo);
        barZone.anchoredPosition = new Vector2(lo * w, 0f);
        barZone.sizeDelta = new Vector2((hi - lo) * w, barZone.sizeDelta.y);
        barMarker.anchoredPosition = new Vector2(bar * w, 0f);
        barFill.fillAmount = bar;
        secondsText.text = (bar * GolfRules.MaxSeconds).ToString("0.0") + " s";
        if (barGroup != null) barGroup.alpha = phase == Phase.Timing || phase == Phase.Drive ? 1f : 0.5f;
        triesText.text = "Tries: " + tries;
    }

    private void AddDot(Vector2 p)
    {
        Image d = null;
        foreach (Image x in dots) if (!x.gameObject.activeSelf) { d = x; break; }
        if (d == null)
        {
            if (dots.Count >= 120) return;
            var go = new GameObject("dot", typeof(RectTransform));
            go.transform.SetParent(trailRoot, false);
            d = go.AddComponent<Image>();
            d.sprite = trailDot;
            d.raycastTarget = false;
            d.color = new Color(1f, 1f, 1f, 0.6f);
            var rt = d.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.sizeDelta = new Vector2(16f, 16f);
            dots.Add(d);
        }
        d.gameObject.SetActive(true);
        d.rectTransform.anchoredPosition = p;
    }

    private void ClearTrail()
    {
        foreach (Image d in dots) d.gameObject.SetActive(false);
    }

    private void Say(string message, float seconds)
    {
        if (bubble == null) return;
        Rect a = Area;
        Vector2 p = pos + new Vector2(0f, 130f);
        p.x = Mathf.Clamp(p.x, 180f, a.width - 180f);
        p.y = Mathf.Min(p.y, a.height - 50f);
        bubble.Say(message, p, seconds);
    }
}
