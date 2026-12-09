#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Construieste nivelurile noi (Sprint 3) pornind de la scena nivelului 1.
///
/// Pentru fiecare nivel:
///   1. copiaza Prototype_Level.unity in Level_0X.unity (intreaba inainte sa suprascrie);
///   2. sterge blocurile si tintele vechi, pastreaza restul (fundal, sol, catapulta, UI, camera);
///   3. construieste fortificatia din layout-ul de mai jos (instante legate de prefab);
///   4. seteaza numarul de proiectile;
///   5. salveaza scena, creeaza LevelData, il adauga in LevelCatalog si in Build Settings.
///
/// Stabilitate: blocurile se ating exact (cu un spatiu mic, Gap), primul rand sta pe sol
/// (y = -2) si toate pornesc adormite, ca fortareata sa nu se darame singura.
/// </summary>
public static class LevelBuilder
{
    private const string SourceScene = "Assets/Scenes/Prototype_Level.unity";
    private const string ScenesDir = "Assets/Scenes";
    private const string LevelsDir = "Assets/Data/Levels";
    private const string CatalogPath = "Assets/Data/Levels/LevelCatalog.asset";
    private const string BlocksDir = "Assets/Prefabs/Blocks";
    private const string TargetsDir = "Assets/Prefabs/Targets";
    private const string EnemiesDir = "Assets/Prefabs/Enemies";

    private const float GroundY = -2f;   // suprafata platformei din dreapta
    private const float Gap = 0.005f;    // spatiu intre piese, ca sa nu se suprapuna

    private const string Stone = "Block_Stone";
    private const string Wood = "Block_Wood";
    private const string Glass = "Block_Glass";
    private const string Soldier = "Enemy_Soldier";
    private const string Knight = "Enemy_Knight";
    private const string King = "Enemy_King";

    // Ca in ScoreManager
    private const float PointsPerBlockHealth = 10f;
    private const int PointsPerSpareProjectile = 1000;

    // ================================================================ nivelul 2

    [MenuItem("CastleCrash/Build Level 2")]
    public static void BuildLevel2()
    {
        Build(new LevelSpec
        {
            Number = 2,
            DisplayName = "Nivelul 2",
            MaxProjectiles = 3,
            LimitPerType = 1, // cate un proiectil din fiecare tip: piatra, piatra grea, butoi
            Layout = Level2Layout(),
        });
    }

    /// <summary>
    /// Fortareata pe 3 etaje (pana la y ~3.6), x intre 3.0 si 9.6.
    /// Parter: 4 stalpi de piatra, 3 camere (soldat, cavaler sub tavan de sticla, soldat).
    /// Etajul 1: pereti de piatra, perete de sticla la mijloc, cate un soldat in fiecare camera.
    /// Etajul 2: turn cu pereti de sticla, acoperis de piatra si creneluri.
    /// </summary>
    private static Layout Level2Layout()
    {
        var L = new Layout();

        // parter (y -2.0 -> -0.4)
        float y0 = GroundY;
        const float h0 = 1.6f;
        L.Block(Stone, 3.2f, y0, 0.4f, h0);
        L.Block(Stone, 5.4f, y0, 0.4f, h0);
        L.Block(Stone, 7.2f, y0, 0.4f, h0);
        L.Block(Stone, 9.4f, y0, 0.4f, h0);
        L.Enemy(Soldier, 4.3f, y0);
        L.Enemy(Knight, 6.3f, y0);
        L.Enemy(Soldier, 8.3f, y0);

        // tavanul parterului: grinzi care se intalnesc pe mijlocul stalpilor
        float y1 = y0 + h0 + Gap;
        L.Span(Stone, 3.0f, 5.4f, y1, 0.3f);
        L.Span(Glass, 5.405f, 7.2f, y1, 0.3f);
        L.Span(Stone, 7.205f, 9.6f, y1, 0.3f);

        // etajul 1 (y -0.09 -> 1.21)
        float y2 = y1 + 0.3f + Gap;
        const float h2 = 1.3f;
        L.Block(Stone, 3.95f, y2, 0.4f, h2);
        L.Block(Glass, 6.3f, y2, 0.3f, h2);
        L.Block(Stone, 8.65f, y2, 0.4f, h2);
        L.Enemy(Soldier, 5.15f, y2);
        L.Enemy(Soldier, 7.45f, y2);

        float y3 = y2 + h2 + Gap;
        L.Span(Stone, 3.75f, 6.3f, y3, 0.3f);
        L.Span(Stone, 6.305f, 8.85f, y3, 0.3f);

        // etajul 2: turnul cu ferestre de sticla (y 1.52 -> 2.72)
        float y4 = y3 + 0.3f + Gap;
        const float h4 = 1.2f;
        L.Block(Glass, 5.45f, y4, 0.3f, h4);
        L.Block(Glass, 7.15f, y4, 0.3f, h4);

        float y5 = y4 + h4 + Gap;
        L.Span(Stone, 5.1f, 7.5f, y5, 0.3f);

        // varful turnului si crenelurile (pana la y ~3.63)
        float y6 = y5 + 0.3f + Gap;
        L.Block(Stone, 6.3f, y6, 0.6f, 0.6f);
        L.Block(Glass, 5.35f, y6, 0.3f, 0.4f);
        L.Block(Glass, 7.25f, y6, 0.3f, 0.4f);

        return L;
    }

