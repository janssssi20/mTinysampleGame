using UnityEngine;

// Shrinks a fixed-size panel (like the piano) so it fits the screen's width
// on narrow screens such as 4:3 tablets; never grows it past full size.
[ExecuteAlways]
public class MiniFit : MonoBehaviour
{
    public float reserveLeft = 470f;    // room kept free on the left (for mTiny)
    public float margin = 40f;

    private RectTransform rect, parent;

    private void OnEnable()
    {
        rect = (RectTransform)transform;
        parent = rect.parent as RectTransform;
        Fit();
    }

    private void OnRectTransformDimensionsChange() { Fit(); }

    private void Update() { Fit(); }

    private void Fit()
    {
        if (rect == null || parent == null || rect.rect.width <= 0f) return;
        float room = parent.rect.width - reserveLeft - margin;
        float roomY = parent.rect.height - 220f;
        float s = Mathf.Clamp(Mathf.Min(room / rect.rect.width, roomY / rect.rect.height), 0.4f, 1f);
        if (Mathf.Abs(rect.localScale.x - s) > 0.001f) rect.localScale = new Vector3(s, s, 1f);
    }
}
