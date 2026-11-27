#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Wickfall.Menu;

/// <summary>
/// Menu: Wickfall > Build Main Menu Scene
/// Imports the sprites with pixel-art settings, then builds Assets/Scenes/MainMenu.unity
/// from Data/menu_layout.json (edit the JSON and rebuild to move things around).
/// Also creates an empty Assets/Scenes/Game.unity (only if missing) and adds both to Build Settings.
/// </summary>
public static class WickfallMainMenuBuilder
{
    // ------------------------------------------------------------------ layout data (menu_layout.json)
    [Serializable]
    class GridData
    {
        public string wallSprite;
        public string[] floorSprites;
        public int cols, wallW, wallH, wallRows, floorW, floorH, floorRows;
        public float dim;
    }

    [Serializable]
    class UiData
    {
        public string logoSprite;
        public float logoTop, logoScale;
        public float panelTop, panelW, panelH, padTop, btnW, btnH, btnGap;
        public string cursorSprite;
        public float cursorX;
        public string[] labels;
    }

    [Serializable]
    class ItemData
    {
        public string id, sprite;
        public float x, y, scale, alpha, glowDy, glowSize, glowAlpha;
        public bool flipX, pivotTop;
        public string[] frames;
    }

    [Serializable]
    class LayoutData
    {
        public float referenceWidth, referenceHeight;
        public GridData grid;
        public UiData ui;
        public ItemData[] items;
    }

    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    const string GameScenePath = "Assets/Scenes/Game.unity";

    static string root;
    static Font font;

    // ------------------------------------------------------------------ entry point
    [MenuItem("Wickfall/Build Main Menu Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        root = FindRoot();
        TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(root + "/Data/menu_layout.json");
        if (json == null)
        {
            Debug.LogError("Wickfall: cannot find " + root + "/Data/menu_layout.json");
            return;
        }
        LayoutData L = JsonUtility.FromJson<LayoutData>(json.text);

        ConfigureSprites();
        font = LoadFont();

        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

        // 1) placeholder Game scene (never overwrites yours)
        if (!File.Exists(GameScenePath))
        {
            var game = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(game, GameScenePath);
        }

        // 2) the menu scene
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        SetupCamera();
        GameObject canvasGO = BuildCanvas(L);
        CreateEventSystem();
        EditorSceneManager.SaveScene(scene, MenuScenePath);

        // 3) build settings: MainMenu first, Game second
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(s => s.path == MenuScenePath || s.path == GameScenePath);
        list.Insert(0, new EditorBuildSettingsScene(MenuScenePath, true));
        list.Insert(1, new EditorBuildSettingsScene(GameScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();

        Selection.activeGameObject = canvasGO;
        AssetDatabase.SaveAssets();
        Debug.Log("Wickfall: MainMenu scene built -> " + MenuScenePath + " (press Play).");
    }

    // ------------------------------------------------------------------ project helpers
    static string FindRoot()
    {
        foreach (string guid in AssetDatabase.FindAssets("WickfallMainMenuBuilder t:MonoScript"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (p.EndsWith("WickfallMainMenuBuilder.cs"))
                return Path.GetDirectoryName(Path.GetDirectoryName(p)).Replace('\\', '/');
        }
        return "Assets/WickfallMainMenu";
    }

    static void ConfigureSprites()
    {
        string dir = root + "/Sprites";
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;

            string name = Path.GetFileNameWithoutExtension(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            bool smooth = name == "vignette" || name == "glow_soft";
            imp.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point;
            if (name == "menu_panel") imp.spriteBorder = new Vector4(14, 14, 14, 14);
            if (name.StartsWith("btn_")) imp.spriteBorder = new Vector4(12, 12, 12, 12);
            imp.SaveAndReimport();
        }
    }

    static Sprite LoadSprite(string name)
    {
        string path = root + "/Sprites/" + name + ".png";
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogError("Wickfall: sprite not found: " + path);
        return s;
    }

    static Font LoadFont()
    {
        // 1) your own pixel font: drop a .ttf/.otf in WickfallMainMenu/Fonts
        string fontDir = root + "/Fonts";
        if (AssetDatabase.IsValidFolder(fontDir))
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Font", new[] { fontDir }))
            {
                Font f = AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(guid));
                if (f != null) return f;
            }
        }
        // 2) Unity built-in fallback (name depends on the Unity version)
        Font builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (builtin == null) builtin = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return builtin;
    }

    static void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
        }
        GameObject light = GameObject.Find("Directional Light");
        if (light != null) UnityEngine.Object.DestroyImmediate(light);
    }

