#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Genereaza prefab-urile inamicilor (Sprint 3): soldat, cavaler, rege.
///
/// Root: Rigidbody2D + un singur BoxCollider2D + PhysicsBlock (viata) + LevelTarget (tinta)
/// + Enemy. Vizualul e facut din copii cu SpriteRenderer, fara collider, ca sprite-urile
/// sa poata fi inlocuite usor cu arta finala.
///
/// Valori (damage = viteza relativa x masa celuilalt corp, vezi PhysicsBlock):
///   - piatra normala (masa 2, ~12 m/s) => ~24 damage: omoara soldatul (8), nu si cavalerul (35);
///   - piatra grea (masa 6) sau butoiul (60 in centru) omoara cavalerul dintr-o lovitura.
/// </summary>
public static class EnemyPrefabCreator
{
    private const string SquarePath = "Assets/Sprites/WhiteSquare.png";
    private const string CirclePath = "Assets/Sprites/WhiteCircle.png";
    private const string MaterialsDir = "Assets/Materials";
    private const string PrefabsDir = "Assets/Prefabs/Enemies";

    private static Sprite square;
    private static Sprite circle;

    [MenuItem("CastleCrash/Create Enemy Prefabs")]
    public static void Create()
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder(PrefabsDir);
        EnsureFolder(MaterialsDir);

        square = AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
        circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
        if (square == null || circle == null)
        {
            Debug.LogError("CastleCrash: lipsesc sprite-urile WhiteSquare / WhiteCircle din Assets/Sprites.");
            return;
        }

        PhysicsMaterial2D mat = GetOrCreateMaterial("Enemy", 0.7f, 0.05f);

        CreateSoldier(mat);
        CreateKnight(mat);
        CreateKing(mat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("CastleCrash: prefab-urile inamicilor au fost create in " + PrefabsDir);
    }

    // ---------------------------------------------------------------- soldat

    private static void CreateSoldier(PhysicsMaterial2D mat)
    {
        //                       nume            tip                 marime collider        masa  viata  minImp  scor
        GameObject go = BuildRoot("Enemy_Soldier", EnemyType.Soldier, new Vector2(0.5f, 0.8f), 1f, 8f, 1.5f, 500, mat);

        Color red = new Color(0.80f, 0.15f, 0.15f);
        Color skin = new Color(0.95f, 0.80f, 0.65f);
        Color dark = new Color(0.15f, 0.10f, 0.10f);

        // corpul ocupa partea de jos a colliderului (y de la -0.40 la 0.10)
        AddPart(go, "Body", square, red, new Vector2(0f, -0.15f), new Vector2(0.5f, 0.5f), 2);
        AddPart(go, "Belt", square, dark, new Vector2(0f, -0.18f), new Vector2(0.5f, 0.06f), 3);
        // capul (y de la 0.10 la 0.40)
        AddPart(go, "Head", circle, skin, new Vector2(0f, 0.25f), new Vector2(0.3f, 0.3f), 3);
        AddPart(go, "Eye", square, dark, new Vector2(-0.06f, 0.27f), new Vector2(0.05f, 0.05f), 4);

        Save(go);
    }

    // ---------------------------------------------------------------- cavaler

    private static void CreateKnight(PhysicsMaterial2D mat)
    {
        GameObject go = BuildRoot("Enemy_Knight", EnemyType.Knight, new Vector2(0.6f, 0.9f), 2f, 35f, 3f, 1000, mat);

        Color steel = new Color(0.58f, 0.62f, 0.70f);
        Color helmet = new Color(0.42f, 0.46f, 0.53f);
        Color dark = new Color(0.08f, 0.08f, 0.10f);
        Color plume = new Color(0.75f, 0.10f, 0.12f);

        // armura (y de la -0.45 la 0.10)
        AddPart(go, "Body", square, steel, new Vector2(0f, -0.175f), new Vector2(0.6f, 0.55f), 2);
        AddPart(go, "Chest", square, helmet, new Vector2(0f, -0.12f), new Vector2(0.1f, 0.4f), 3);
        // coif (y de la 0.10 la 0.42) cu vizor si pana
        AddPart(go, "Helmet", square, helmet, new Vector2(0f, 0.26f), new Vector2(0.42f, 0.32f), 3);
        AddPart(go, "Visor", square, dark, new Vector2(0f, 0.28f), new Vector2(0.3f, 0.05f), 4);
        AddPart(go, "Plume", square, plume, new Vector2(0f, 0.435f), new Vector2(0.08f, 0.03f), 4);

        Save(go);
    }

