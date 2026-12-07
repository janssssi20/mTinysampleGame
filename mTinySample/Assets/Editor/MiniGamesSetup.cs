using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mini Games (Draw, Golf, Piano): a separate scene with its own scripts.
// Builds Assets/Scenes/MiniGames.unity from scratch, lists it in Build
// Settings and adds one "Mini Games" button to the title screen. Nothing
// else in the game changes. Safe to run again.
public static class MiniGamesSetup
{
    public const string ScenePath = "Assets/Scenes/MiniGames.unity";
    private const string Art = "Assets/Image/minigames/";
    private const string CatalogPath = "Assets/Data/MissionCatalog.asset";

    private static readonly Color Ink = Hex("2E2A4F"), Cream = Hex("FFF8E7"), GoC = Hex("3DBE6B"), Blue = Hex("4A9DFF");
    private static readonly Color Orange = Hex("FF8A5B"), Purple = Hex("9B6BFF"), Yellow = Hex("FFC93C"), Pink = Hex("FF7EB6");
    private static readonly Color Teal = Hex("2BB3A3"), Red = Hex("FF5A5A"), Leaf = Hex("3F8A33"), Grass = Hex("2E5B2A");

    private static TMP_FontAsset title, body;
    private static Sprite chunky, chunkyCircle, home, white;
    private static readonly List<Image> mtinyImages = new List<Image>();

    [MenuItem("mTiny/Setup/Mini Games")]
    public static void Run()
    {
        title = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Fredoka SDF.asset");
        body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Andika SDF.asset");
        chunky = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Image/ui/ui_chunky.png");
        chunkyCircle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Image/ui/ui_chunky_circle.png");
        home = UIEnhancer.LoadIcon("icon_home");

        ImportArt();
        white = Load("dot");
        ReadMissionLook();
        BuildScene();
        AddToBuildList();
        AddTitleButton();
        Debug.Log("[mTiny] Mini Games ready (Draw, Golf, Piano).");
    }

    // =========================================================
    // ART
    // =========================================================

    private static void ImportArt()
    {
        AssetDatabase.Refresh();
        foreach (string f in Directory.GetFiles(Art, "*.png"))
        {
            string path = f.Replace('\\', '/');
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.wrapMode = path.EndsWith("paper_tile.png") || path.EndsWith("aim_dash.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Compressed;
            imp.SaveAndReimport();
        }
    }

    private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

    private static Sprite CostumePicture(Costume c) =>
        AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Image/costumes/costume_" + c.ToString().ToLower() + ".png");

    // =========================================================
    // SCENE
    // =========================================================

    private static void BuildScene()
    {
        mtinyImages.Clear();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Hex("FBF6EA");
        cam.orthographic = true;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        camGo.AddComponent<AudioListener>();

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();

        var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.layer = LayerMask.NameToLayer("UI");
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasGo.transform;

        var menu = canvasGo.AddComponent<MiniGamesMenu>();
        menu.catalog = AssetDatabase.LoadAssetAtPath<MissionCatalog>(CatalogPath);
        menu.costumePictures = new Sprite[CostumeRules.Count];
        for (int i = 0; i < CostumeRules.Count; i++) menu.costumePictures[i] = CostumePicture((Costume)i);

        menu.hub = Hub(root, menu);
        menu.games = new[] { DrawScreen(root, menu), GolfScreen(root, menu), PianoScreen(root, menu) };
        menu.mtinyImages = mtinyImages.ToArray();
        foreach (GameObject g in menu.games) g.SetActive(false);
        EditorUtility.SetDirty(menu);

        UIEnhancer.AddTouchFeedback(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TempBarPrefab) != null) AssetDatabase.DeleteAsset(TempBarPrefab);
    }

    private static RectTransform Screen(Transform root, string name, Color bg)
    {
        RectTransform s = Rect(name, root);
        Fill(s, 0f);
        var img = s.gameObject.AddComponent<Image>();
        img.color = bg;
        return s;
    }

    private static void Header(RectTransform screen, MiniGamesMenu menu, string heading)
    {
        // The same home button as the Mission screen
        Button b = LookButton(screen, "homeButton", homeLook, Orange, home, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(95f, -85f), new Vector2(110f, 110f));
        UnityEventTools.AddPersistentListener(b.onClick, menu.Home);
        if (heading == null) return;
        Image pill = Img(screen, "titlePill", chunky, new Vector2(0.5f, 1f), new Vector2(0f, -85f), new Vector2(560f, 110f));
        pill.type = Image.Type.Sliced; pill.color = Cream;
        Txt(pill.transform, "title", heading, 66, Ink, title, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(540f, 100f)).fontStyle = FontStyles.Bold;
    }

    private static Image Mtiny(Transform parent, string name, Vector2 anchor, Vector2 pos, float size)
    {
        // The costume pictures have empty space around the robot (it fills about half),
        // so the picture is drawn about twice the size of the spot it stands in
        Image img = Img(parent, name, CostumePicture(Costume.None), anchor, pos, new Vector2(size, size) * 1.95f);
        img.preserveAspect = true;
        mtinyImages.Add(img);
        return img;
    }

    // ---------------- HUB ----------------

