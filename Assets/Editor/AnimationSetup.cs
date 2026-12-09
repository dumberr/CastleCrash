#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Animatii (Sprint 3) — reface clipurile, Animator Controller-ele si legaturile din prefab-uri.
///
/// Meniu: CastleCrash/Setup Animations
///
/// Asset-urile exista deja in proiect; meniul e util daca prefab-urile au fost regenerate
/// (CastleCrash/Create Catapult Prefabs, Create Enemy Prefabs) sau daca vreti sa modificati
/// cheile din cod. Asset-urile existente sunt actualizate pe loc (GUID-urile raman aceleasi).
/// </summary>
public static class AnimationSetup
{
    private const string Dir = "Assets/Animations";
    private const string CatapultDir = Dir + "/Catapult";
    private const string EnemyDir = Dir + "/Enemies";

    private const string CatapultPrefab = "Assets/Prefabs/Catapult/Catapult.prefab";
    private static readonly string[] EnemyPrefabs =
    {
        "Assets/Prefabs/Enemies/Enemy_Soldier.prefab",
        "Assets/Prefabs/Enemies/Enemy_Knight.prefab",
        "Assets/Prefabs/Enemies/Enemy_King.prefab",
    };

    [MenuItem("CastleCrash/Setup Animations")]
    public static void Setup()
    {
        EnsureFolder(Dir);
        EnsureFolder(CatapultDir);
        EnsureFolder(EnemyDir);

        AnimatorController catapult = BuildCatapultController();
        AnimatorController enemy = BuildEnemyController();
        AssetDatabase.SaveAssets();

        SetupCatapultPrefab(catapult);
        foreach (string path in EnemyPrefabs) SetupEnemyPrefab(path, enemy);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("CastleCrash: animatiile au fost configurate (catapulta + inamici).");
    }

    // ---------------------------------------------------------------- clipuri

    private static AnimationClip CatapultIdle() =>
        Clip(CatapultDir + "/CatapultArm_Idle.anim", true, c =>
            Curve(c, "localEulerAnglesRaw.z", (0f, 0f), (0.5f, 0f)));

    private static AnimationClip CatapultLaunch(string name, float sign) =>
        Clip($"{CatapultDir}/{name}.anim", false, c =>
            Curve(c, "localEulerAnglesRaw.z",
                (0f, 0f), (0.09f, 38f * sign), (0.22f, -10f * sign), (0.36f, 4f * sign), (0.55f, 0f), (0.7f, 0f)));

    private static AnimationClip EnemyIdle() =>
        Clip(EnemyDir + "/Enemy_Idle.anim", true, c =>
        {
            Curve(c, "m_LocalScale.x", (0f, 1f), (0.4f, 1.03f), (0.8f, 1f), (1.2f, 0.98f), (1.6f, 1f));
            Curve(c, "m_LocalScale.y", (0f, 1f), (0.4f, 0.96f), (0.8f, 1f), (1.2f, 1.03f), (1.6f, 1f));
            Curve(c, "m_LocalPosition.y", (0f, 0f), (0.4f, -0.012f), (0.8f, 0f), (1.2f, 0.012f), (1.6f, 0f));
            Curve(c, "localEulerAnglesRaw.z", (0f, 0f), (1.6f, 0f));
        });

    private static AnimationClip EnemyHit() =>
        Clip(EnemyDir + "/Enemy_Hit.anim", false, c =>
        {
            Curve(c, "m_LocalScale.x", (0f, 1f), (0.05f, 1.25f), (0.13f, 0.9f), (0.22f, 1.04f), (0.35f, 1f));
            Curve(c, "m_LocalScale.y", (0f, 1f), (0.05f, 0.75f), (0.13f, 1.12f), (0.22f, 0.97f), (0.35f, 1f));
            Curve(c, "m_LocalPosition.y", (0f, 0f), (0.35f, 0f));
            Curve(c, "localEulerAnglesRaw.z", (0f, 0f), (0.05f, -14f), (0.15f, 8f), (0.25f, -3f), (0.35f, 0f));
        });