    // ---------------------------------------------------------------- rege

    private static void CreateKing(PhysicsMaterial2D mat)
    {
        GameObject go = BuildRoot("Enemy_King", EnemyType.King, new Vector2(0.8f, 1.2f), 3f, 50f, 3f, 3000, mat);

        Color purple = new Color(0.50f, 0.20f, 0.65f);
        Color ermine = new Color(0.95f, 0.95f, 0.90f);
        Color skin = new Color(0.95f, 0.80f, 0.65f);
        Color gold = new Color(1.00f, 0.80f, 0.15f);
        Color dark = new Color(0.15f, 0.10f, 0.10f);

        // roba (y de la -0.60 la 0.10)
        AddPart(go, "Body", square, purple, new Vector2(0f, -0.25f), new Vector2(0.8f, 0.7f), 2);
        AddPart(go, "Collar", square, ermine, new Vector2(0f, 0.05f), new Vector2(0.8f, 0.1f), 3);
        // capul (y de la 0.09 la 0.45)
        AddPart(go, "Head", circle, skin, new Vector2(0f, 0.27f), new Vector2(0.36f, 0.36f), 3);
        AddPart(go, "EyeLeft", square, dark, new Vector2(-0.07f, 0.29f), new Vector2(0.05f, 0.05f), 4);
        AddPart(go, "EyeRight", square, dark, new Vector2(0.07f, 0.29f), new Vector2(0.05f, 0.05f), 4);
        // coroana aurie (y de la 0.45 la 0.60)
        AddPart(go, "Crown", square, gold, new Vector2(0f, 0.5f), new Vector2(0.4f, 0.1f), 4);
        AddPart(go, "CrownTipLeft", square, gold, new Vector2(-0.16f, 0.575f), new Vector2(0.08f, 0.05f), 4);
        AddPart(go, "CrownTipMid", square, gold, new Vector2(0f, 0.575f), new Vector2(0.08f, 0.05f), 4);
        AddPart(go, "CrownTipRight", square, gold, new Vector2(0.16f, 0.575f), new Vector2(0.08f, 0.05f), 4);

        Save(go);
    }

    // ---------------------------------------------------------------- comun

    private static GameObject BuildRoot(string name, EnemyType type, Vector2 size,
        float mass, float health, float minImpactSpeed, int scoreValue, PhysicsMaterial2D mat)
    {
        var go = new GameObject(name);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.mass = mass;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.sleepMode = RigidbodySleepMode2D.StartAsleep;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = size;
        col.sharedMaterial = mat;

        var block = go.AddComponent<PhysicsBlock>();
        var so = new SerializedObject(block);
        so.FindProperty("health").floatValue = health;
        so.FindProperty("minImpactSpeed").floatValue = minImpactSpeed;
        so.ApplyModifiedPropertiesWithoutUndo();

        var target = go.AddComponent<LevelTarget>();
        so = new SerializedObject(target);
        so.FindProperty("scoreValue").intValue = scoreValue;
        so.ApplyModifiedPropertiesWithoutUndo();

        var enemy = go.AddComponent<Enemy>();
        so = new SerializedObject(enemy);
        so.FindProperty("type").enumValueIndex = (int)type;
        so.FindProperty("hitThreshold").floatValue = minImpactSpeed;
        so.ApplyModifiedPropertiesWithoutUndo();

        return go;
    }

    private static void AddPart(GameObject parent, string name, Sprite sprite, Color color,
        Vector2 localPosition, Vector2 size, int sortingOrder)
    {
        var part = new GameObject(name);
        part.transform.SetParent(parent.transform, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = new Vector3(size.x, size.y, 1f); // sprite-urile au 1x1 unitati

        var sr = part.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
    }

    private static void Save(GameObject go)
    {
        PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabsDir}/{go.name}.prefab");
        Object.DestroyImmediate(go);
    }

    private static PhysicsMaterial2D GetOrCreateMaterial(string name, float friction, float bounciness)
    {
        string path = $"{MaterialsDir}/{name}.physicsMaterial2D";
        var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (mat == null)
        {
            mat = new PhysicsMaterial2D(name);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.friction = friction;
        mat.bounciness = bounciness;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
#endif