    // ================================================================ nivelul 3

    [MenuItem("CastleCrash/Build Level 3")]
    public static void BuildLevel3()
    {
        Build(new LevelSpec
        {
            Number = 3,
            DisplayName = "Nivelul 3",
            MaxProjectiles = 4,
            LimitPerType = 1, // piatra si butoi: cate unul
            TypeLimits = new Dictionary<string, int> { { "Projectile_HeavyStone", 2 } }, // doua pietre grele
            Layout = Level3Layout(),
        });
    }

    /// <summary>
    /// Castelul Regelui Nebun (pana la y ~3.1), x intre 4.0 si 9.4.
    /// Zid exterior (piatra + sticla) -> soldat ->
    /// donjon: parter cu doi cavaleri, la etaj Regele, aparat de stalpi de piatra si de lemn,
    /// deasupra un foisor cu ferestre si creneluri.
    /// </summary>
    private static Layout Level3Layout()
    {
        var L = new Layout();
        float y0 = GroundY;

        // zidul exterior (y -2.0 -> 0.6)
        L.Block(Stone, 4.2f, y0, 0.4f, 2.0f);
        L.Block(Glass, 4.2f, y0 + 2.0f + Gap, 0.4f, 0.6f);
        L.Enemy(Soldier, 5.0f, y0);

        // donjonul, parter (y -2.0 -> -0.6): doi cavaleri
        const float h0 = 1.4f;
        L.Block(Stone, 5.8f, y0, 0.4f, h0);
        L.Block(Stone, 7.5f, y0, 0.4f, h0);
        L.Block(Stone, 9.2f, y0, 0.4f, h0);
        L.Enemy(Knight, 6.65f, y0);
        L.Enemy(Knight, 8.35f, y0);

        float y1 = y0 + h0 + Gap;
        L.Span(Stone, 5.6f, 7.5f, y1, 0.3f);
        L.Span(Stone, 7.505f, 9.4f, y1, 0.3f);

        // etajul Regelui (y -0.29 -> 1.21): pereti dubli, piatra in exterior, lemn in interior
        float y2 = y1 + 0.3f + Gap;
        const float h2 = 1.5f;
        L.Block(Stone, 6.0f, y2, 0.4f, h2);
        L.Block(Wood, 6.35f, y2, 0.25f, h2);
        L.Block(Wood, 8.45f, y2, 0.25f, h2);
        L.Block(Stone, 8.8f, y2, 0.4f, h2);
        L.Enemy(King, 7.4f, y2);

        float y3 = y2 + h2 + Gap;
        L.Span(Stone, 5.8f, 9.0f, y3, 0.3f);

        // foisorul cu fereastra de sticla (y 1.52 -> 2.42)
        float y4 = y3 + 0.3f + Gap;
        const float h4 = 0.9f;
        L.Block(Stone, 6.6f, y4, 0.3f, h4);
        L.Block(Glass, 7.4f, y4, 0.3f, h4);
        L.Block(Stone, 8.2f, y4, 0.3f, h4);

        float y5 = y4 + h4 + Gap;
        L.Span(Stone, 6.3f, 8.5f, y5, 0.3f);

        // creneluri (pana la y ~3.13)
        float y6 = y5 + 0.3f + Gap;
        L.Block(Stone, 6.5f, y6, 0.4f, 0.4f);
        L.Block(Glass, 7.4f, y6, 0.4f, 0.4f);
        L.Block(Stone, 8.3f, y6, 0.4f, 0.4f);

        return L;
    }