    private static AnimationClip Clip(string path, bool loop, System.Action<AnimationClip> fill)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        clip.ClearCurves();
        clip.frameRate = 60f;
        fill(clip);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void Curve(AnimationClip clip, string property, params (float time, float value)[] keys)
    {
        var curve = new AnimationCurve();
        foreach (var (time, value) in keys) curve.AddKey(time, value);
        for (int i = 0; i < curve.length; i++)
        {
            // ClampedAuto: curba lina, fara sa treaca peste valorile din chei
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
        }
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), property), curve);
    }

    // ---------------------------------------------------------------- controllere

    private static AnimatorController BuildCatapultController()
    {
        AnimatorController ctrl = LoadOrCreateController(CatapultDir + "/CatapultArm.controller");
        ResetController(ctrl);
        ctrl.AddParameter("Launch", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("FacingLeft", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = sm.AddState("Idle", new Vector3(300, 100));
        idle.motion = CatapultIdle();
        AnimatorState right = sm.AddState("Launch", new Vector3(560, 40));
        right.motion = CatapultLaunch("CatapultArm_Launch", 1f);
        AnimatorState left = sm.AddState("LaunchLeft", new Vector3(560, 170));
        left.motion = CatapultLaunch("CatapultArm_LaunchLeft", -1f);
        sm.defaultState = idle;

        AnimatorStateTransition t = Instant(idle.AddTransition(right));
        t.AddCondition(AnimatorConditionMode.If, 0, "Launch");
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "FacingLeft");
        t = Instant(idle.AddTransition(left));
        t.AddCondition(AnimatorConditionMode.If, 0, "Launch");
        t.AddCondition(AnimatorConditionMode.If, 0, "FacingLeft");
        AtEnd(right.AddTransition(idle), 0f);
        AtEnd(left.AddTransition(idle), 0f);
        return ctrl;
    }

    private static AnimatorController BuildEnemyController()
    {
        AnimatorController ctrl = LoadOrCreateController(EnemyDir + "/Enemy.controller");
        ResetController(ctrl);
        ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = sm.AddState("Idle", new Vector3(300, 100));
        idle.motion = EnemyIdle();
        AnimatorState hit = sm.AddState("Hit", new Vector3(300, 220));
        hit.motion = EnemyHit();
        sm.defaultState = idle;

        AnimatorStateTransition t = Instant(sm.AddAnyStateTransition(hit));
        t.canTransitionToSelf = true;
        t.AddCondition(AnimatorConditionMode.If, 0, "Hit");
        AtEnd(hit.AddTransition(idle), 0.1f);
        return ctrl;
    }

    private static AnimatorController LoadOrCreateController(string path)
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        return ctrl != null ? ctrl : AnimatorController.CreateAnimatorControllerAtPath(path);
    }

    private static void ResetController(AnimatorController ctrl)
    {
        foreach (AnimatorControllerParameter p in ctrl.parameters) ctrl.RemoveParameter(p);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        foreach (AnimatorStateTransition t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
        foreach (ChildAnimatorState s in sm.states) sm.RemoveState(s.state);
    }

    private static AnimatorStateTransition Instant(AnimatorStateTransition t)
    {
        t.hasExitTime = false;
        t.hasFixedDuration = true;
        t.duration = 0f;
        return t;
    }

    private static void AtEnd(AnimatorStateTransition t, float duration)
    {
        t.hasExitTime = true;
        t.exitTime = 1f;
        t.hasFixedDuration = true;
        t.duration = duration;
    }

    // ---------------------------------------------------------------- prefab-uri

    private static void SetupCatapultPrefab(RuntimeAnimatorController controller)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(CatapultPrefab);
        try
        {
            Transform pivot = root.transform.Find("ArmPivot");
            if (pivot == null)
            {
                Debug.LogError("CastleCrash: Catapult.prefab nu are ArmPivot.");
                return;
            }

            Transform swing = pivot.Find("ArmSwing");
            if (swing == null)
            {
                swing = new GameObject("ArmSwing").transform;
                swing.SetParent(pivot, false);
                for (int i = pivot.childCount - 1; i >= 0; i--)
                {
                    Transform child = pivot.GetChild(i);
                    if (child != swing) child.SetParent(swing, true);
                }
            }

            Animator animator = GetOrAdd<Animator>(swing.gameObject);
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var arm = GetOrAdd<CatapultArmAnimator>(root);
            var so = new SerializedObject(arm);
            so.FindProperty("animator").objectReferenceValue = animator;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, CatapultPrefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void SetupEnemyPrefab(string path, RuntimeAnimatorController controller)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform visual = root.transform.Find("Visual");
            if (visual == null)
            {
                visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = root.transform.GetChild(i);
                    if (child != visual) child.SetParent(visual, true);
                }
            }

            Animator animator = GetOrAdd<Animator>(visual.gameObject);
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var enemyAnimator = GetOrAdd<EnemyAnimator>(root);
            var so = new SerializedObject(enemyAnimator);
            so.FindProperty("animator").objectReferenceValue = animator;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
}
#endif
