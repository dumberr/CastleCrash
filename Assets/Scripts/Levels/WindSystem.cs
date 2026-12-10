using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(GameManager))]
public class WindSystem : MonoBehaviour
{
    [SerializeField, Min(0f)] private float strongWind = 3f;
    [SerializeField, Range(0f, 0.5f)] private float jitter = 0.2f;
    [Header("Indicator")]
    [SerializeField] private Sprite arrowSprite;
    [SerializeField] private Vector2 indicatorPosition = new(637f, 310f);
    [SerializeField, Min(1f)] private float arrowHeight = 34f;
    [SerializeField, Min(0)] private int arrowGap = 2;
    [SerializeField] private Color panelColor = new(0.15f, 0.15f, 0.2f, 0.6f);

    public float Wind { get; private set; }
    public float MaxWind { get; private set; }

    private readonly List<Projectile> flying = new();
    private readonly ShuffleBag<float> bag = new();
    private ProjectileLauncher launcher;
    private readonly List<Image> arrows = new();
    private Canvas canvas;
    private RectTransform panel;
    private float lastScale;

    private void Awake()
    {
        foreach (float step in new[] { -1f, -0.5f, 0f, 0.5f, 1f }) bag.Add(step);
    }

    private void Start()
    {
        GameManager game = GetComponent<GameManager>();
        MaxWind = game.CurrentLevel != null ? game.CurrentLevel.MaxWind : 0f;

        launcher = FindFirstObjectByType<ProjectileLauncher>();
        if (launcher != null)
        {
            launcher.ProjectileLaunched += OnLaunched;
            launcher.ProjectileFinished += OnFinished;
        }

        CreateIndicator();
        Roll();
    }

    private void OnDestroy()
    {
        if (launcher == null) return;
        launcher.ProjectileLaunched -= OnLaunched;
        launcher.ProjectileFinished -= OnFinished;
    }

    private void OnFinished(Projectile p) => Roll(); // dupa lovitura

    private void Roll()
    {
        float step = bag.Next();
        float k = Mathf.Approximately(step, 0f) ? 0f : step * Random.Range(1f - jitter, 1f + jitter);
        Wind = Mathf.Clamp(k * MaxWind, -MaxWind, MaxWind);
        UpdateIndicator();
    }

    private void OnLaunched(Projectile p)
    {
        if (!Mathf.Approximately(Wind, 0f)) flying.Add(p);
    }

    private void FixedUpdate()
    {
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            Projectile p = flying[i];
            if (p == null || p.IsFinished) { flying.RemoveAt(i); continue; }
            if (p.Body.simulated) p.Body.AddForce(new Vector2(Wind, 0f), ForceMode2D.Force); // masa conteaza
        }
    }

    private void CreateIndicator()
    {
        canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null || arrowSprite == null) return;

        var go = new GameObject("WindIndicator", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvas.transform, false);
        panel = (RectTransform)go.transform;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = indicatorPosition;
        go.GetComponent<Image>().color = panelColor;

        for (int i = 0; i < 3; i++)
        {
            var a = new GameObject("Arrow" + (i + 1), typeof(RectTransform), typeof(Image));
            a.transform.SetParent(panel, false);
            var img = a.GetComponent<Image>();
            img.sprite = arrowSprite;
            img.raycastTarget = false;
            arrows.Add(img);
        }
        UpdateIndicator();
    }

    private void LateUpdate()
    {
        if (canvas != null && !Mathf.Approximately(canvas.scaleFactor, lastScale)) UpdateIndicator(); // rezolutie
    }

    private void UpdateIndicator()
    {
        if (arrows.Count == 0) return;
        lastScale = canvas.scaleFactor;

        Vector2 tex = arrowSprite.rect.size;
        float screenPx = Mathf.Max(1f, Mathf.Round(arrowHeight * lastScale / tex.y)); // pixeli intregi
        float u = screenPx / lastScale;
        float step = (tex.x + arrowGap) * u;
        panel.sizeDelta = new Vector2((3f * tex.x + 2f * arrowGap + 6f) * u, (tex.y + 6f) * u);

        int count = Mathf.Abs(Wind) < 0.05f ? 0 : Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(Wind) / strongWind * 3f), 1, 3);
        float dir = Wind >= 0f ? 1f : -1f;
        float start = -(count - 1) * step / 2f;
        for (int i = 0; i < arrows.Count; i++)
        {
            bool on = i < count;
            arrows[i].enabled = on;
            if (!on) continue;
            var rt = arrows[i].rectTransform;
            rt.sizeDelta = tex * u;
            rt.anchoredPosition = new Vector2(start + i * step, 0f);
            rt.localScale = new Vector3(dir, 1f, 1f);
        }
    }
}
