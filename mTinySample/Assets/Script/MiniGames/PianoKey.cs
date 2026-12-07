using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One piano key: plays on touch-down (not on release), lights up briefly
public class PianoKey : MonoBehaviour, IPointerDownHandler
{
    [HideInInspector] public PianoGame game;
    public int semitone;
    public string label;
    public int colorIndex;
    public Image face;
    public Color upColor = Color.white;
    public Color downColor = new Color32(0xFF, 0xF4, 0xC2, 255);

    private float upAt;

    public void OnPointerDown(PointerEventData e)
    {
        if (game != null) game.Press(this);
        if (face != null) face.color = downColor;
        upAt = Time.unscaledTime + 0.18f;
    }

    private void Update()
    {
        if (face != null && upAt > 0f && Time.unscaledTime > upAt)
        {
            face.color = upColor;
            upAt = 0f;
        }
    }
}
