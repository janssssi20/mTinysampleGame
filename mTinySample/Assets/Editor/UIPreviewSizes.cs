using UnityEditor;

// Batch helpers: capture all screens at one screen shape
public static class UIPreviewSizes
{
    public static void Wide() { UIPreview.SetSize(2268, 1080); UIPreview.CaptureAll(); UIPreview.CaptureWorlds(); UIPreview.SetSize(1920, 1080); }
    public static void Normal() { UIPreview.SetSize(1920, 1080); UIPreview.CaptureAll(); UIPreview.CaptureWorlds(); }
}
