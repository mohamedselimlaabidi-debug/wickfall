#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Wickfall.Gameplay;
using Wickfall.Menu;

/// <summary>
/// Menus:
///   Wickfall > Build Game Scene (Part 2)    builds Assets/Scenes/Game.unity from Data/level_01.txt
///   Wickfall > Verify Game Scene (Part 2)   checks the OPEN Game scene and prints a report
///
/// v2 changes (see README_FIXED.md):
///  - every Tilemap/Sprite renderer gets an explicit, pipeline-independent unlit material
///  - hard pre-checks (sprites exist and are imported as Sprites) before anything is built
///  - post-build verification report (tile counts, null sprites, materials, camera view)
///  - the existing Game.unity is copied to <project>/WickfallBackups before being replaced
/// No gameplay code here: player, enemies, wax and UI belong to later parts.
/// </summary>
public static class WickfallGameBuilder
{
    const float PixelsPerUnit = 76f;                       // 1 tile (76 px) = 1 Unity unit
    const string GameScenePath = "Assets/Scenes/Game.unity";
    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";

    const int OrderFloor = 0, OrderWalls = 10, OrderWindows = 11, OrderTorches = 12, OrderCobwebs = 13,
              OrderBrazier = 15, OrderObstacles = 20, OrderGlow = 25;

    static readonly string[] FloorTiles =
    {
        "floor_stone_a", "floor_stone_b", "floor_stone_shadow", "floor_dirt_a", "floor_dirt_b", "floor_dirt_shadow"
    };
    static readonly string[] ObstacleTiles =
    {
        "obstacle_pillar", "obstacle_crate_large", "obstacle_crate_small", "obstacle_rubble"
    };
    static readonly string[] DecorSprites =
    {
        "Decor/light_torch_01", "Decor/light_torch_02", "Decor/light_torch_03", "Decor/glow_soft",
        "Decor/wall_window", "Decor/cobweb", "Decor/brazier_lit"
    };

    static string root;
    static string[] map;      // map[0] = top row of the level
    static int W, H;
    static Material unlit;

    // ================================================================== BUILD
    static bool silent;

    [MenuItem("Wickfall/Build Game Scene (Part 2)")]
    public static void Build() { BuildScene(false); }

    /// <summary>Used by WickfallBootstrap: no dialogs. Returns true on success.</summary>
    public static bool BuildSilently() { return BuildScene(true); }

