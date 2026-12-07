using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The pen's ink on the Draw paper: thick round-ended lines built as a light
// mesh (no texture painting, so it stays smooth on low-spec devices and the
// web). Each piece holds a limited number of segments; Draw starts a new
// piece when one fills up.
[RequireComponent(typeof(CanvasRenderer))]
public class InkStrokes : MaskableGraphic
{
    public const int MaxSegments = 400;
    public float width = 12f;

    private struct Segment { public Vector2 a, b; public Color32 color; }
    private readonly List<Segment> segments = new List<Segment>();

    public bool IsFull => segments.Count >= MaxSegments;
    public int Count => segments.Count;

    public void Add(Vector2 from, Vector2 to, Color color)
    {
        segments.Add(new Segment { a = from, b = to, color = color });
        SetVerticesDirty();
    }

    public void Clear()
    {
        segments.Clear();
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float r = width * 0.5f;
        foreach (Segment s in segments)
        {
            Vector2 d = s.b - s.a;
            if (d.sqrMagnitude > 0.0001f)
            {
                Vector2 n = new Vector2(-d.y, d.x).normalized * r;
                int i = vh.currentVertCount;
                vh.AddVert(s.a + n, s.color, Vector2.zero);
                vh.AddVert(s.b + n, s.color, Vector2.zero);
                vh.AddVert(s.b - n, s.color, Vector2.zero);
                vh.AddVert(s.a - n, s.color, Vector2.zero);
                vh.AddTriangle(i, i + 1, i + 2);
                vh.AddTriangle(i, i + 2, i + 3);
            }
            Cap(vh, s.b, r, s.color);
        }
    }

    // A small octagon at each joint keeps corners and ends round
    private static void Cap(VertexHelper vh, Vector2 c, float r, Color32 color)
    {
        int centre = vh.currentVertCount;
        vh.AddVert(c, color, Vector2.zero);
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.PI / 4f;
            vh.AddVert(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, color, Vector2.zero);
        }
        for (int k = 0; k < 8; k++) vh.AddTriangle(centre, centre + 1 + k, centre + 1 + (k + 1) % 8);
    }
}
