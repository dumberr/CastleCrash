using UnityEngine;

/// <summary>
/// Hitstop si slow-motion (Sprint 3) — singurul loc care modifica Time.timeScale pentru efecte.
///
///   HitStop(durata)                   — timpul aproape se opreste cateva sutimi de secunda
///   SlowMotion(scala, durata, revenire) — timpul merge mai incet, apoi revine lin la normal
///
/// Duratele sunt in timp real. Fizica ramane fluida pentru ca Time.fixedDeltaTime e scalat
/// odata cu timeScale. Daca altcineva schimba timeScale (meniul de pauza), efectele se
/// anuleaza si timpul ramane cum l-a lasat acela.
/// </summary>
public class TimeEffects : MonoBehaviour
{
    [Tooltip("timeScale in timpul hitstop-ului (0 ar bloca input-ul care verifica pauza).")]
    [SerializeField, Range(0.001f, 0.2f)] private float hitStopScale = 0.02f;

    private static float defaultFixedDeltaTime = -1f;

    public bool IsActive => managing;

    private float hitStopUntil;
    private float slowStart, slowEnd, slowRecover, slowScale = 1f;
    private float applied = 1f;
    private bool managing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => defaultFixedDeltaTime = -1f;

    private void Awake()
    {
        if (defaultFixedDeltaTime < 0f) defaultFixedDeltaTime = Time.fixedDeltaTime;
    }

    public void HitStop(float duration)
    {
        if (duration <= 0f || !CanStart()) return;
        hitStopUntil = Mathf.Max(hitStopUntil, Time.unscaledTime + duration);
        Tick();
    }

    public void SlowMotion(float scale, float duration, float recover)
    {
        if (duration <= 0f || !CanStart()) return;
        slowScale = Mathf.Clamp(scale, 0.05f, 1f);
        slowStart = Time.unscaledTime;
        slowEnd = slowStart + duration;
        slowRecover = Mathf.Max(0f, recover);
        Tick();
    }

    /// <summary>Opreste toate efectele si readuce timpul la normal (daca il controlam noi).</summary>
    public void CancelAll()
    {
        hitStopUntil = 0f;
        slowEnd = slowRecover = 0f;
        if (managing && Mathf.Approximately(Time.timeScale, applied)) Apply(1f);
        StopManaging();
    }

    // Nu pornim efecte peste pauza (timeScale 0) sau peste alt sistem care tine timpul.
    private bool CanStart() => managing || Mathf.Approximately(Time.timeScale, 1f);

    private void Update() => Tick();

    private void Tick()
    {
        if (managing && !Mathf.Approximately(Time.timeScale, applied))
        {
            // Pauza sau restart: altcineva a preluat timpul.
            hitStopUntil = 0f;
            slowEnd = slowRecover = 0f;
            StopManaging();
            return;
        }

        float now = Time.unscaledTime;
        float target = 1f;

        if (now < slowEnd)
        {
            target = slowScale;
        }
        else if (slowRecover > 0f && now < slowEnd + slowRecover)
        {
            float k = (now - slowEnd) / slowRecover;
            target = Mathf.Lerp(slowScale, 1f, k * k * (3f - 2f * k));
        }

        if (now < hitStopUntil) target = Mathf.Min(target, hitStopScale);

        if (!managing && Mathf.Approximately(target, 1f)) return;

        managing = true;
        Apply(target);
        if (Mathf.Approximately(target, 1f)) StopManaging();
    }

    private void Apply(float scale)
    {
        applied = scale;
        Time.timeScale = scale;
        Time.fixedDeltaTime = defaultFixedDeltaTime * Mathf.Max(scale, 0.01f);
    }

    private void StopManaging()
    {
        managing = false;
        if (defaultFixedDeltaTime > 0f) Time.fixedDeltaTime = defaultFixedDeltaTime;
    }

    private void OnDestroy()
    {
        if (managing && Mathf.Approximately(Time.timeScale, applied)) Time.timeScale = 1f;
        StopManaging();
    }
}