    private static GameObject Hub(Transform root, MiniGamesMenu menu)
    {
        RectTransform s = Screen(root, "hub", Hex("FFE6A3"));
        Header(s, menu, "Mini Games");
        string[] names = { "Draw", "Golf", "Piano" };
        string[] lines = { "mTiny draws your code", "Aim, time it, drive to the flag!", "Play songs with mTiny" };
        Color[] backs = { Color.white, Hex("A9DE92"), Hex("FFE3C2") };
        Color[] heads = { Blue, GoC, Purple };
        string[] art = { "card_draw", "card_golf", "card_piano" };
        Vector2[] mt = { new Vector2(15f, -65f), new Vector2(-100f, -70f), new Vector2(0f, 170f) };
        float[] mtSize = { 170f, 180f, 160f };
        for (int i = 0; i < 3; i++)
        {
            Image card = Img(s, "card" + names[i], chunky, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 560f, -40f), new Vector2(500f, 640f));
            card.type = Image.Type.Sliced; card.color = backs[i]; card.raycastTarget = true;
            var mask = card.gameObject.AddComponent<RectMask2D>();
            mask.padding = new Vector4(4f, 8f, 4f, 4f);
            Img(card.transform, "art", Load(art[i]), new Vector2(0.5f, 1f), new Vector2(0f, -246f), new Vector2(500f, 492f));
            Image m = Mtiny(card.transform, "mtiny", new Vector2(0.5f, 0.5f), mt[i], mtSize[i]);
            if (i == 1) m.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 20f);
            Image strip = Img(card.transform, "label", chunky, new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(492f, 156f));
            strip.type = Image.Type.Sliced; strip.color = new Color(1f, 1f, 1f, 0.96f);
            Txt(strip.transform, "name", names[i], 64, heads[i], title, new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(460f, 76f)).fontStyle = FontStyles.Bold;
            Txt(strip.transform, "line", lines[i], 28, Hex("6B6788"), body, new Vector2(0.5f, 0.5f), new Vector2(0f, -36f), new Vector2(470f, 40f));
            Button b = card.gameObject.AddComponent<Button>();
            b.targetGraphic = card;
            UnityEventTools.AddIntPersistentListener(b.onClick, menu.Play, i);
        }
        return s.gameObject;
    }

    // ---------------- THE MISSION SCREEN'S LOOK ----------------
    // Draw uses the same header, buttons, block bar and palette as the
    // Mission screen: their sprites, colours and places are read from the
    // Mission scene and rebuilt here (no links to Mission scripts).

    private class Look
    {
        public Sprite sprite; public Image.Type type; public Color color = Color.white; public float ppu = 1f;
        public Vector2 aMin, aMax, pos, size, pivot;
        public Sprite glyph; public Vector2 glyphSize; public Color glyphColor = Color.white;
    }

    private static Look homeLook, undoLook, resetLook, runLook, barLook, paletteLook, paletteRect;
    private static Sprite leftBlock, rightBlock, startBlock;

    // The Mission's sequence bar, copied through a temporary prefab
    private const string TempBarPrefab = "Assets/__MiniGamesSequenceBar.prefab";
    private static GameObject barPrefab;
    private static string barContentPath, barSlotPath;
    private static GameObject barIconPrefab;
    private static Vector2 barIconSize = new Vector2(150f, 150f);
    private static Sprite barRing;
    private static float barHighlightScale = 1.18f, barDimAlpha = 0.45f;
    private static Color barRunGlow = new Color(0.36f, 0.69f, 0.25f), barProblemGlow = new Color(0.9f, 0.2f, 0.15f);
    private static TMP_FontAsset headingFont;
    private static float headingSize = 30f;

    private static Look LookOf(Transform t)
    {
        if (t == null) return null;
        var l = new Look();
        var r = (RectTransform)t;
        l.aMin = r.anchorMin; l.aMax = r.anchorMax; l.pos = r.anchoredPosition; l.size = r.sizeDelta; l.pivot = r.pivot;
        Image img = t.GetComponent<Image>();
        if (img != null) { l.sprite = img.sprite; l.type = img.type; l.color = img.color; l.ppu = img.pixelsPerUnitMultiplier; }
        Image g = t.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.transform != t);
        if (g != null) { l.glyph = g.sprite; l.glyphSize = g.rectTransform.rect.size; l.glyphColor = g.color; }
        return l;
    }

    private static void ReadMissionLook()
    {
        Scene s = EditorSceneManager.OpenScene("Assets/Scenes/Mission.unity", OpenSceneMode.Single);
        Transform header = FindIn(s, "header");
        if (header != null)
        {
            undoLook = LookOf(header.Find("undoButton"));
            resetLook = LookOf(header.Find("resetButton"));
            runLook = LookOf(header.Find("run"));
            Transform seq = header.Find("blockSequenceUI");
            barLook = LookOf(seq != null ? seq.Find("Image") : null);
            var mgr = Object.FindFirstObjectByType<SequenceUIManager>(FindObjectsInactive.Include);
            if (seq != null && mgr != null && mgr.content != null && mgr.content.IsChildOf(seq))
            {
                barContentPath = RelPath(seq, mgr.content);
                barSlotPath = mgr.nextSlot != null && mgr.nextSlot.IsChildOf(seq) ? RelPath(seq, mgr.nextSlot) : null;
                barIconPrefab = mgr.iconPrefab; barIconSize = mgr.iconSize; barRing = mgr.ringSprite;
                barHighlightScale = mgr.highlightScale; barDimAlpha = mgr.dimAlpha;
                barRunGlow = mgr.runningGlow; barProblemGlow = mgr.problemGlow;
                GameObject clone = Object.Instantiate(seq.gameObject);
                clone.name = "blockSequenceUI";
                // keep only what the bar shows: its blocks are added by Draw
                Transform content = clone.transform.Find(barContentPath);
                foreach (Transform child in content.Cast<Transform>().ToList())
                    if (barSlotPath == null || child != clone.transform.Find(barSlotPath)) Object.DestroyImmediate(child.gameObject);
                barPrefab = PrefabUtility.SaveAsPrefabAsset(clone, TempBarPrefab);
                Object.DestroyImmediate(clone);
            }
        }
        // The header's home button is a prefab the Mission setup paints as an
        // orange circle with a white house: built the same way below
        homeLook = null;
        Transform palette = FindIn(s, "commandblock_group");
        paletteRect = LookOf(palette);
        paletteLook = LookOf(palette != null ? palette.Find("bg") : null);
        TMP_Text move = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TMP_Text>(true))
            .FirstOrDefault(t => palette != null && t.transform.IsChildOf(palette) && t.text.Contains("Move"));
        headingFont = move != null ? move.font : title;
        headingSize = move != null ? move.fontSize : 30f;
        var cm = Object.FindFirstObjectByType<CommandManager>(FindObjectsInactive.Include);
        if (cm != null) { leftBlock = cm.leftIcon; rightBlock = cm.rightIcon; startBlock = cm.StartFlagIcon; }
    }

    private static string RelPath(Transform root, Transform t)
    {
        var parts = new List<string>();
        for (Transform x = t; x != null && x != root; x = x.parent) parts.Add(x.name);
        parts.Reverse();
        return string.Join("/", parts);
    }

    private static Transform FindIn(Scene s, string name) =>
        s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == name);

    // A button rebuilt from a Mission button's look (falls back to a chunky circle)
    private static Button LookButton(Transform parent, string name, Look look, Color fallback, Sprite fallbackGlyph,
        Vector2 aMin, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        Image img = Img(parent, name, look != null && look.sprite != null ? look.sprite : chunkyCircle, aMin, pos, size);
        var r = img.rectTransform;
        if (look != null) { r.anchorMin = look.aMin; r.anchorMax = look.aMax; r.pivot = look.pivot; r.anchoredPosition = look.pos; r.sizeDelta = look.size; }
        else { r.pivot = pivot; }
        img.type = look != null ? look.type : Image.Type.Simple;
        img.color = look != null ? look.color : fallback;
        if (look != null) img.pixelsPerUnitMultiplier = look.ppu;
        img.preserveAspect = look == null || look.type == Image.Type.Simple;
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        Sprite glyph = look != null && look.glyph != null ? look.glyph : fallbackGlyph;
        if (glyph != null)
        {
            Vector2 gs = look != null && look.glyph != null ? look.glyphSize : size * 0.5f;
            Image g = Img(img.transform, "glyph", glyph, new Vector2(0.5f, 0.5f), Vector2.zero, gs);
            g.color = look != null && look.glyph != null ? look.glyphColor : Color.white;
            g.preserveAspect = true;
        }
        return b;
    }

    private static TMP_Text GroupHeading(Transform parent, string text, Color color, Vector2 pos)
    {
        TMP_Text t = Txt(parent, "heading " + text, text, headingSize, color, headingFont ?? title, new Vector2(0f, 1f), pos, new Vector2(440f, 44f));
        t.alignment = TextAlignmentOptions.MidlineLeft;
        t.fontStyle = FontStyles.Bold;
        return t;
    }

    // ---------------- DRAW ----------------

    private static GameObject DrawScreen(Transform root, MiniGamesMenu menu)
    {
        RectTransform s = Screen(root, "draw", Hex("EAF6FF"));
        var game = s.gameObject.AddComponent<DrawGame>();

        // Header, as on the Mission screen: home, the block bar, undo, reset, run
        RectTransform header = Rect("header", s);
        header.anchorMin = new Vector2(0f, 1f); header.anchorMax = new Vector2(1f, 1f); header.pivot = new Vector2(0.5f, 1f);
        header.anchoredPosition = Vector2.zero; header.sizeDelta = new Vector2(0f, 200f);
        Button homeB = LookButton(s, "homeButton", homeLook, Orange, home, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(95f, -85f), new Vector2(110f, 110f));
        if (homeLook == null) Place(homeB.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(95f, -85f), new Vector2(110f, 110f));
        UnityEventTools.AddPersistentListener(homeB.onClick, menu.Home);

        if (barPrefab != null)
        {
            var barGo = (GameObject)PrefabUtility.InstantiatePrefab(barPrefab, header);
            PrefabUtility.UnpackPrefabInstance(barGo, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            barGo.name = "blockSequenceUI";
            var seqUI = barGo.AddComponent<SequenceUIManager>();
            seqUI.content = barGo.transform.Find(barContentPath);
            seqUI.nextSlot = barSlotPath != null ? (RectTransform)barGo.transform.Find(barSlotPath) : null;
            seqUI.iconPrefab = barIconPrefab; seqUI.iconSize = barIconSize; seqUI.ringSprite = barRing;
            seqUI.highlightScale = barHighlightScale; seqUI.dimAlpha = barDimAlpha;
            seqUI.runningGlow = barRunGlow; seqUI.problemGlow = barProblemGlow;
            game.sequence = seqUI;
            game.barBlocks = new Image[0];
        }
        else
        {
            Debug.LogWarning("[mTiny] Mission sequence bar not found: Draw keeps its simple bar.");
            game.barBlocks = new Image[0];
        }
        game.undoButton = LookButton(header, "undoButton", undoLook, Orange, UIEnhancer.LoadIcon("icon_undo"), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-634f, -38f), new Vector2(117f, 117f));
        game.clearButton = LookButton(header, "resetButton", resetLook, Color.white, UIEnhancer.LoadIcon("icon_replay"), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-460f, -32f), new Vector2(127f, 130f));
        game.playButton = LookButton(header, "run", runLook, GoC, UIEnhancer.LoadIcon("icon_play"), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-274f, -28f), new Vector2(151f, 134f));

        // Paper: below the header, left of the palette
        Image paper = Img(s, "paper", null, Vector2.zero, Vector2.zero, Vector2.zero);
        paper.rectTransform.anchorMin = new Vector2(0f, 0f); paper.rectTransform.anchorMax = new Vector2(1f, 1f);
        paper.rectTransform.offsetMin = new Vector2(40f, 30f); paper.rectTransform.offsetMax = new Vector2(-556f, -214f);
        paper.color = Color.white;
        paper.gameObject.AddComponent<RectMask2D>();
        RectTransform dotsR = Rect("dots", paper.transform);
        Fill(dotsR, 0f);
        var dots = dotsR.gameObject.AddComponent<RawImage>();
        dots.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "paper_tile.png");
        dots.raycastTarget = false;
        dots.uvRect = new Rect(0f, 0f, 1324f / 40f, 836f / 40f);           // the game sets the exact tiling for the screen
        game.paperDots = dots;
        Image frame = Img(s, "paperFrame", chunky, Vector2.zero, Vector2.zero, Vector2.zero);
        frame.rectTransform.anchorMin = paper.rectTransform.anchorMin; frame.rectTransform.anchorMax = paper.rectTransform.anchorMax;
        frame.rectTransform.offsetMin = paper.rectTransform.offsetMin - new Vector2(6f, 10f); frame.rectTransform.offsetMax = paper.rectTransform.offsetMax + new Vector2(6f, 6f);
        frame.type = Image.Type.Sliced; frame.color = Hex("D9E3EE");
        frame.transform.SetSiblingIndex(paper.transform.GetSiblingIndex());

        RectTransform ink = Rect("ink", paper.transform);
        Fill(ink, 0f);
        RectTransform bot = Rect("mtiny", paper.transform);
        bot.anchorMin = bot.anchorMax = Vector2.zero;
        bot.sizeDelta = new Vector2(150f, 150f);
        Image pic = Mtiny(bot, "picture", new Vector2(0.5f, 0.5f), Vector2.zero, 150f);
        Image pen = Img(bot, "pen", Load("pen"), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(46f, 120f));
        pen.rectTransform.pivot = new Vector2(0.5f, 0f);
        game.paper = paper.rectTransform;
        game.inkRoot = ink;
        game.mtiny = bot;
        game.mtinyPicture = pic.rectTransform;
        game.pen = pen.rectTransform;
        game.bubble = Bubble(paper.transform, Vector2.zero);

        // Palette, as on the Mission screen: grouped blocks with coloured headings
        Image panel = Img(s, "palette", paletteLook != null ? paletteLook.sprite : chunky, Vector2.zero, Vector2.zero, Vector2.zero);
        var pr = panel.rectTransform;
        if (paletteRect != null) { pr.anchorMin = paletteRect.aMin; pr.anchorMax = paletteRect.aMax; pr.pivot = paletteRect.pivot; pr.anchoredPosition = paletteRect.pos; pr.sizeDelta = paletteRect.size; }
        else { pr.anchorMin = new Vector2(1f, 0f); pr.anchorMax = new Vector2(1f, 1f); pr.pivot = new Vector2(1f, 0.5f); pr.anchoredPosition = new Vector2(-16f, -90f); pr.sizeDelta = new Vector2(500f, -212f); }
        panel.type = paletteLook != null ? paletteLook.type : Image.Type.Sliced;
        panel.color = paletteLook != null ? paletteLook.color : Color.white;
        if (paletteLook != null) panel.pixelsPerUnitMultiplier = paletteLook.ppu;

        RectTransform content = Rect("content", panel.transform);
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f); content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = new Vector2(0f, -12f); content.sizeDelta = new Vector2(470f, 720f);
        UIFixSetup.Fit(content, FitToScreen.Mode.Shrink, 0f, 0f, 0f, 12f);       // short screens

        DrawBlock[] drawing = { DrawBlock.PenUp, DrawBlock.PenDown, DrawBlock.Line, DrawBlock.Diagonal,
                                DrawBlock.Wave, DrawBlock.Circle, DrawBlock.Square, DrawBlock.Rectangle,
                                DrawBlock.Parallelogram, DrawBlock.Trapezoid, DrawBlock.Hexagon, DrawBlock.Star };
        DrawBlock[] moving = { DrawBlock.Start, DrawBlock.TurnLeft, DrawBlock.TurnRight };
        var all = (DrawBlock[])System.Enum.GetValues(typeof(DrawBlock));
        game.blockSprites = all.Select(BlockSprite).ToArray();
        var buttons = new List<Button>();
        var blocks = new List<DrawBlock>();
        const float bs = 104f, step = 113f;

        // As in Missions: Move first, starting with the start flag (it pulses
        // until pressed; the other blocks wake up after it)
        GroupHeading(content, "Move", Blue, new Vector2(232f, -24f));
        for (int i = 0; i < moving.Length; i++)
            AddPaletteBlock(content, moving[i], new Vector2(64f + i * step, -100f), bs, buttons, blocks);
        buttons[0].gameObject.AddComponent<PulseScale>();
        GroupHeading(content, "Draw", Leaf, new Vector2(232f, -186f));
        for (int i = 0; i < drawing.Length; i++)
            AddPaletteBlock(content, drawing[i], new Vector2(64f + (i % 4) * step, -262f - (i / 4) * step), bs, buttons, blocks);
        game.paletteButtons = buttons.ToArray();
        game.paletteBlocks = blocks.ToArray();

        GroupHeading(content, "Pen colour", Ink, new Vector2(232f, -582f));
        Color[] colors = { Blue, Red, GoC, Purple, Orange, Ink };
        game.colors = colors;
        game.colorButtons = new Button[colors.Length];
        game.colorRings = new GameObject[colors.Length];
        for (int i = 0; i < colors.Length; i++)
        {
            Vector2 p = new Vector2(52f + i * 74f, -650f);
            Image ring = Img(content, "ring" + i, chunkyCircle, new Vector2(0f, 1f), p, new Vector2(72f, 72f));
            ring.color = Ink;
            Image sw = Img(content, "colour" + i, chunkyCircle, new Vector2(0f, 1f), p, new Vector2(58f, 58f));
            sw.color = colors[i]; sw.raycastTarget = true;
            var b = sw.gameObject.AddComponent<Button>();
            b.targetGraphic = sw;
            game.colorButtons[i] = b;
            game.colorRings[i] = ring.gameObject;
        }
        EditorUtility.SetDirty(game);
        return s.gameObject;
    }

    // The real command blocks: turns from the Mission palette, drawing blocks
    // from Image/mtiny command blocks/Draw Blocks
    private const string DrawBlocks = "Assets/Image/mtiny command blocks/Draw Blocks/";
    private static readonly Dictionary<DrawBlock, string> DrawBlockFiles = new Dictionary<DrawBlock, string>
    {
        { DrawBlock.PenUp, "Layer 35" }, { DrawBlock.PenDown, "Layer 36" }, { DrawBlock.Circle, "Layer 41" },
        { DrawBlock.Line, "Layer 34" }, { DrawBlock.Wave, "Layer 37" }, { DrawBlock.Diagonal, "Layer 40" },
        { DrawBlock.Star, "Layer 33" }, { DrawBlock.Hexagon, "Layer 38" }, { DrawBlock.Square, "Layer 39" },
        { DrawBlock.Rectangle, "Layer 21" }, { DrawBlock.Parallelogram, "Layer 22" }, { DrawBlock.Trapezoid, "Layer 23" },
    };

    private static Sprite BlockSprite(DrawBlock b)
    {
        if (b == DrawBlock.TurnLeft && leftBlock != null) return leftBlock;
        if (b == DrawBlock.TurnRight && rightBlock != null) return rightBlock;
        if (b == DrawBlock.Start && startBlock != null) return startBlock;
        string file;
        if (DrawBlockFiles.TryGetValue(b, out file))
        {
            Sprite real = AssetDatabase.LoadAssetAtPath<Sprite>(DrawBlocks + file + ".png");
            if (real != null) return real;
        }
        return Load("block_" + Key(b));      // (the mockup's art, if a real block is missing)
    }

    private static void AddPaletteBlock(Transform parent, DrawBlock block, Vector2 pos, float size, List<Button> buttons, List<DrawBlock> blocks)
    {
        Image bi = Img(parent, "block_" + Key(block), BlockSprite(block), new Vector2(0f, 1f), pos, new Vector2(size, size));
        bi.preserveAspect = true;
        bi.raycastTarget = true;
        var b = bi.gameObject.AddComponent<Button>();
        b.targetGraphic = bi;
        buttons.Add(b);
        blocks.Add(block);
    }

    private static string Key(DrawBlock b)
    {
        switch (b)
        {
            case DrawBlock.PenUp: return "penUp";
            case DrawBlock.PenDown: return "penDown";
            case DrawBlock.TurnLeft: return "left";
            case DrawBlock.TurnRight: return "right";
            default: return b.ToString().ToLower();
        }
    }

    // ---------------- GOLF ----------------

    private static GameObject GolfScreen(Transform root, MiniGamesMenu menu)
    {
        RectTransform s = Screen(root, "golf", Color.white);
        s.GetComponent<Image>().sprite = Load("field");
        Header(s, menu, "Golf");
        var game = s.gameObject.AddComponent<GolfGame>();

        // Play area: everything above the bottom row
        RectTransform field = Rect("field", s);
        field.anchorMin = Vector2.zero; field.anchorMax = Vector2.one;
        field.offsetMin = new Vector2(20f, 210f); field.offsetMax = new Vector2(-20f, -150f);
        game.field = field;

        game.startCard = Card(field, "startCard", "START", GoC, null);
        game.finishCard = Card(field, "finishCard", "FINISH", Red, Load("flag"));
        game.trailRoot = Rect("trail", field);
        Fill(game.trailRoot, 0f);
        game.trailDot = white;

        Image line = Img(field, "aimLine", Load("aim_dash"), Vector2.zero, Vector2.zero, new Vector2(190f, 16f));
        line.type = Image.Type.Tiled; line.rectTransform.pivot = new Vector2(0f, 0.5f);
        game.aimLine = line.rectTransform;
        Image headImg = Img(field, "aimHead", Load("aim_head"), Vector2.zero, Vector2.zero, new Vector2(60f, 60f));
        game.aimHead = headImg.rectTransform;

        RectTransform bot = Rect("mtiny", field);
        bot.anchorMin = bot.anchorMax = Vector2.zero;
        bot.sizeDelta = new Vector2(170f, 170f);
        game.mtiny = bot;
        game.mtinyPicture = Mtiny(bot, "picture", new Vector2(0.5f, 0.5f), Vector2.zero, 170f).rectTransform;
        game.bubble = Bubble(field, Vector2.zero);

        // Score
        Image chip = Img(s, "tries", chunky, new Vector2(1f, 1f), new Vector2(-200f, -85f), new Vector2(280f, 90f));
        chip.type = Image.Type.Sliced; chip.color = Color.white;
        game.triesText = Txt(chip.transform, "text", "Tries: 0", 42, Ink, title, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(260f, 70f));

        // Bottom row: New hole | timing bar | Aim / Go
        game.newHoleButton = PillButton(s, "newHoleButton", "New hole", Blue, Vector2.zero, new Vector2(195f, 100f), new Vector2(310f, 100f), UIEnhancer.LoadIcon("icon_replay"));

        RectTransform barBox = Rect("timing", s);
        Place(barBox, new Vector2(0.5f, 0f), new Vector2(-120f, 100f), new Vector2(560f, 170f));
        game.barGroup = barBox.gameObject.AddComponent<CanvasGroup>();
        TMP_Text label = Txt(barBox, "label", "How long mTiny drives:", 32, Ink, title, new Vector2(0f, 1f), new Vector2(200f, -18f), new Vector2(400f, 44f));
        label.alignment = TextAlignmentOptions.MidlineLeft; label.fontStyle = FontStyles.Bold;
        label.enableAutoSizing = true; label.fontSizeMin = 22f; label.fontSizeMax = 32f;
        game.secondsText = Txt(barBox, "seconds", "0.0 s", 40, Orange, title, new Vector2(1f, 1f), new Vector2(-70f, -18f), new Vector2(140f, 48f));
        game.secondsText.alignment = TextAlignmentOptions.MidlineRight; game.secondsText.fontStyle = FontStyles.Bold;
        Image track = Img(barBox, "bar", chunky, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(560f, 64f));
        track.type = Image.Type.Sliced; track.color = Color.white;
        track.gameObject.AddComponent<RectMask2D>();
        Image fill = Img(track.transform, "fill", null, Vector2.zero, Vector2.zero, Vector2.zero);
        Fill(fill.rectTransform, 0f);
        fill.color = Yellow; fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
        game.barFill = fill;
        Image zone = Img(track.transform, "zone", null, new Vector2(0f, 0f), Vector2.zero, new Vector2(60f, 0f));
        zone.rectTransform.anchorMax = new Vector2(0f, 1f); zone.rectTransform.pivot = new Vector2(0f, 0.5f);
        zone.rectTransform.offsetMin = new Vector2(zone.rectTransform.offsetMin.x, 0f); zone.rectTransform.offsetMax = new Vector2(zone.rectTransform.offsetMax.x, 0f);
        zone.color = new Color(GoC.r, GoC.g, GoC.b, 0.6f);
        game.barZone = zone.rectTransform;
        Image marker = Img(track.transform, "marker", null, new Vector2(0f, 0f), Vector2.zero, new Vector2(14f, 0f));
        marker.rectTransform.anchorMax = new Vector2(0f, 1f); marker.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        marker.rectTransform.offsetMin = new Vector2(marker.rectTransform.offsetMin.x, -4f); marker.rectTransform.offsetMax = new Vector2(marker.rectTransform.offsetMax.x, 4f);
        marker.color = Ink;
        game.barMarker = marker.rectTransform;
        string[] ticks = { "0 s", "1 s", "2 s", "3 s" };
        for (int i = 0; i < 4; i++)
            Txt(barBox, "tick" + i, ticks[i], 24, Grass, title, new Vector2(0f, 0f), new Vector2(i * 560f / 3f, 14f), new Vector2(80f, 30f));

        Button act = PillButton(s, "actionButton", "Aim!", GoC, new Vector2(1f, 0f), new Vector2(-250f, 100f), new Vector2(420f, 120f), null);
        game.actionButton = act;
        game.actionFace = act.GetComponent<Image>();
        game.actionLabel = act.GetComponentInChildren<TMP_Text>();

        // "You made it!"
        Image cel = Img(s, "celebration", chunky, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(860f, 300f));
        cel.type = Image.Type.Sliced; cel.color = Cream;
        game.celebration = cel.gameObject;
        game.celebrationTitle = Txt(cel.transform, "title", "You made it!", 84, Orange, title, new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(800f, 110f));
        game.celebrationTitle.fontStyle = FontStyles.Bold;
        game.celebrationLine = Txt(cel.transform, "line", "", 36, Ink, body, new Vector2(0.5f, 0.5f), new Vector2(0f, -55f), new Vector2(800f, 60f));
        cel.gameObject.SetActive(false);
        EditorUtility.SetDirty(game);
        return s.gameObject;
    }

    private static RectTransform Card(RectTransform field, string name, string word, Color wordColor, Sprite art)
    {
        Image card = Img(field, name, chunky, Vector2.zero, Vector2.zero, new Vector2(210f, 210f));
        card.type = Image.Type.Sliced; card.color = Color.white;
        if (art != null) Img(card.transform, "art", art, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(200f, 200f));
        TMP_Text t = Txt(card.transform, "word", word, 36, wordColor, title, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(200f, 46f));
        t.fontStyle = FontStyles.Bold;
        return card.rectTransform;
    }

    // ---------------- PIANO ----------------

    private static GameObject PianoScreen(Transform root, MiniGamesMenu menu)
    {
        RectTransform s = Screen(root, "piano", Hex("E9DEFF"));
        Header(s, menu, "Piano");
        var game = s.gameObject.AddComponent<PianoGame>();

        // mTiny on the left with a speech bubble
        RectTransform spot = Rect("mtinySpot", s);
        Place(spot, new Vector2(0f, 0.5f), new Vector2(250f, -80f), new Vector2(330f, 330f));
        game.mtiny = Mtiny(spot, "picture", new Vector2(0.5f, 0.5f), Vector2.zero, 330f).rectTransform;
        Image bub = Img(s, "bubble", chunky, new Vector2(0f, 0.5f), new Vector2(250f, 160f), new Vector2(300f, 96f));
        bub.type = Image.Type.Sliced; bub.color = Color.white;
        game.bubbleText = Txt(bub.transform, "text", "Tap a key!", 40, Ink, title, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(280f, 80f));
        game.bubbleText.enableAutoSizing = true; game.bubbleText.fontSizeMin = 26; game.bubbleText.fontSizeMax = 40;
        RectTransform notes = Rect("notes", s);
        Place(notes, new Vector2(0f, 0.5f), new Vector2(250f, 110f), new Vector2(10f, 10f));
        game.noteRoot = notes;
        game.noteSprite = UIEnhancer.LoadIcon("icon_music");

        // The board: voices on top, keys below; shrinks on narrow screens
        Image board = Img(s, "board", chunky, new Vector2(1f, 0.5f), new Vector2(-740f, -60f), new Vector2(1400f, 760f));
        board.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        board.type = Image.Type.Sliced; board.color = Hex("FFE3C2");
        var fit = board.gameObject.AddComponent<MiniFit>();
        fit.reserveLeft = 470f;
        board.rectTransform.pivot = new Vector2(1f, 0.5f);
        board.rectTransform.anchoredPosition = new Vector2(-40f, -60f);

        string[] voiceNames = { "Cat", "Dog", "Piano", "Silly", "?" };
        Sprite[] voiceArt = {
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Costumes/mask_cat.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Costumes/mask_dog.png"),
            Load("icon_piano"), Load("icon_silly"), Load("icon_question") };
        game.voiceButtons = new Button[5];
        game.voiceRings = new GameObject[5];
        for (int i = 0; i < 5; i++)
        {
            Vector2 p = new Vector2(160f + i * 265f, -110f);
            Image ring = Img(board.transform, "voiceRing" + i, chunky, new Vector2(0f, 1f), p, new Vector2(240f, 170f));
            ring.type = Image.Type.Sliced; ring.color = Purple;
            Image v = Img(board.transform, "voice" + i, chunky, new Vector2(0f, 1f), p, new Vector2(220f, 150f));
            v.type = Image.Type.Sliced; v.color = Color.white; v.raycastTarget = true;
            Image a = Img(v.transform, "art", voiceArt[i], new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(110f, 84f));
            a.preserveAspect = true;
            Txt(v.transform, "name", voiceNames[i], 30, Ink, title, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(200f, 40f)).fontStyle = FontStyles.Bold;
            var b = v.gameObject.AddComponent<Button>();
            b.targetGraphic = v;
            game.voiceButtons[i] = b;
            game.voiceRings[i] = ring.gameObject;
        }

        Color[] letters = { Teal, Red, Purple, GoC, Blue, Pink, Orange };   // F G A B C D E
        game.letterColors = letters;
        var keys = new List<PianoKey>();
        const float kw = 93f, top = -230f;
        for (int i = 0; i < 14; i++)
        {
            Image k = Img(board.transform, "white" + i, chunky, new Vector2(0f, 1f), new Vector2(50f + i * kw + (kw - 6f) / 2f, top - 245f), new Vector2(kw - 6f, 490f));
            k.type = Image.Type.Sliced; k.color = Color.white; k.raycastTarget = true;
            string L = PianoSynth.WhiteLetters[i];
            int ci = "FGABCDE".IndexOf(L, System.StringComparison.Ordinal);
            TMP_Text t = Txt(k.transform, "letter", L, 52, letters[ci], title, new Vector2(0.5f, 0f), new Vector2(0f, 56f), new Vector2(80f, 70f));
            t.fontStyle = FontStyles.Bold;
            var key = k.gameObject.AddComponent<PianoKey>();
            key.semitone = PianoSynth.WhiteSemitones[i];
            key.label = L;
            key.colorIndex = ci;
            key.face = k;
            keys.Add(key);
        }
        foreach (int i in PianoSynth.BlackAfterWhite)
        {
            Image k = Img(board.transform, "black" + i, chunky, new Vector2(0f, 1f), new Vector2(50f + (i + 1) * kw - 3f, top - 145f), new Vector2(62f, 290f));
            k.type = Image.Type.Sliced; k.color = Hex("3A3756"); k.raycastTarget = true;
            var key = k.gameObject.AddComponent<PianoKey>();
            key.semitone = PianoSynth.WhiteSemitones[i] + 1;
            string L = PianoSynth.WhiteLetters[i];
            key.label = L + "#";
            key.colorIndex = "FGABCDE".IndexOf(L, System.StringComparison.Ordinal);
            key.face = k;
            key.upColor = Hex("3A3756");
            key.downColor = Hex("8A86B5");
            keys.Add(key);
        }
        game.keys = keys.ToArray();
        EditorUtility.SetDirty(game);
        return s.gameObject;
    }

    // =========================================================
    // BUILD LIST AND TITLE BUTTON
    // =========================================================

    // Lists the scene (switched on); every other entry stays as it is
    private static void AddToBuildList()
    {
        var list = EditorBuildSettings.scenes.ToList();
        int at = list.FindIndex(e => e.path == ScenePath);
        if (at >= 0) list[at] = new EditorBuildSettingsScene(ScenePath, true);
        else list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // A third title button under Missions and Explore, loading the scene
    // the same way Explore does
    private static void AddTitleButton()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        Transform explore = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(t => t.name == "Explore" && t.parent != null && t.parent.name == "buttons");
        if (explore == null) { Debug.LogWarning("[mTiny] Title buttons not found: Mini Games button not added."); return; }
        Transform group = explore.parent;
        Transform old = group.Find("MiniGames");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        Button exploreButton = explore.GetComponent<Button>();
        var loader = exploreButton.onClick.GetPersistentEventCount() > 0 ? exploreButton.onClick.GetPersistentTarget(0) as LoadingManager : null;

        GameObject mini = Object.Instantiate(explore.gameObject, group);
        mini.name = "MiniGames";
        Button b = mini.GetComponent<Button>();
        while (b.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(b.onClick, 0);
        if (loader != null) UnityEventTools.AddStringPersistentListener(b.onClick, loader.LoadScene, "MiniGames");
        Image face = mini.GetComponent<Image>();
        if (face != null) face.color = Orange;
        Transform icon = mini.transform.Find("Image");
        if (icon != null) icon.GetComponent<Image>().sprite = Load("icon_minigames");
        TMP_Text label = mini.GetComponentInChildren<TMP_Text>();
        if (label != null)
        {
            label.text = "Mini Games";
            label.enableWordWrapping = false;
            label.enableAutoSizing = true;
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = 40f;
        }

        // Three buttons in the same space: a bit shorter each, icons to match
        var rt = (RectTransform)group;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, 570f);
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -190f);
        UIFixSetup.Fit(group, FitToScreen.Mode.Shrink, 20f, 20f, 20f, 24f);       // short screens
        var layout = group.GetComponent<VerticalLayoutGroup>();
        if (layout != null) layout.spacing = 28f;
        foreach (Transform child in group)
        {
            Transform ic = child.Find("Image");
            if (ic != null) ((RectTransform)ic).sizeDelta = new Vector2(126f, 126f);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private static MiniBubble Bubble(Transform parent, Vector2 pos)
    {
        Image img = Img(parent, "bubble", chunky, Vector2.zero, pos, new Vector2(460f, 96f));
        img.type = Image.Type.Sliced; img.color = Color.white;
        var bubble = img.gameObject.AddComponent<MiniBubble>();
        bubble.group = img.gameObject.AddComponent<CanvasGroup>();
        bubble.group.alpha = 0f;
        bubble.group.blocksRaycasts = false;
        bubble.text = Txt(img.transform, "text", "", 40, Ink, title, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(440f, 80f));
        bubble.text.fontStyle = FontStyles.Bold;
        bubble.text.enableAutoSizing = true; bubble.text.fontSizeMin = 24; bubble.text.fontSizeMax = 40;
        return bubble;
    }

    private static Button CircleButton(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, float size, Sprite icon)
    {
        Image img = Img(parent, name, chunkyCircle, anchor, pos, new Vector2(size, size));
        img.color = color; img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        if (icon != null) Img(img.transform, "icon", icon, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(size * 0.53f, size * 0.53f));
        return b;
    }

    private static Button PillButton(Transform parent, string name, string text, Color color, Vector2 anchor, Vector2 pos, Vector2 size, Sprite icon)
    {
        Image img = Img(parent, name, chunky, anchor, pos, size);
        img.type = Image.Type.Sliced; img.color = color; img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        float left = 20f;
        if (icon != null)
        {
            float isz = Mathf.Min(size.y * 0.55f, 60f);
            bool alone = string.IsNullOrEmpty(text);
            Img(img.transform, "icon", icon, new Vector2(alone ? 0.5f : 0f, 0.5f), new Vector2(alone ? 0f : 22f + isz / 2f, 4f), new Vector2(isz, isz));
            left = 34f + isz;
        }
        if (!string.IsNullOrEmpty(text))
        {
            float w = size.x - left - 18f;
            TMP_Text t = Txt(img.transform, "label", text, 46, Color.white, title, new Vector2(0f, 0.5f), new Vector2(left + w / 2f, 5f), new Vector2(w, size.y - 20f));
            t.fontStyle = FontStyles.Bold;
            t.enableAutoSizing = true; t.fontSizeMin = 26; t.fontSizeMax = 48;
        }
        return b;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Fill(RectTransform r, float inset)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(inset, inset); r.offsetMax = new Vector2(-inset, -inset);
    }

    private static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }

    private static Image Img(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        RectTransform r = Rect(name, parent);
        Place(r, anchor, pos, size);
        var i = r.gameObject.AddComponent<Image>();
        i.sprite = sprite;
        i.raycastTarget = false;
        return i;
    }

    private static TMP_Text Txt(Transform parent, string name, string text, float size, Color color, TMP_FontAsset font,
        Vector2 anchor, Vector2 pos, Vector2 box)
    {
        RectTransform r = Rect(name, parent);
        Place(r, anchor, pos, box);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = RedesignSetup.TextColor(color);
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = false;
        t.raycastTarget = false;
        return t;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }
}
