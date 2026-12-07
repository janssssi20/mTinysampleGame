using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Fits the UI to every screen shape (16:9, wide phones, 4:3 tablets)
// without changing the 16:9 layout: panels that would be cut off shrink
// just enough, the title's speech bubble slides back on screen, and long
// instructions shrink their text to fit. Safe to run again.
// (The Customize boards, reward card and Mini Games are fitted by their
// own setups.)
public static class UIFixSetup
{
    [MenuItem("mTiny/Setup/Fit UI to All Screens")]
    public static void Run()
    {
        MainMenu();
        InstructionText("Assets/Scenes/Mission.unity");
        InstructionText("Assets/Scenes/World.unity");
        Debug.Log("[mTiny] UI fitted to all screen shapes.");
    }

    private static void MainMenu()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);

        // "Hi! Let's play!" stays where it was placed, but never off the edge
        Transform speech = Find(scene, "speech");
        if (speech != null) Fit(speech, FitToScreen.Mode.Nudge, 16f, 16f, 16f, 16f);

        // Settings box shrinks on short screens
        Transform settings = Find(scene, "settingsPanel");
        Transform box = settings != null ? settings.Find("box") : null;
        if (box != null) Fit(box, FitToScreen.Mode.Shrink, 24f, 24f, 24f, 24f);

        // Mission map: the five stage cards go in one column that shrinks to
        // fit short screens (wide phones); on 16:9 nothing changes
        Transform map = Find(scene, "missionMap");
        if (map != null && map.Find("stageColumn") == null)
        {
            var column = new GameObject("stageColumn", typeof(RectTransform));
            column.layer = LayerMask.NameToLayer("UI");
            var c = (RectTransform)column.transform;
            c.SetParent(map, false);
            c.anchorMin = c.anchorMax = new Vector2(0f, 1f);
            c.pivot = new Vector2(0f, 1f);
            c.anchoredPosition = new Vector2(20f, -130f);
            c.sizeDelta = new Vector2(340f, 925f);
            Transform first = map.Find("cardHighlight0");
            if (first != null) c.SetSiblingIndex(first.GetSiblingIndex());
            for (int i = 0; i < 5; i++)
            {
                foreach (string n in new[] { "cardHighlight" + i, "stageCard" + i })
                {
                    var child = map.Find(n) as RectTransform;
                    if (child == null) continue;
                    Vector2 pos = child.anchoredPosition;
                    child.SetParent(c, false);
                    child.anchoredPosition = pos - c.anchoredPosition;
                }
            }
        }
        Transform col = map != null ? map.Find("stageColumn") : null;
        if (col != null)
        {
            FitToScreen f = Fit(col, FitToScreen.Mode.Shrink, 0f, 0f, 0f, 16f);
            f.top = 0f;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // Long instructions shrink to fit their box instead of spilling out
    private static void InstructionText(string path)
    {
        Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var builder = Object.FindFirstObjectByType<MissionBoardBuilder>(FindObjectsInactive.Include);
        TMP_Text t = builder != null ? builder.instructionText : null;
        if (t == null)
        {
            Transform tr = Find(scene, "instructionText");
            t = tr != null ? tr.GetComponent<TMP_Text>() : null;
        }
        if (t == null) return;
        float size = t.enableAutoSizing ? t.fontSizeMax : t.fontSize;
        t.enableAutoSizing = true;
        t.fontSizeMax = size;
        t.fontSizeMin = Mathf.Round(size * 0.6f);
        t.enableWordWrapping = true;
        EditorUtility.SetDirty(t);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static FitToScreen Fit(Transform t, FitToScreen.Mode mode, float left, float right, float top, float bottom)
    {
        FitToScreen f = t.GetComponent<FitToScreen>();
        if (f == null) f = t.gameObject.AddComponent<FitToScreen>();
        f.mode = mode;
        f.left = left; f.right = right; f.top = top; f.bottom = bottom;
        if (mode == FitToScreen.Mode.Nudge) t.localScale = Vector3.one;     // nudging never resizes
        EditorUtility.SetDirty(f);
        return f;
    }

    private static Transform Find(Scene scene, string name)
    {
        return scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == name);
    }
}
