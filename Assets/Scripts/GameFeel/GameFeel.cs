using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Screen shake si hitstop (Sprint 3) — leaga loviturile din nivel de efectele de "feel".
///
///   - lovitura proiectilului: tremur proportional cu forta impactului (viteza x masa);
///     la loviturile puternice si o scurta pauza (hitstop)
///   - blocuri grele care cad, blocuri sparte, inamici doborati: tremur mic
///   - explozia butoiului: tremur mare + hitstop
///   - ultima tinta distrusa: slow-motion
///
/// Se creeaza singur in fiecare nivel care are catapulta (nu trebuie pus in scena).
/// Daca vreti alte valori pe un nivel, puneti un GameFeel in scena si modificati-l acolo.
/// </summary>
public class GameFeel : MonoBehaviour
{
    [Header("Tremur la impact")]
    [Tooltip("Sub aceasta forta (viteza x masa) impactul nu misca camera.")]
    [SerializeField, Min(0f)] private float minImpactForce = 8f;
    [Tooltip("De la aceasta forta in sus tremurul e maxim.")]
    [SerializeField, Min(0.1f)] private float fullImpactForce = 90f;
    [SerializeField, Range(0f, 1f)] private float projectileImpactTrauma = 0.6f;
    [Tooltip("Blocurile care se lovesc intre ele (ex. turnul care se prabuseste) tremura mai putin.")]
    [SerializeField, Range(0f, 1f)] private float blockImpactTrauma = 0.3f;
    [SerializeField, Range(0f, 1f)] private float blockBreakTrauma = 0.08f;
    [SerializeField, Range(0f, 1f)] private float targetDestroyedTrauma = 0.15f;

    [Header("Hitstop")]
    [Tooltip("Proiectilul trebuie sa loveasca cel putin cu aceasta forta pentru hitstop.")]
    [SerializeField, Min(0f)] private float hitStopForce = 40f;
    [SerializeField, Range(0f, 0.3f)] private float hitStopDuration = 0.07f;
    [SerializeField, Min(0f)] private float hitStopCooldown = 0.4f;

    [Header("Explozie")]
    [SerializeField, Range(0f, 1f)] private float explosionTrauma = 0.75f;
    [SerializeField, Range(0f, 0.3f)] private float explosionHitStop = 0.09f;

    [Header("Slow-motion la ultima tinta")]
    [SerializeField] private bool slowMotionOnLastTarget = true;
    [SerializeField, Range(0.05f, 1f)] private float slowMotionScale = 0.25f;
    [Tooltip("Secunde (timp real) cat tine slow-motion-ul, inainte de revenire.")]
    [SerializeField, Min(0f)] private float slowMotionDuration = 1.1f;
    [SerializeField, Min(0f)] private float slowMotionRecover = 0.4f;

    [Header("Inceput de nivel")]
    [Tooltip("Blocurile se aseaza la inceput; impacturile din aceasta perioada sunt ignorate.")]
    [SerializeField, Min(0f)] private float ignoreImpactsAfterLoad = 1f;

    public CameraShake Shake { get; private set; }
    public TimeEffects TimeFx { get; private set; }

    private int targetsAlive;
    private float lastHitStop = -10f;
    private float startTime;

    // ------------------------------------------------------------------ creare automata

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindFirstObjectByType<GameFeel>() != null) return;
        if (FindFirstObjectByType<ProjectileLauncher>() == null) return; // ex. meniu fara nivel
        new GameObject("GameFeel").AddComponent<GameFeel>();
    }

    // ------------------------------------------------------------------ legare

    private void Awake()
    {
        TimeFx = GetComponent<TimeEffects>();
        if (TimeFx == null) TimeFx = gameObject.AddComponent<TimeEffects>();

        Camera cam = Camera.main;
        if (cam != null)
        {
            Shake = cam.GetComponent<CameraShake>();
            if (Shake == null) Shake = cam.gameObject.AddComponent<CameraShake>();
        }
    }

    private void Start()
    {
        startTime = Time.unscaledTime;

        foreach (ProjectileLauncher launcher in FindObjectsByType<ProjectileLauncher>(FindObjectsSortMode.None))
            launcher.ProjectileLaunched += OnProjectileLaunched;

        foreach (PhysicsBlock block in FindObjectsByType<PhysicsBlock>(FindObjectsSortMode.None))
        {
            block.Broken += OnBlockBroken;
            ImpactFeedback.Attach(block.gameObject, this, false);
        }

        foreach (LevelTarget target in FindObjectsByType<LevelTarget>(FindObjectsSortMode.None))
        {
            target.Destroyed += OnTargetDestroyed;
            targetsAlive++;
        }

        if (GameManager.Instance != null) GameManager.Instance.StateChanged += OnStateChanged;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.StateChanged -= OnStateChanged;
    }

    private bool LevelPlaying => GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;

    private void OnProjectileLaunched(Projectile projectile)
    {
        if (projectile != null) ImpactFeedback.Attach(projectile.gameObject, this, true);
    }

    private void OnStateChanged(GameState state)
    {
        if (state != GameState.Playing && TimeFx != null) TimeFx.CancelAll();
    }

    // ------------------------------------------------------------------ evenimente

    /// <summary>Raportat de ImpactFeedback; force = viteza relativa x masa.</summary>
    public void ReportImpact(bool fromProjectile, float force)
    {
        if (Time.unscaledTime - startTime < ignoreImpactsAfterLoad || force < minImpactForce) return;

        float k = Mathf.InverseLerp(minImpactForce, fullImpactForce, force);
        AddTrauma((fromProjectile ? projectileImpactTrauma : blockImpactTrauma) * k);

        if (fromProjectile && force >= hitStopForce) TryHitStop(hitStopDuration);
    }

    public void ReportExplosion()
    {
        AddTrauma(explosionTrauma);
        TryHitStop(explosionHitStop);
    }

    private void OnBlockBroken(PhysicsBlock block)
    {
        block.Broken -= OnBlockBroken;
        AddTrauma(blockBreakTrauma);
    }

    private void OnTargetDestroyed(LevelTarget target)
    {
        target.Destroyed -= OnTargetDestroyed;
        targetsAlive = Mathf.Max(0, targetsAlive - 1);
        if (!gameObject.scene.isLoaded) return; // descarcarea scenei

        AddTrauma(targetDestroyedTrauma);
        if (targetsAlive == 0 && slowMotionOnLastTarget && LevelPlaying && TimeFx != null)
            TimeFx.SlowMotion(slowMotionScale, slowMotionDuration, slowMotionRecover);
    }

    private void AddTrauma(float amount)
    {
        if (Shake != null && LevelPlaying) Shake.AddTrauma(amount);
    }

    private void TryHitStop(float duration)
    {
        if (TimeFx == null || !LevelPlaying || Time.unscaledTime - lastHitStop < hitStopCooldown) return;
        lastHitStop = Time.unscaledTime;
        TimeFx.HitStop(duration);
    }
}
