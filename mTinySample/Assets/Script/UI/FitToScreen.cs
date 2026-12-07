using UnityEngine;

// Keeps a piece of UI on screen on every screen shape (16:9, wide phones,
// 4:3 tablets). Shrink: scales it down just enough to fit (never up).
// Nudge (while playing): slides it back inside the edges every frame, after
// any bobbing animation has moved it. Where it already fits it does nothing,
// so the 16:9 layout stays as designed.
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class FitToScreen : MonoBehaviour
{
    public enum Mode { Shrink, Nudge }

    public Mode mode = Mode.Shrink;
    public float left = 20f, right = 20f, top = 20f, bottom = 20f;
    [Range(0.3f, 1f)] public float smallest = 0.5f;

    private RectTransform rect, parent;
    private Vector2 lastParentSize = -Vector2.one;
    private Vector2 lastSize = -Vector2.one;

    private void OnEnable()
    {
        rect = (RectTransform)transform;
        parent = rect.parent as RectTransform;
        lastParentSize = -Vector2.one;
        Apply();
    }

    private void Update()
    {
        if (parent == null || mode != Mode.Shrink) return;
        if (parent.rect.size != lastParentSize || rect.rect.size != lastSize) Apply();
    }

    private void LateUpdate()
    {
        if (mode == Mode.Nudge && Application.isPlaying) Apply();
    }

    private void Apply()
    {
        if (rect == null || parent == null) return;
        lastParentSize = parent.rect.size;
        lastSize = rect.rect.size;
        Rect room = parent.rect;
        room.xMin += left; room.xMax -= right; room.yMin += bottom; room.yMax -= top;
        Vector2 size = rect.rect.size, pivot = rect.pivot;
        if (size.x <= 0f || size.y <= 0f) return;

        if (mode == Mode.Shrink)
        {
            // (scale only: the layout's own positions are never changed)
            Vector2 p = rect.localPosition;
            float s = 1f;
            if (pivot.x > 0f) s = Mathf.Min(s, (p.x - room.xMin) / (pivot.x * size.x));
            if (pivot.x < 1f) s = Mathf.Min(s, (room.xMax - p.x) / ((1f - pivot.x) * size.x));
            if (pivot.y > 0f) s = Mathf.Min(s, (p.y - room.yMin) / (pivot.y * size.y));
            if (pivot.y < 1f) s = Mathf.Min(s, (room.yMax - p.y) / ((1f - pivot.y) * size.y));
            s = Mathf.Clamp(s, smallest, 1f);
            if (Mathf.Abs(rect.localScale.x - s) > 0.0005f) rect.localScale = new Vector3(s, s, 1f);
        }
        else if (Application.isPlaying)
        {
            Vector2 p = rect.localPosition;
            float sx = rect.localScale.x, sy = rect.localScale.y;
            float xMin = p.x - pivot.x * size.x * sx, xMax = p.x + (1f - pivot.x) * size.x * sx;
            float yMin = p.y - pivot.y * size.y * sy, yMax = p.y + (1f - pivot.y) * size.y * sy;
            Vector2 d = Vector2.zero;
            if (xMin < room.xMin) d.x = room.xMin - xMin; else if (xMax > room.xMax) d.x = room.xMax - xMax;
            if (yMin < room.yMin) d.y = room.yMin - yMin; else if (yMax > room.yMax) d.y = room.yMax - yMax;
            if (d != Vector2.zero) rect.anchoredPosition += d;
        }
    }
}
