using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Screen shake (Sprint 3) — tremurul camerei, bazat pe "trauma" (0..1).
///
/// AddTrauma(x) adauga trauma; tremurul e proportional cu trauma^2 si scade in timp.
/// Offset-ul se aplica dupa CameraFollow (LateUpdate cu ordine mare) si se scoate
/// imediat dupa randare, deci CameraFollow si tintirea cu mouse-ul vad mereu pozitia
/// reala a camerei. Ca marginea fundalului sa nu apara, camera face un zoom mic
/// exact cat e nevoie pentru offset-ul curent.
///
/// Merge si cu timpul oprit (hitstop / slow-motion), pentru ca foloseste timpul real.
/// GameFeel il adauga automat pe Main Camera.
/// </summary>
[DefaultExecutionOrder(1000)]
[RequireComponent(typeof(Camera))]
public class CameraShake : MonoBehaviour
{
    [Tooltip("Deplasarea maxima a camerei (unitati world) la trauma 1.")]
    [SerializeField, Min(0f)] private float maxOffset = 0.35f;
    [Tooltip("Cat de repede tremura (zgomot Perlin).")]
    [SerializeField, Min(0.1f)] private float frequency = 22f;
    [Tooltip("Cata trauma dispare pe secunda.")]
    [SerializeField, Min(0.01f)] private float traumaDecay = 1.6f;
    [Tooltip("Zoom-ul compenseaza deplasarea, ca sa nu se vada marginea fundalului.")]
    [SerializeField] private bool compensateWithZoom = true;

    public float Trauma { get; private set; }

    private Camera cam;
    private Vector3 appliedOffset;
    private float appliedZoom;
    private bool applied;
    private float seed;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        seed = Random.Range(0f, 1000f);
    }

    private void OnEnable()
    {
        RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
        Camera.onPostRender += OnPostRenderCallback;
    }

    private void OnDisable()
    {
        RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
        Camera.onPostRender -= OnPostRenderCallback;
        Restore();
    }

    /// <summary>Adauga trauma (0..1). Loviturile mici ~0.1, explozia ~0.75.</summary>
    public void AddTrauma(float amount)
    {
        if (amount > 0f) Trauma = Mathf.Clamp01(Trauma + amount);
    }

    private void LateUpdate()
    {
        Restore(); // daca frame-ul trecut nu s-a randat
        if (Trauma <= 0f) return;

        float t = Time.unscaledTime * frequency;
        float shake = Trauma * Trauma;
        Vector2 offset = new Vector2(
            Mathf.PerlinNoise(seed, t) * 2f - 1f,
            Mathf.PerlinNoise(seed + 37.1f, t) * 2f - 1f) * (maxOffset * shake);

        float zoom = 0f;
        if (compensateWithZoom && cam.orthographic)
        {
            zoom = Mathf.Max(Mathf.Abs(offset.x) / Mathf.Max(0.01f, cam.aspect), Mathf.Abs(offset.y));
            zoom = Mathf.Min(zoom, cam.orthographicSize * 0.5f);
            cam.orthographicSize -= zoom;
        }

        appliedOffset = offset;
        appliedZoom = zoom;
        applied = true;
        transform.position += appliedOffset;

        Trauma = Mathf.Max(0f, Trauma - traumaDecay * Time.unscaledDeltaTime);
    }

    private void Restore()
    {
        if (!applied) return;
        applied = false;
        transform.position -= appliedOffset;
        if (cam != null) cam.orthographicSize += appliedZoom;
    }

    private void OnEndCameraRendering(ScriptableRenderContext context, Camera rendered)
    {
        if (rendered == cam) Restore();
    }

    private void OnPostRenderCallback(Camera rendered)
    {
        if (rendered == cam) Restore();
    }
}