    static void CreateEventSystem()
    {
        var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        var module = es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        module.AssignDefaultActions();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    // ------------------------------------------------------------------ UI helpers
    static RectTransform NewLayer(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    static Image NewImage(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    static Image NewFullImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static Text NewText(string name, Transform parent, string content, int size, Color color, FontStyle style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = font;
        t.text = content;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0.04f, 0.03f, 0.02f, 1f);
        outline.effectDistance = new Vector2(1f, -1f);
        return t;
    }

    static void PlaceText(Text t, Vector2 pos, Vector2 size)
    {
        var rt = t.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static Button NewMenuButton(Transform parent, string label, Vector2 pos, UiData u)
    {
        Sprite normal = LoadSprite("btn_normal");
        Sprite high = LoadSprite("btn_highlighted");
        Sprite pressed = LoadSprite("btn_pressed");

        Image img = NewImage("Btn_" + label, parent, normal, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, new Vector2(u.btnW, u.btnH));
        img.type = Image.Type.Sliced;
        img.raycastTarget = true;

        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.SpriteSwap;
        var ss = new SpriteState();
        ss.highlightedSprite = high;
        ss.selectedSprite = high;
        ss.pressedSprite = pressed;
        ss.disabledSprite = pressed;
        btn.spriteState = ss;

        Text text = NewText("Label", img.transform, label, 18, new Color(0.84f, 0.80f, 0.70f, 1f), FontStyle.Bold);
        var trt = text.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        var fb = img.gameObject.AddComponent<MenuButtonFeedback>();
        fb.label = text;
        return btn;
    }

    static Image NewPanel(string name, Transform parent, UiData u)
    {
        Image panel = NewImage(name, parent, LoadSprite("menu_panel"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -u.panelTop), new Vector2(u.panelW, u.panelH));
        panel.type = Image.Type.Sliced;
        return panel;
    }

    // ------------------------------------------------------------------ canvas
    static GameObject BuildCanvas(LayoutData L)
    {
        var canvasGO = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(L.referenceWidth, L.referenceHeight);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100;

        Transform c = canvasGO.transform;
        RectTransform background = NewLayer("Background", c);
        RectTransform decor = NewLayer("Decor", c);
        NewFullImage("Dim", c, null, new Color(0f, 0f, 0f, L.grid.dim));
        RectTransform glows = NewLayer("Glows", c);
        NewFullImage("Vignette", c, LoadSprite("vignette"), Color.white);
        RectTransform ui = NewLayer("UI", c);

        BuildBackground(background, L.grid);
        BuildDecor(decor, glows, L.items);
        BuildMenu(ui, L);
        return canvasGO;
    }

    static void BuildBackground(Transform parent, GridData g)
    {
        Sprite wall = LoadSprite(g.wallSprite);
        var floors = new List<Sprite>();
        foreach (string n in g.floorSprites) floors.Add(LoadSprite(n));

        Vector2 anchor = new Vector2(0.5f, 1f);
        Vector2 pivot = new Vector2(0f, 1f);
        float x0 = -g.cols * g.wallW / 2f;
        float floorTop = g.wallRows * g.wallH;

        for (int c = 0; c < g.cols; c++)
        {
            float x = x0 + c * g.wallW;
            for (int r = 0; r < g.wallRows; r++)
                NewImage("wall_" + c + "_" + r, parent, wall, anchor, pivot, new Vector2(x, -(r * g.wallH)), new Vector2(g.wallW, g.wallH));
            for (int r = 0; r < g.floorRows; r++)
                NewImage("floor_" + c + "_" + r, parent, floors[(c + r) % floors.Count], anchor, pivot,
                    new Vector2(x, -(floorTop + r * g.floorH)), new Vector2(g.floorW, g.floorH));
        }
    }

    static void BuildDecor(Transform decor, Transform glows, ItemData[] items)
    {
        Sprite glowSprite = LoadSprite("glow_soft");
        Vector2 anchor = new Vector2(0.5f, 1f);

        foreach (ItemData it in items)
        {
            Sprite s = LoadSprite(it.sprite);
            if (s == null) continue;
            float scale = it.scale > 0f ? it.scale : 1f;
            Vector2 pivot = it.pivotTop ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);

            Image img = NewImage(it.id, decor, s, anchor, pivot, new Vector2(it.x, -it.y), s.rect.size * scale);
            if (it.alpha > 0f) img.color = new Color(1f, 1f, 1f, it.alpha);
            if (it.flipX) img.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            Image glowImg = null;
            if (it.glowSize > 0f)
            {
                glowImg = NewImage(it.id + "_glow", glows, glowSprite, anchor, new Vector2(0.5f, 0.5f),
                    new Vector2(it.x, -(it.y + it.glowDy)), new Vector2(it.glowSize, it.glowSize));
                glowImg.color = new Color(1f, 1f, 1f, it.glowAlpha);
            }

            bool hasFrames = it.frames != null && it.frames.Length > 1;
            if (hasFrames || glowImg != null)
            {
                var fl = img.gameObject.AddComponent<SpriteFlicker>();
                fl.pixelScale = scale;
                fl.glow = glowImg;
                fl.glowBaseAlpha = it.glowAlpha;
                if (hasFrames)
                {
                    var frames = new List<Sprite>();
                    foreach (string n in it.frames) frames.Add(LoadSprite(n));
                    fl.frames = frames.ToArray();
                }
            }
        }
    }

    // ------------------------------------------------------------------ menu (logo, panels, buttons)
    static void BuildMenu(Transform ui, LayoutData L)
    {
        UiData u = L.ui;
        var controller = ui.gameObject.AddComponent<MainMenuController>();

        // Logo
        Sprite logo = LoadSprite(u.logoSprite);
        NewImage("Logo", ui, logo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -u.logoTop), logo.rect.size * u.logoScale);

        // ---- main panel
        Image panel = NewPanel("MainPanel", ui, u);
        controller.mainPanel = panel.gameObject;

        var buttons = new List<Button>();
        for (int i = 0; i < u.labels.Length; i++)
        {
            Button b = NewMenuButton(panel.transform, u.labels[i], new Vector2(0f, -(u.padTop + i * (u.btnH + u.btnGap))), u);
            buttons.Add(b);
            switch (u.labels[i])
            {
                case "Play": controller.playButton = b; break;
                case "Continue": controller.continueButton = b; break;
                case "Options": controller.optionsButton = b; break;
                case "Exit": controller.exitButton = b; break;
            }
        }

        Sprite cursorSprite = LoadSprite(u.cursorSprite);
        Image cursor = NewImage("CandleCursor", panel.transform, cursorSprite, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f),
            new Vector2(u.cursorX, -(u.padTop + u.btnH) + 4f), cursorSprite.rect.size);
        controller.candleCursor = cursor.rectTransform;

        // ---- options panel (hidden at start)
        Image opt = NewPanel("OptionsPanel", ui, u);
        controller.optionsPanel = opt.gameObject;

        Text title = NewText("Title", opt.transform, "Options", 22, new Color(0.84f, 0.80f, 0.70f, 1f), FontStyle.Bold);
        PlaceText(title, new Vector2(0f, -38f), new Vector2(u.panelW, 30f));
        Text vol = NewText("VolumeLabel", opt.transform, "Volume", 16, new Color(0.84f, 0.80f, 0.70f, 1f), FontStyle.Normal);
        PlaceText(vol, new Vector2(0f, -92f), new Vector2(u.panelW, 24f));

        var res = new DefaultControls.Resources();
        res.standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        res.background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        res.knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        GameObject sliderGO = DefaultControls.CreateSlider(res);
        sliderGO.name = "VolumeSlider";
        sliderGO.transform.SetParent(opt.transform, false);
        var srt = (RectTransform)sliderGO.transform;
        srt.anchorMin = new Vector2(0.5f, 1f);
        srt.anchorMax = new Vector2(0.5f, 1f);
        srt.pivot = new Vector2(0.5f, 0.5f);
        srt.anchoredPosition = new Vector2(0f, -124f);
        srt.sizeDelta = new Vector2(170f, 18f);
        var slider = sliderGO.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        sliderGO.transform.Find("Background").GetComponent<Image>().color = new Color(0.20f, 0.17f, 0.14f, 1f);
        slider.fillRect.GetComponent<Image>().color = new Color(1f, 0.67f, 0.27f, 1f);
        slider.handleRect.GetComponent<Image>().color = new Color(0.84f, 0.80f, 0.70f, 1f);
        controller.volumeSlider = slider;

        Button back = NewMenuButton(opt.transform, "Back", new Vector2(0f, -(u.panelH - u.padTop - u.btnH)), u);
        controller.backButton = back;

        sliderGO.AddComponent<MenuCancelRelay>().menu = controller;
        back.gameObject.AddComponent<MenuCancelRelay>().menu = controller;

        // ---- fade overlay (alpha 0 in the editor, the controller fades in at runtime)
        Image fade = NewFullImage("Fade", ui.parent, null, new Color(0f, 0f, 0f, 0f));
        controller.fade = fade;

        opt.gameObject.SetActive(false);
    }
}
#endif