    // ================================================================ constructie

    private sealed class LevelSpec
    {
        public int Number;
        public string DisplayName;
        public int MaxProjectiles;
        public int LimitPerType = -1; // limita fiecarui tip din ProjectileSelector; -1 = ramane ca in nivelul 1
        public Dictionary<string, int> TypeLimits; // limite pe tipuri (numele prefab-ului), peste LimitPerType
        public Layout Layout;
        public float CameraSize;      // 0 = ramane ca in nivelul 1
        public Rect? CameraBounds;    // null = ramane InitialView

        public string SceneName => $"Level_{Number:00}";
        public string ScenePath => $"{ScenesDir}/{SceneName}.unity";
        public string DataPath => $"{LevelsDir}/Level_{Number:00}.asset";
        public string PreviousDataPath => $"{LevelsDir}/Level_{Number - 1:00}.asset";
    }

    private readonly struct Piece
    {
        public readonly string Prefab;
        public readonly Vector2 Position;  // la blocuri: centrul; la inamici: x + nivelul podelei
        public readonly Vector2 Size;
        public readonly bool IsEnemy;

        public Piece(string prefab, Vector2 position, Vector2 size, bool isEnemy)
        {
            Prefab = prefab;
            Position = position;
            Size = size;
            IsEnemy = isEnemy;
        }
    }

    private sealed class Layout
    {
        public readonly List<Piece> Pieces = new List<Piece>();

        /// <summary>Bloc cu centrul pe x, asezat cu baza pe "bottom".</summary>
        public void Block(string prefab, float centerX, float bottom, float width, float height)
        {
            Pieces.Add(new Piece(prefab, new Vector2(centerX, bottom + height * 0.5f),
                new Vector2(width, height), false));
        }

        /// <summary>Grinda orizontala intre xMin si xMax.</summary>
        public void Span(string prefab, float xMin, float xMax, float bottom, float height)
        {
            Block(prefab, (xMin + xMax) * 0.5f, bottom, xMax - xMin, height);
        }

        /// <summary>Inamic cu centrul pe x, stand pe podeaua de la inaltimea floorY.</summary>
        public void Enemy(string prefab, float centerX, float floorY)
        {
            Pieces.Add(new Piece(prefab, new Vector2(centerX, floorY), Vector2.one, true));
        }
    }

    private static void Build(LevelSpec spec)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("CastleCrash", "Opreste Play inainte sa construiesti nivelul.", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (File.Exists(spec.ScenePath))
        {
            bool overwrite = EditorUtility.DisplayDialog("CastleCrash",
                $"Scena {spec.ScenePath} exista deja. O reconstruiesc de la zero?",
                "Da, suprascrie", "Anuleaza");
            if (!overwrite) return;

            if (SceneManager.GetActiveScene().path == spec.ScenePath)
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // suprascriem doar continutul, ca scena sa-si pastreze GUID-ul (.meta)
            File.Copy(SourceScene, spec.ScenePath, true);
            AssetDatabase.ImportAsset(spec.ScenePath, ImportAssetOptions.ForceUpdate);
        }
        else if (!AssetDatabase.CopyAsset(SourceScene, spec.ScenePath))
        {
            Debug.LogError($"CastleCrash: nu am putut copia {SourceScene} in {spec.ScenePath}.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(spec.ScenePath, OpenSceneMode.Single);

        RemoveOldLevelContent(scene);

        Transform fortress = new GameObject("Fortress").transform;
        Transform targets = FindOrCreateRoot(scene, "Targets");

        int blockPoints = 0, targetPoints = 0, blockCount = 0, enemyCount = 0;
        foreach (Piece piece in spec.Layout.Pieces)
        {
            GameObject instance = piece.IsEnemy
                ? PlaceEnemy(piece, targets, scene)
                : PlaceBlock(piece, fortress, scene);
            if (instance == null) continue;

            if (piece.IsEnemy)
            {
                enemyCount++;
            }
            else
            {
                blockCount++;
                float health = ReadFloat(instance.GetComponent<PhysicsBlock>(), "health");
                blockPoints += Mathf.RoundToInt(health * PointsPerBlockHealth);
            }

            LevelTarget target = instance.GetComponent<LevelTarget>();
            if (target != null) targetPoints += target.ScoreValue;
        }

        SetMaxProjectiles(scene, spec.MaxProjectiles);
        if (spec.LimitPerType >= 0 || spec.TypeLimits != null) SetTypeLimits(scene, spec);
        SetupCamera(scene, spec);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // Praguri de stele: tintele + o parte din blocuri; 3 stele cer si un proiectil ramas.
        int twoStars = RoundTo500(targetPoints + 0.3f * blockPoints);
        int threeStars = RoundTo500(targetPoints + 0.5f * blockPoints + PointsPerSpareProjectile);

        LevelData data = CreateOrUpdateLevelData(spec, twoStars, threeStars);
        AddToCatalog(data, spec);
        AddToBuildSettings(spec);

        AssetDatabase.SaveAssets();
        Debug.Log($"CastleCrash: {spec.DisplayName} construit in {spec.ScenePath}: " +
                  $"{blockCount} blocuri ({blockPoints} p), {enemyCount} inamici ({targetPoints} p), " +
                  $"{spec.MaxProjectiles} proiectile. Stele: 2 = {twoStars}, 3 = {threeStars} " +
                  $"(tinte + 30% / 50% din blocuri, +{PointsPerSpareProjectile} pentru 3 stele).");
    }

    /// <summary>Sterge instantele de blocuri, tinte provizorii si inamici (pastreaza restul scenei).</summary>
    private static void RemoveOldLevelContent(Scene scene)
    {
        var toDelete = new List<GameObject>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Fortress") { toDelete.Add(root); continue; }

            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                GameObject go = t.gameObject;
                if (!PrefabUtility.IsOutermostPrefabInstanceRoot(go)) continue;

                string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
                if (path.StartsWith(BlocksDir + "/") || path.StartsWith(TargetsDir + "/") ||
                    path.StartsWith(EnemiesDir + "/"))
                    toDelete.Add(go);
            }
        }

        foreach (GameObject go in toDelete)
            if (go != null) Object.DestroyImmediate(go);
    }