    static bool BuildScene(bool isSilent)
    {
        silent = isSilent;
        root = FindRoot();
        if (!LoadLevel()) return false;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        if (!ConfirmOverwriteAndBackup()) return false;

        // ---- assets first, with hard checks (nothing is built on top of a broken asset)
        AssetDatabase.Refresh();
        ConfigureSprites();
        string problem = CheckSprites();
        if (problem != null)
        {
            Debug.LogError("Wickfall: build aborted.\n" + problem);
            if (!silent) EditorUtility.DisplayDialog("Wickfall - build aborted", problem, "OK");
            return false;
        }

        unlit = GetUnlitMaterial();
        if (unlit == null)
        {
            const string msg = "Could not create the unlit sprite material (shader 'Sprites/Default' not found).";
            Debug.LogError("Wickfall: " + msg);
            if (!silent) EditorUtility.DisplayDialog("Wickfall - build aborted", msg, "OK");
            return false;
        }

        Dictionary<string, TileBase> tiles = CreateTiles();

        // ---- scene
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        GameObject dirLight = GameObject.Find("Directional Light");
        if (dirLight != null) UnityEngine.Object.DestroyImmediate(dirLight);

        // gameplay prefabs (created inside the fresh scene so nothing leaks into another scene)
        WickfallPrefabBuilder.Set prefabs = WickfallPrefabBuilder.Create(root, unlit);

        var gridGO = new GameObject("Grid", typeof(Grid));
        gridGO.GetComponent<Grid>().cellSize = Vector3.one;

        Tilemap floor = NewTilemap("Floor", gridGO.transform, OrderFloor, new Color(0.72f, 0.68f, 0.78f), false);
        Tilemap walls = NewTilemap("Walls", gridGO.transform, OrderWalls, new Color(0.85f, 0.82f, 0.90f), true);
        Tilemap obstacles = NewTilemap("Obstacles", gridGO.transform, OrderObstacles, Color.white, true);

        Vector2 spawn = Vector2.zero, brazier = Vector2.zero;
        bool hasSpawn = false, hasBrazier = false;
        var checkpoints = new List<Vector2>();
        var thralls = new List<Vector2>();
        var guardians = new List<Vector2>();
        var shards = new List<Vector2>();

        for (int row = 0; row < H; row++)
        {
            for (int col = 0; col < W; col++)
            {
                char c = Cell(col, row);
                if (c == ' ') continue;                              // void
                var pos = new Vector3Int(col, H - 1 - row, 0);

                if (c == '#') { walls.SetTile(pos, tiles["wall_brick"]); continue; }

                bool dirt = c == ',';
                bool shadow = Cell(col, row - 1) == '#';
                string floorName;
                if (shadow) floorName = dirt ? "floor_dirt_shadow" : "floor_stone_shadow";
                else
                {
                    bool alt = (col * 7 + row * 13) % 3 == 0;
                    floorName = (dirt ? "floor_dirt_" : "floor_stone_") + (alt ? "b" : "a");
                }
                floor.SetTile(pos, tiles[floorName]);

                switch (c)
                {
                    case 'p': obstacles.SetTile(pos, tiles["obstacle_pillar"]); break;
                    case 'c': obstacles.SetTile(pos, tiles["obstacle_crate_large"]); break;
                    case 'k': obstacles.SetTile(pos, tiles["obstacle_crate_small"]); break;
                    case 'r': obstacles.SetTile(pos, tiles["obstacle_rubble"]); break;
                    case 'S': spawn = CellCenter(col, row); hasSpawn = true; break;
                    case 'B': brazier = CellCenter(col, row); hasBrazier = true; break;
                    case 'C': checkpoints.Add(CellCenter(col, row)); break;
                    case 'e': thralls.Add(CellCenter(col, row)); break;
                    case 'g': guardians.Add(CellCenter(col, row)); break;
                    case 'w': shards.Add(CellCenter(col, row)); break;
                }
            }
        }
        foreach (Tilemap tm in new[] { floor, walls, obstacles })
        {
            tm.CompressBounds();
            tm.RefreshAllTiles();
            EditorUtility.SetDirty(tm);
        }

        // ---- decor (visual only; torches are real light sources)
        var decor = new GameObject("Decor").transform;
        Transform torchesT = NewChild("Torches", decor);
        Transform windowsT = NewChild("Windows", decor);
        Transform cobwebsT = NewChild("Cobwebs", decor);

        Sprite windowSprite = LoadSprite("Decor/wall_window");
        Sprite webSprite = LoadSprite("Decor/cobweb");

        for (int row = 0; row < H; row++)
        {
            for (int col = 0; col < W; col++)
            {
                char c = Cell(col, row);
                Vector2 center = CellCenter(col, row);

                if (c == '#' && IsOpen(Cell(col, row + 1)))
                {
                    if (col % 5 == 2)
                    {
                        GameObject t = Instance(prefabs.torch, torchesT, center);
                        t.name = "Torch";
                    }
                    else if (col % 11 == 5)
                    {
                        NewSprite("Window", windowsT, windowSprite, center, OrderWindows);
                    }
                }

                if (c == '.' && Cell(col, row - 1) == '#')
                {
                    bool left = Cell(col - 1, row) == '#';
                    bool right = Cell(col + 1, row) == '#';
                    if (left || right)
                    {
                        Vector2 p = center + new Vector2(left ? 0.05f : -0.05f, 0.1f);
                        GameObject web = NewSprite("Cobweb", cobwebsT, webSprite, p, OrderCobwebs);
                        var sr = web.GetComponent<SpriteRenderer>();
                        sr.flipX = right && !left;
                        sr.color = new Color(1f, 1f, 1f, 0.55f);
                    }
                }
            }
        }

        // ---- markers
        var markers = new GameObject("Markers").transform;
        var spawnGO = new GameObject("PlayerSpawn");
        spawnGO.transform.SetParent(markers, false);
        if (hasSpawn) spawnGO.transform.position = spawn;
        else Debug.LogWarning("Wickfall: no 'S' (player spawn) in level_01.txt");
        TrySetIcon(spawnGO, "sv_label_3");

        // ---- gameplay objects
        var gameplay = new GameObject("Gameplay").transform;
        Transform braziersT = NewChild("Braziers", gameplay);
        Transform enemiesT = NewChild("Enemies", gameplay);
        Transform pickupsT = NewChild("WaxPickups", gameplay);

        foreach (Vector2 p in checkpoints)
        {
            GameObject b = Instance(prefabs.brazier, braziersT, p + new Vector2(0f, -0.1f));
            b.name = "Brazier_Checkpoint";
            var bz = b.GetComponent<Brazier>(); bz.id = "checkpoint"; bz.isGoal = false;
            EditorUtility.SetDirty(bz);
        }
        if (hasBrazier)
        {
            GameObject b = Instance(prefabs.brazier, braziersT, brazier + new Vector2(0f, -0.1f));
            b.name = "Brazier_Goal";
            var bz = b.GetComponent<Brazier>(); bz.id = "goal"; bz.isGoal = true;
            EditorUtility.SetDirty(bz);
        }
        else Debug.LogWarning("Wickfall: no 'B' (final brazier) in level_01.txt");

        foreach (Vector2 p in thralls) Instance(prefabs.thrall, enemiesT, p + new Vector2(0f, -0.4f)).name = "ShadowThrall";
        foreach (Vector2 p in guardians) Instance(prefabs.guardian, enemiesT, p + new Vector2(0f, -0.4f)).name = "MeltingGuardian";
        foreach (Vector2 p in shards) Instance(prefabs.shard, pickupsT, p).name = "WaxShard";

        GameObject playerGO = Instance(prefabs.player, gameplay, (hasSpawn ? spawn : new Vector2(W * 0.5f, H * 0.5f)) + new Vector2(0f, -0.4f));
        playerGO.name = "Player";

        // ---- systems
        var systems = new GameObject("Systems").transform;

        var gmGO = new GameObject("GameManager");
        gmGO.transform.SetParent(systems, false);
        gmGO.AddComponent<GameManager>();

        var audio = gmGO.AddComponent<GameAudio>();
        audio.swing = LoadClip("swing"); audio.hit = LoadClip("hit"); audio.hurt = LoadClip("hurt");
        audio.pickup = LoadClip("pickup"); audio.brazier = LoadClip("brazier"); audio.enemyDie = LoadClip("enemy_die");
        audio.victory = LoadClip("victory"); audio.gameOver = LoadClip("game_over");

        var ui = gmGO.AddComponent<GameUI>();
        ui.font = FindMenuFont();
        ui.panelSprite = FindMenuSprite("menu_panel");
        ui.buttonNormal = FindMenuSprite("btn_normal");
        ui.buttonHighlighted = FindMenuSprite("btn_highlighted");
        ui.buttonPressed = FindMenuSprite("btn_pressed");

        var darkGO = new GameObject("Darkness");
        darkGO.transform.SetParent(systems, false);
        var dark = darkGO.AddComponent<DarknessOverlay>();
        dark.material = unlit;

        CreateEventSystem(systems);

        // ---- camera (static; follow script comes with the player)
        Camera cam = Camera.main;
        Vector2 camPos = hasSpawn ? spawn : new Vector2(W * 0.5f, H * 0.5f);
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.015f, 0.03f);
            cam.transform.position = new Vector3(camPos.x, camPos.y, -10f);

