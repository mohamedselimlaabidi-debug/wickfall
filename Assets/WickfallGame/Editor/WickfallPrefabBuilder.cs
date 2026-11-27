#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Wickfall.Gameplay;
using Wickfall.Menu;

/// <summary>Creates the gameplay prefabs in Assets/WickfallGame/Prefabs (called by WickfallGameBuilder).</summary>
public static class WickfallPrefabBuilder
{
    public class Set
    {
        public GameObject player, thrall, guardian, shard, torch, brazier;
    }

    const int OrderBrazier = 15, OrderShard = 30, OrderEnemy = 45, OrderPlayer = 50, OrderTorch = 12, OrderGlow = 25, OrderSlash = 55;

    static string root;
    static Material unlit;

    public static Set Create(string rootPath, Material material)
    {
        root = rootPath;
        unlit = material;

        string dir = root + "/Prefabs";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(root, "Prefabs");

        var set = new Set();
        set.shard = Save(MakeShard(), dir, "WaxShard");
        set.torch = Save(MakeTorch(), dir, "Torch");
        set.brazier = Save(MakeBrazier(), dir, "Brazier");
        set.thrall = Save(MakeEnemy(false, set.shard), dir, "ShadowThrall");
        set.guardian = Save(MakeEnemy(true, set.shard), dir, "MeltingGuardian");
        set.player = Save(MakePlayer(), dir, "Player");
        return set;
    }

    // ------------------------------------------------------------------ helpers
    static Sprite S(string rel)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(root + "/Sprites/" + rel + ".png");
    }

    static Sprite[] Frames(string prefix, int count)
    {
        var arr = new Sprite[count];
        for (int i = 0; i < count; i++) arr[i] = S("Characters/" + prefix + "_" + i);
        return arr;
    }

    static GameObject Save(GameObject go, string dir, string name)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, dir + "/" + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static SpriteRenderer AddSprite(GameObject go, Sprite sprite, int order)
    {
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        sr.sharedMaterial = unlit;
        return sr;
    }

    static Transform AddGlow(Transform parent, float sizeUnits, Color color)
    {
        var g = new GameObject("Glow");
        g.transform.SetParent(parent, false);
        Sprite glow = S("Decor/glow_soft");
        var sr = AddSprite(g, glow, OrderGlow);
        sr.color = color;
        if (glow != null) g.transform.localScale = Vector3.one * (sizeUnits / (glow.rect.width / glow.pixelsPerUnit));
        return g.transform;
    }

    static Rigidbody2D AddBody(GameObject go)
    {
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        return rb;
    }

    // ------------------------------------------------------------------ prefabs
    static GameObject MakeShard()
    {
        var go = new GameObject("WaxShard");
        AddSprite(go, S("Items/wax_shard"), OrderShard);
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.45f;
        go.AddComponent<WaxPickup>();
        var f = go.AddComponent<FlameLight>();
        f.radius = 1.8f; f.intensity = 0.7f; f.flicker = 0.1f;
        AddGlow(go.transform, 1.6f, new Color(1f, 0.7f, 0.25f, 0.35f));
        return go;
    }

    static GameObject MakeTorch()
    {
        var go = new GameObject("Torch");
        AddSprite(go, S("Decor/light_torch_01"), OrderTorch);
        var fl = go.AddComponent<SpriteFlicker>();
        fl.frames = new[] { S("Decor/light_torch_01"), S("Decor/light_torch_02"), S("Decor/light_torch_03") };
        var light = go.AddComponent<FlameLight>();
        light.radius = 4.5f; light.intensity = 1f; light.flicker = 0.12f; light.flickerSpeed = 4f;
        light.offset = new Vector2(0f, -0.4f);
        AddGlow(go.transform, 4f, new Color(1f, 0.6f, 0.25f, 0.30f)).localPosition = new Vector3(0f, -0.2f, 0f);
        return go;
    }

    static GameObject MakeBrazier()
    {
        var go = new GameObject("Brazier");
        AddSprite(go, S("Decor/brazier_unlit"), OrderBrazier);

        var solid = go.AddComponent<BoxCollider2D>();      // you cannot walk through the bowl
        solid.size = new Vector2(0.7f, 0.4f);
        solid.offset = new Vector2(0f, -0.25f);

        var trigger = go.AddComponent<CircleCollider2D>(); // activation / healing zone
        trigger.isTrigger = true;
        trigger.radius = 1.5f;

        var flameGO = new GameObject("Flame");
        flameGO.transform.SetParent(go.transform, false);
        var light = flameGO.AddComponent<FlameLight>();
        light.radius = 1.4f; light.intensity = 0.5f; light.flicker = 0.12f;

        Transform glow = AddGlow(go.transform, 7f, new Color(1f, 0.55f, 0.2f, 0.45f));

        var b = go.AddComponent<Brazier>();
        b.litSprite = S("Decor/brazier_lit");
        b.unlitSprite = S("Decor/brazier_unlit");
        b.flame = light;
        b.glow = glow;
        return go;
    }

    static GameObject MakeEnemy(bool guardian, GameObject shardPrefab)
    {
        var go = new GameObject(guardian ? "MeltingGuardian" : "ShadowThrall");
        Sprite first = guardian ? S("Characters/guardian") : S("Characters/thrall_0");
        AddSprite(go, first, OrderEnemy);
        AddBody(go);

        var col = go.AddComponent<CircleCollider2D>();
        col.radius = guardian ? 0.42f : 0.28f;
        col.offset = new Vector2(0f, guardian ? 0.45f : 0.3f);

        var ai = go.AddComponent<EnemyAI>();
        var hp = go.AddComponent<EnemyHealth>();
        hp.dropPrefab = shardPrefab;

        if (guardian)
        {
            ai.walkFrames = new[] { S("Characters/guardian") };
            ai.chaseSpeed = 1.5f; ai.wanderSpeed = 0.4f; ai.detectRadius = 7f; ai.loseRadius = 11f;
            ai.attackRange = 1.1f; ai.attackDamage = 16f; ai.attackCooldown = 1.5f; ai.windup = 0.5f;
            hp.maxHealth = 140f; hp.dropChance = 1f;
        }
        else
        {
            ai.walkFrames = Frames("thrall", 4);
            ai.chaseSpeed = 2.1f; ai.detectRadius = 6f;
            ai.attackDamage = 8f;
            hp.maxHealth = 40f; hp.dropChance = 0.6f;
            hp.deathSprite = S("Characters/thrall_death");
        }
        return go;
    }

    static GameObject MakePlayer()
    {
        var go = new GameObject("Player");
        go.tag = "Player";
        AddSprite(go, S("Characters/golem_down_0"), OrderPlayer);
        AddBody(go);

        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.28f;
        col.offset = new Vector2(0f, 0.3f);

        var wax = go.AddComponent<PlayerWax>();
        var pc = go.AddComponent<PlayerController>();
        pc.downFrames = Frames("golem_down", 5);
        pc.upFrames = Frames("golem_up", 4);
        pc.attackFrame = S("Characters/golem_attack");

        var slashGO = new GameObject("Slash");
        slashGO.transform.SetParent(go.transform, false);
        var slash = AddSprite(slashGO, S("Effects/slash"), OrderSlash);

        var combat = go.AddComponent<PlayerCombat>();
        combat.slash = slash;

        var light = go.AddComponent<FlameLight>();
        light.radius = 7.5f; light.intensity = 1f; light.flicker = 0.06f;
        light.offset = new Vector2(0f, 0.8f);
        go.AddComponent<PlayerLight>();
        return go;
    }
}
#endif
