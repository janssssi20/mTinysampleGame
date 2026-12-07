using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Checks every screen the preview tool opens, at three screen shapes, for
// UI problems: text that doesn't fit its box, buttons covered by other
// things, pictures squashed or stretched, and things going off the screen.
// mTiny > Report > UI Check. Results: the Console and ui_check.txt in the
// preview folder.
public static class UIAudit
{
    public static readonly List<string> Findings = new List<string>();
    private static readonly HashSet<string> seen = new HashSet<string>();
    private static string sizeTag = "";

    [MenuItem("mTiny/Report/UI Check (all screens)")]
    public static void RunAll()
    {
        Findings.Clear();
        seen.Clear();
        UIPreview.Audit = true;
        try
        {
            foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(2268, 1080), new Vector2Int(1440, 1080) })
            {
                sizeTag = size.x + "x" + size.y;
                UIPreview.SetSize(size.x, size.y);
                UIPreview.CaptureAll();
                UIPreview.CaptureWorlds();
            }
            UIPreview.SetSize(1920, 1080);
            sizeTag = "all";
            UIPreview.CaptureMiniGames();
        }
        finally
        {
            UIPreview.Audit = false;
            UIPreview.SetSize(1920, 1080);
        }
        string file = Path.Combine(UIPreview.Folder, "ui_check.txt");
        File.WriteAllLines(file, Findings);
        foreach (string f in Findings) Debug.Log("[mTiny] UI " + f);
        Debug.Log("[mTiny] UI check: " + Findings.Count + " problems -> " + Path.GetFullPath(file));
    }

    private static void Report(string screen, string kind, Transform t, string detail)
    {
        string key = kind + "|" + PathOf(t) + "|" + screen.Split('_')[0];
        string line = sizeTag + " | " + screen + " | " + kind + " | " + PathOf(t) + " | " + detail;
        if (seen.Add(key + sizeTag)) Findings.Add(line);
    }

    private static string PathOf(Transform t)
    {
        var parts = new List<string>();
        for (Transform x = t; x != null && x.parent != null; x = x.parent) parts.Add(x.name);
        parts.Reverse();
        return string.Join("/", parts.Skip(Mathf.Max(0, parts.Count - 4)));
    }

    // Called by UIPreview after each screen is laid out for the camera
    public static void Check(string screen, Camera cam, int w, int h)
    {
        var screenRect = new Rect(0, 0, w, h);
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode != RenderMode.WorldSpace).ToList();
        foreach (Canvas canvas in canvases)
        {
            Camera ec = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : (canvas.worldCamera != null ? canvas.worldCamera : cam);

            // ---- text that doesn't fit ----
            foreach (TMP_Text t in canvas.GetComponentsInChildren<TMP_Text>(false))
            {
                if (!Visible(t) || string.IsNullOrWhiteSpace(t.text)) continue;
                t.ForceMeshUpdate();
                Vector2 box = t.rectTransform.rect.size;
                Bounds b = t.textBounds;
                if (b.size.x <= 0f) continue;
                bool wide = b.size.x > box.x + 6f, tall = b.size.y > box.y + 8f;
                if ((wide || tall) && !InsideScroll(t.transform))
                    Report(screen, "text too big", t.transform, "'" + Short(t.text) + "' needs " + b.size.x.ToString("0") + "x" + b.size.y.ToString("0") + " in " + box.x.ToString("0") + "x" + box.y.ToString("0"));
            }

            // ---- pictures squashed or stretched ----
            foreach (Image img in canvas.GetComponentsInChildren<Image>(false))
            {
                if (!Visible(img) || img.sprite == null || img.type != Image.Type.Simple || img.preserveAspect) continue;
                if (img.sprite.border.sqrMagnitude > 0f) continue;                     // made to stretch (9-slice)
                Rect sr = img.sprite.rect;
                if (sr.width <= 16f || sr.height <= 16f) continue;                       // plain fills
                Vector2 r = img.rectTransform.rect.size;
                if (r.x < 8f || r.y < 8f) continue;
                if (r.x >= w * 0.9f && r.y >= h * 0.9f) continue;                        // full-screen backgrounds
                float a1 = sr.width / sr.height, a2 = r.x / r.y;
                float off = Mathf.Max(a1, a2) / Mathf.Min(a1, a2);
                if (off > 1.25f)
                    Report(screen, "picture stretched", img.transform, img.sprite.name + " " + sr.width.ToString("0") + "x" + sr.height.ToString("0") + " shown " + r.x.ToString("0") + "x" + r.y.ToString("0") + " (" + off.ToString("0.0") + "x)");
            }

            // ---- off the screen ----
            foreach (Graphic g in canvas.GetComponentsInChildren<Graphic>(false))
            {
                if (!Visible(g) || InsideScroll(g.transform) || Masked(g.transform)) continue;
                Rect s = ScreenRect(g.rectTransform, ec);
                if (s.width >= w * 0.9f || s.height >= h * 0.9f) continue;            // backgrounds
                float outX = Mathf.Max(0f, -s.xMin) + Mathf.Max(0f, s.xMax - w);
                float outY = Mathf.Max(0f, -s.yMin) + Mathf.Max(0f, s.yMax - h);
                if (outX > 10f || outY > 10f)
                    Report(screen, "off screen", g.transform, "sticks out " + outX.ToString("0") + "px x, " + outY.ToString("0") + "px y");
            }

            // ---- buttons covered by something else ----
            var raycaster = canvas.GetComponent<GraphicRaycaster>();
            var es = Object.FindFirstObjectByType<EventSystem>();
            if (raycaster == null || es == null) continue;
            var hits = new List<RaycastResult>();
            foreach (Selectable sel in canvas.GetComponentsInChildren<Selectable>(false))
            {
                if (!sel.IsActive() || sel.targetGraphic == null || !Visible(sel.targetGraphic)) continue;
                Rect s = ScreenRect((RectTransform)sel.transform, ec);
                if (!screenRect.Overlaps(s)) continue;
                Vector2 c = new Vector2(Mathf.Clamp(s.center.x, 1, w - 1), Mathf.Clamp(s.center.y, 1, h - 1));
                hits.Clear();
                raycaster.Raycast(new PointerEventData(es) { position = c }, hits);
                if (hits.Count == 0) continue;
                GameObject top = hits[0].gameObject;
                if (top.transform.IsChildOf(sel.transform)) continue;
                Rect ts = ScreenRect((RectTransform)top.transform, ec);
                if (ts.width >= w * 0.8f && ts.height >= h * 0.8f) continue;            // a whole-screen panel on top (by design)
                if (sel.transform.IsChildOf(top.transform)) continue;
                Report(screen, "button covered", sel.transform, "by " + PathOf(top.transform));
            }
        }
    }

    private static bool Visible(Graphic g)
    {
        if (g == null || !g.enabled || !g.gameObject.activeInHierarchy) return false;
        if (g.color.a < 0.05f) return false;
        for (Transform t = g.transform; t != null; t = t.parent)
        {
            var cg = t.GetComponent<CanvasGroup>();
            if (cg != null && cg.alpha < 0.05f) return false;
        }
        return true;
    }

    private static bool InsideScroll(Transform t)
    {
        var sr = t.GetComponentInParent<ScrollRect>();
        return sr != null && sr.content != null && t.IsChildOf(sr.content);
    }

    private static bool Masked(Transform t)
    {
        for (Transform p = t.parent; p != null; p = p.parent)
            if (p.GetComponent<RectMask2D>() != null || p.GetComponent<Mask>() != null) return true;
        return false;
    }

    private static Rect ScreenRect(RectTransform r, Camera cam)
    {
        var c = new Vector3[4];
        r.GetWorldCorners(c);
        Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, c[0]);
        Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    private static string Short(string s)
    {
        s = s.Replace("\n", " ");
        return s.Length > 28 ? s.Substring(0, 28) + "…" : s;
    }
}