            var follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = playerGO.transform;
            follow.boundsMin = Vector2.zero;
            follow.boundsMax = new Vector2(W, H);
        }

        // ---- verify BEFORE saving, then save
        string report;
        bool ok = Verify(out report);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, GameScenePath);
        AddToBuildSettings();
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = gridGO;

        SceneView sv = SceneView.lastActiveSceneView;
        if (sv != null)
        {
            sv.in2DMode = true;
            sv.LookAt(new Vector3(camPos.x, camPos.y, 0f), Quaternion.identity, 9f);
        }

        if (ok) Debug.Log("Wickfall: Game scene built -> " + GameScenePath + "\n" + report);
        else Debug.LogError("Wickfall: Game scene built but verification FAILED. Send me this report:\n" + report);
        if (!silent) EditorUtility.DisplayDialog(ok ? "Wickfall - Game scene built" : "Wickfall - verification FAILED", report, "OK");
        return ok;
    }

    // ================================================================== VERIFY
    [MenuItem("Wickfall/Verify Game Scene (Part 2)")]
    public static void VerifyMenu()
    {
        root = FindRoot();
        if (!LoadLevel()) return;
        string report;
        bool ok = Verify(out report);
        if (ok) Debug.Log("Wickfall verify: OK\n" + report); else Debug.LogError("Wickfall verify: FAILED\n" + report);
        EditorUtility.DisplayDialog(ok ? "Wickfall - verify OK" : "Wickfall - verify FAILED", report, "OK");
    }

    /// <summary>Checks the currently open scene against level_01.txt. Returns false if something is wrong.</summary>
    static bool Verify(out string report)
    {
        var sb = new StringBuilder();
        bool ok = true;

        int expFloor = 0, expWall = 0, expObs = 0;
        for (int r = 0; r < H; r++)
            for (int c = 0; c < W; c++)
            {
                char ch = Cell(c, r);
                if (ch == ' ') continue;
                if (ch == '#') expWall++;
                else
                {
                    expFloor++;
                    if (ch == 'p' || ch == 'c' || ch == 'k' || ch == 'r') expObs++;
                }
            }

        RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
        sb.AppendLine("Render pipeline: " + (rp != null ? rp.name : "Built-in"));

        GameObject grid = GameObject.Find("Grid");
        if (grid == null) { report = "No 'Grid' in the open scene. Open Assets/Scenes/Game.unity first."; return false; }

        Camera cam = Camera.main;
        Rect view = new Rect(0, 0, 0, 0);
        if (cam == null) { sb.AppendLine("ERROR: no Main Camera"); ok = false; }
        else
        {
            float h = cam.orthographicSize * 2f, w = h * (16f / 9f);
            view = new Rect(cam.transform.position.x - w / 2f, cam.transform.position.y - h / 2f, w, h);
            sb.AppendLine("Camera: orthographic=" + cam.orthographic + " size=" + cam.orthographicSize + " pos=" + cam.transform.position);
            if (!cam.orthographic) { sb.AppendLine("ERROR: camera is not orthographic"); ok = false; }
        }

        string[] names = { "Floor", "Walls", "Obstacles" };
        int[] expected = { expFloor, expWall, expObs };
        for (int i = 0; i < names.Length; i++)
        {
            Transform t = grid.transform.Find(names[i]);
            Tilemap tm = t != null ? t.GetComponent<Tilemap>() : null;
            TilemapRenderer tr = t != null ? t.GetComponent<TilemapRenderer>() : null;
            if (tm == null || tr == null) { sb.AppendLine("ERROR: Grid/" + names[i] + " missing Tilemap or TilemapRenderer"); ok = false; continue; }

            int used = tm.GetUsedTilesCount();
            int nullSprite = 0, inView = 0;
            foreach (Vector3Int p in tm.cellBounds.allPositionsWithin)
            {
                if (!tm.HasTile(p)) continue;
                if (tm.GetSprite(p) == null) nullSprite++;
                if (view.width > 0 && view.Contains(new Vector2(p.x + 0.5f, p.y + 0.5f))) inView++;
            }
            Material m = tr.sharedMaterial;
            string matInfo = m == null ? "NONE" : m.name + " (" + (m.shader != null ? m.shader.name : "no shader") + ")";
            sb.AppendLine(names[i] + ": tiles=" + used + " (expected " + expected[i] + "), null sprites=" + nullSprite +
                          ", in camera view=" + inView + ", order=" + tr.sortingOrder + ", enabled=" + tr.enabled + ", material=" + matInfo);

            if (used != expected[i]) { sb.AppendLine("  ERROR: tile count differs from level_01.txt"); ok = false; }
            if (nullSprite > 0) { sb.AppendLine("  ERROR: tiles without sprite"); ok = false; }
            if (m == null || m.shader == null || !m.shader.isSupported) { sb.AppendLine("  ERROR: bad material"); ok = false; }
            if (names[i] == "Floor" && view.width > 0 && inView == 0) { sb.AppendLine("  ERROR: no floor tile inside the camera view"); ok = false; }

            if (names[i] != "Floor")
            {
                bool hasCol = t.GetComponent<TilemapCollider2D>() != null && t.GetComponent<CompositeCollider2D>() != null;
                sb.AppendLine("  colliders (Tilemap+Composite): " + hasCol);
                if (!hasCol) ok = false;
            }
        }

        // ---- gameplay objects
        int expEnemies = 0, expShards = 0, expBraziers = 0;
        for (int r = 0; r < H; r++)
            for (int c = 0; c < W; c++)
            {
                char ch = Cell(c, r);
                if (ch == 'e' || ch == 'g') expEnemies++;
                else if (ch == 'w') expShards++;
                else if (ch == 'C' || ch == 'B') expBraziers++;
            }

        ok &= CheckCount<PlayerWax>("Player", 1, sb);
        ok &= CheckCount<GameManager>("GameManager", 1, sb);
        ok &= CheckCount<DarknessOverlay>("DarknessOverlay", 1, sb);
        ok &= CheckCount<Brazier>("Braziers", expBraziers, sb);
        ok &= CheckCount<EnemyHealth>("Enemies", expEnemies, sb);
        ok &= CheckCount<WaxPickup>("Wax pickups", expShards, sb);
        sb.AppendLine("Light sources (torches, braziers, shards, player): " + UnityEngine.Object.FindObjectsByType<FlameLight>(FindObjectsSortMode.None).Length);
        CameraFollow follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (follow == null || follow.target == null) { sb.AppendLine("ERROR: camera has no CameraFollow target"); ok = false; }

        sb.AppendLine(ok ? "RESULT: OK" : "RESULT: PROBLEMS FOUND (see ERROR lines)");
        report = sb.ToString();
        return ok;
    }

    static bool CheckCount<T>(string label, int expected, StringBuilder sb) where T : UnityEngine.Object
    {
        int n = UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None).Length;
        sb.AppendLine(label + ": " + n + " (expected " + expected + ")");
        if (n != expected) { sb.AppendLine("  ERROR: count mismatch"); return false; }
        return true;
    }

    // ================================================================== level
    static bool LoadLevel()
    {
        var levelFile = AssetDatabase.LoadAssetAtPath<TextAsset>(root + "/Data/level_01.txt");
        if (levelFile == null)
        {
            Debug.LogError("Wickfall: level file not found: " + root + "/Data/level_01.txt");
            return false;
        }
        var lines = new List<string>();
        foreach (string raw in levelFile.text.Split('\n'))
        {
            string l = raw.TrimEnd('\r');
            if (l.Length > 0) lines.Add(l);
        }
        H = lines.Count;
        W = 0;
        foreach (string l in lines) if (l.Length > W) W = l.Length;
        map = lines.ToArray();
        return H > 0;
    }

    static char Cell(int col, int row)
    {
        if (row < 0 || row >= H || col < 0 || col >= map[row].Length) return '#';
        return map[row][col];
    }

    static bool IsOpen(char c) { return c != '#' && c != ' '; }
    static Vector2 CellCenter(int col, int row) { return new Vector2(col + 0.5f, H - 1 - row + 0.5f); }

    // ================================================================== scene helpers
    static Tilemap NewTilemap(string name, Transform parent, int order, Color tint, bool solid)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(parent, false);
        var tm = go.GetComponent<Tilemap>();
        tm.color = tint;

        var tr = go.GetComponent<TilemapRenderer>();
        tr.sortingLayerName = "Default";
        tr.sortingOrder = order;
        tr.sharedMaterial = unlit;                      // explicit, does not depend on any pipeline default

        if (solid)
        {
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            var col = go.AddComponent<TilemapCollider2D>();
            var comp = go.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            col.compositeOperation = Collider2D.CompositeOperation.Merge;
        }
        return tm;
    }

    static GameObject Instance(GameObject prefab, Transform parent, Vector2 pos)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        return go;
    }

    static AudioClip LoadClip(string name)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(root + "/Audio/" + name + ".wav");
    }

    static Sprite FindMenuSprite(string name)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Sprite"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<Sprite>(p);
        }
        return null;
    }

    static Font FindMenuFont()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Font"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (p.Contains("WickfallMainMenu/Fonts")) { Font f = AssetDatabase.LoadAssetAtPath<Font>(p); if (f != null) return f; }
        }
        return null;     // GameUI falls back to the built-in font
    }

    static void CreateEventSystem(Transform parent)
    {
        var go = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
        go.transform.SetParent(parent, false);
#if ENABLE_INPUT_SYSTEM
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        go.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
    }

    static Transform NewChild(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static GameObject NewSprite(string name, Transform parent, Sprite sprite, Vector2 pos, int order)
    {
        var go = new GameObject(name, typeof(SpriteRenderer));
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        sr.sharedMaterial = unlit;
        return go;
    }

    static void NewGlow(string name, Transform parent, Sprite glow, Vector2 pos, float sizeInUnits, Color color)
    {
        GameObject go = NewSprite(name, parent, glow, pos, OrderGlow);
        go.GetComponent<SpriteRenderer>().color = color;
        if (glow != null)
        {
            float natural = glow.rect.width / glow.pixelsPerUnit;
            go.transform.localScale = Vector3.one * (sizeInUnits / natural);
        }
    }

    static void TrySetIcon(GameObject go, string iconName)
    {
        GUIContent content = EditorGUIUtility.IconContent(iconName);
        if (content != null && content.image is Texture2D tex) EditorGUIUtility.SetIconForObject(go, tex);
    }

    // ================================================================== assets
    static string FindRoot()
    {
        foreach (string guid in AssetDatabase.FindAssets("WickfallGameBuilder t:MonoScript"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (p.EndsWith("WickfallGameBuilder.cs"))
                return Path.GetDirectoryName(Path.GetDirectoryName(p)).Replace('\\', '/');
        }
        return "Assets/WickfallGame";
    }

    static Sprite LoadSprite(string relativeName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(root + "/Sprites/" + relativeName + ".png");
    }

    static void ConfigureSprites()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { root + "/Sprites" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            bool character = path.Contains("/Sprites/Characters/");
            bool slashFx = Path.GetFileNameWithoutExtension(path) == "slash";
            imp.spritePixelsPerUnit = character ? 56f : (slashFx ? 32f : PixelsPerUnit);
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.filterMode = Path.GetFileNameWithoutExtension(path) == "glow_soft" ? FilterMode.Bilinear : FilterMode.Point;
            var ts = new TextureImporterSettings();
            imp.ReadTextureSettings(ts);
            ts.spriteAlignment = (int)(character ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
            ts.spritePivot = character ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
            imp.SetTextureSettings(ts);
            imp.SaveAndReimport();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }
    }

    /// <summary>Returns null if every needed sprite loads as a Sprite, otherwise a readable problem list.</summary>
    static string CheckSprites()
    {
        var missing = new List<string>();
        var names = new List<string> { "Environment/wall_brick" };
        foreach (string n in FloorTiles) names.Add("Environment/" + n);
        foreach (string n in ObstacleTiles) names.Add("Environment/" + n);
        names.AddRange(DecorSprites);
        names.Add("Decor/brazier_unlit");
        names.Add("Items/wax_shard");
        names.Add("Effects/slash");
        for (int i = 0; i < 5; i++) names.Add("Characters/golem_down_" + i);
        for (int i = 0; i < 4; i++) names.Add("Characters/golem_up_" + i);
        for (int i = 0; i < 4; i++) names.Add("Characters/thrall_" + i);
        names.Add("Characters/golem_attack");
        names.Add("Characters/thrall_death");
        names.Add("Characters/guardian");

        foreach (string n in names)
            if (LoadSprite(n) == null) missing.Add(root + "/Sprites/" + n + ".png");

        return missing.Count == 0 ? null : "These sprites are missing or not imported as Sprite:\n" + string.Join("\n", missing);
    }

    static Material GetUnlitMaterial()
    {
        string dir = root + "/Materials";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(root, "Materials");
        string path = dir + "/Wickfall_SpriteUnlit.mat";

        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) return null;
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    static Dictionary<string, TileBase> CreateTiles()
    {
        string dir = root + "/Tiles";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(root, "Tiles");

        var d = new Dictionary<string, TileBase>();
        foreach (string n in FloorTiles) d[n] = MakeTile(dir, n, "Environment/" + n, Tile.ColliderType.None);
        d["wall_brick"] = MakeTile(dir, "wall_brick", "Environment/wall_brick", Tile.ColliderType.Grid);
        foreach (string n in ObstacleTiles) d[n] = MakeTile(dir, n, "Environment/" + n, Tile.ColliderType.Grid);
        AssetDatabase.SaveAssets();
        return d;
    }

    /// <summary>Creates the Tile asset or updates it in place (references stay valid). Always (re)assigns the sprite.</summary>
    static TileBase MakeTile(string dir, string name, string spritePath, Tile.ColliderType collider)
    {
        string path = dir + "/" + name + ".asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        bool isNew = tile == null;
        if (isNew) tile = ScriptableObject.CreateInstance<Tile>();

        tile.sprite = LoadSprite(spritePath);
        tile.color = Color.white;
        tile.colliderType = collider;

        if (isNew) AssetDatabase.CreateAsset(tile, path);
        else EditorUtility.SetDirty(tile);
        return tile;
    }

    // ================================================================== scene file / build settings
    /// <summary>Copies an existing Game.unity to <project>/WickfallBackups, then asks only if it holds real content.</summary>
    static bool ConfirmOverwriteAndBackup()
    {
        if (!File.Exists(GameScenePath)) return true;

        string projectDir = Directory.GetParent(Application.dataPath).FullName;
        string backupDir = Path.Combine(projectDir, "WickfallBackups");
        Directory.CreateDirectory(backupDir);
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        File.Copy(Path.Combine(projectDir, GameScenePath), Path.Combine(backupDir, "Game_" + stamp + ".unity"), true);
        Debug.Log("Wickfall: previous Game.unity backed up to " + backupDir);

        Scene existing = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        if (existing.GetRootGameObjects().Length <= 2) return true;     // empty placeholder
        if (silent) return true;                                        // bootstrap: backup already made

        return EditorUtility.DisplayDialog(
            "Wickfall - Build Game Scene",
            "Assets/Scenes/Game.unity already contains objects.\nA copy was saved in WickfallBackups/ next to Assets.\nRebuild and replace the scene?",
            "Rebuild", "Cancel");
    }

    static void AddToBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        int index = list.FindIndex(s => s.path == GameScenePath);
        if (index >= 0) list[index] = new EditorBuildSettingsScene(GameScenePath, true);
        else
        {
            int insertAt = (list.Count > 0 && list[0].path == MenuScenePath) ? 1 : list.Count;
            list.Insert(insertAt, new EditorBuildSettingsScene(GameScenePath, true));
        }
        EditorBuildSettings.scenes = list.ToArray();
    }
}
#endif