    private static GameObject PlaceBlock(Piece piece, Transform parent, Scene scene)
    {
        GameObject instance = Instantiate($"{BlocksDir}/{piece.Prefab}.prefab", parent, scene);
        if (instance == null) return null;

        Transform t = instance.transform;
        t.position = new Vector3(piece.Position.x, piece.Position.y, 0f);
        t.rotation = Quaternion.identity;
        t.localScale = new Vector3(piece.Size.x, piece.Size.y, 1f); // blocurile sunt 1x1
        PrefabUtility.RecordPrefabInstancePropertyModifications(t);

        // Block_Base porneste treaz; aici il adormim ca fortareata sa stea nemiscata pana e lovita.
        var rb = instance.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.sleepMode = RigidbodySleepMode2D.StartAsleep;
            PrefabUtility.RecordPrefabInstancePropertyModifications(rb);
        }
        return instance;
    }

    private static GameObject PlaceEnemy(Piece piece, Transform parent, Scene scene)
    {
        GameObject instance = Instantiate($"{EnemiesDir}/{piece.Prefab}.prefab", parent, scene);
        if (instance == null) return null;

        // asezam inamicul cu baza colliderului pe podea
        var col = instance.GetComponent<BoxCollider2D>();
        float halfHeight = col != null ? col.size.y * 0.5f - col.offset.y : 0.5f;

        Transform t = instance.transform;
        t.position = new Vector3(piece.Position.x, piece.Position.y + halfHeight + Gap, 0f);
        t.rotation = Quaternion.identity;
        PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        return instance;
    }

    private static GameObject Instantiate(string prefabPath, Transform parent, Scene scene)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogError($"CastleCrash: lipseste prefab-ul {prefabPath}" +
                           (prefabPath.StartsWith(EnemiesDir) ? " (ruleaza intai CastleCrash/Create Enemy Prefabs)." : "."));
            return null;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.transform.SetParent(parent, false);
        return instance;
    }

    private static Transform FindOrCreateRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == name) return root.transform;
        return new GameObject(name).transform;
    }

    private static void SetMaxProjectiles(Scene scene, int count)
    {
        LimitedProjectiles ammo = FindInScene<LimitedProjectiles>(scene);
        if (ammo == null)
        {
            Debug.LogWarning("CastleCrash: nu am gasit LimitedProjectiles pe catapulta.");
            return;
        }
        var so = new SerializedObject(ammo);
        so.FindProperty("maxProjectiles").intValue = count;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Seteaza limitele tipurilor de proiectile din ProjectileSelector.</summary>
    private static void SetTypeLimits(Scene scene, LevelSpec spec)
    {
        ProjectileSelector selector = FindInScene<ProjectileSelector>(scene);
        if (selector == null)
        {
            Debug.LogWarning("CastleCrash: nu am gasit ProjectileSelector pe catapulta.");
            return;
        }
        var so = new SerializedObject(selector);
        SerializedProperty options = so.FindProperty("options");
        for (int i = 0; i < options.arraySize; i++)
        {
            SerializedProperty option = options.GetArrayElementAtIndex(i);
            Object prefab = option.FindPropertyRelative("prefab").objectReferenceValue;
            SerializedProperty limit = option.FindPropertyRelative("limit");

            if (prefab != null && spec.TypeLimits != null && spec.TypeLimits.TryGetValue(prefab.name, out int custom))
                limit.intValue = custom;
            else if (spec.LimitPerType >= 0)
                limit.intValue = spec.LimitPerType;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetupCamera(Scene scene, LevelSpec spec)
    {
        if (spec.CameraSize <= 0f && spec.CameraBounds == null) return;

        CameraFollow follow = FindInScene<CameraFollow>(scene);
        if (follow == null) return;

        if (spec.CameraSize > 0f)
        {
            var cam = follow.GetComponent<Camera>();
            cam.orthographicSize = spec.CameraSize;
            EditorUtility.SetDirty(cam);
        }

        if (spec.CameraBounds != null)
        {
            var so = new SerializedObject(follow);
            so.FindProperty("boundsMode").enumValueIndex = (int)CameraFollow.BoundsMode.Custom;
            so.FindProperty("customBounds").rectValue = spec.CameraBounds.Value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }
        return null;
    }

    // ================================================================ date nivel

    private static LevelData CreateOrUpdateLevelData(LevelSpec spec, int twoStars, int threeStars)
    {
        var data = AssetDatabase.LoadAssetAtPath<LevelData>(spec.DataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<LevelData>();
            AssetDatabase.CreateAsset(data, spec.DataPath);
        }

        var so = new SerializedObject(data);
        so.FindProperty("sceneName").stringValue = spec.SceneName;
        so.FindProperty("displayName").stringValue = spec.DisplayName;
        so.FindProperty("twoStarScore").intValue = twoStars;
        so.FindProperty("threeStarScore").intValue = threeStars;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        return data;
    }

    /// <summary>Adauga nivelul in catalog dupa nivelul anterior, fara duplicate.</summary>
    private static void AddToCatalog(LevelData data, LevelSpec spec)
    {
        var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
        if (catalog == null)
        {
            Debug.LogWarning($"CastleCrash: lipseste {CatalogPath}.");
            return;
        }

        var so = new SerializedObject(catalog);
        SerializedProperty levels = so.FindProperty("levels");
        var previous = AssetDatabase.LoadAssetAtPath<LevelData>(spec.PreviousDataPath);

        int insertAt = levels.arraySize;
        for (int i = 0; i < levels.arraySize; i++)
        {
            Object item = levels.GetArrayElementAtIndex(i).objectReferenceValue;
            if (item == data) return; // exista deja
            if (previous != null && item == previous) insertAt = i + 1;
        }

        levels.InsertArrayElementAtIndex(insertAt);
        levels.GetArrayElementAtIndex(insertAt).objectReferenceValue = data;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);
    }

    /// <summary>Adauga scena in Build Settings dupa nivelul anterior, fara duplicate.</summary>
    private static void AddToBuildSettings(LevelSpec spec)
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes
            .Where(s => s.path != spec.ScenePath)
            .ToList();

        string previousScene = spec.Number == 2 ? SourceScene : $"{ScenesDir}/Level_{spec.Number - 1:00}.unity";
        int index = scenes.FindIndex(s => s.path == previousScene);
        int insertAt = index >= 0 ? index + 1 : scenes.Count;

        var guid = new GUID(AssetDatabase.AssetPathToGUID(spec.ScenePath));
        scenes.Insert(insertAt, new EditorBuildSettingsScene(guid, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ================================================================ utilitare

    private static float ReadFloat(Object obj, string property)
    {
        if (obj == null) return 0f;
        SerializedProperty p = new SerializedObject(obj).FindProperty(property);
        return p != null ? p.floatValue : 0f;
    }

    private static int RoundTo500(float value) => Mathf.RoundToInt(value / 500f) * 500;
}
#endif
