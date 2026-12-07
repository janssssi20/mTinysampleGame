using TMPro;
using UnityEngine;

// A speech bubble that pops up next to mTiny and fades away by itself
public class MiniBubble : MonoBehaviour
{
    public TMP_Text text;
    public CanvasGroup group;

    private float hideAt = -1f;

    private void Awake()
    {
        if (group != null) group.alpha = 0f;
    }

    public void Say(string message, Vector2 anchoredPosition, float seconds = 1.8f)
    {
        if (text != null) text.text = message;
        var rect = (RectTransform)transform;
        rect.anchoredPosition = anchoredPosition;
        transform.SetAsLastSibling();
        if (group != null) group.alpha = 1f;
        hideAt = Time.unscaledTime + seconds;
    }

    private void Update()
    {
        if (group == null || hideAt < 0f) return;
        if (Time.unscaledTime > hideAt)
        {
            group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime * 4f);
            if (group.alpha <= 0f) hideAt = -1f;
        }
    }
}
