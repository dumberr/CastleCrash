using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SimpleUI : MonoBehaviour
{
    public CatapultAiming catapult;
    public LimitedProjectiles ammo;
    public Slider powerSlider;
    public TMP_Text ammoText;

    private TMP_Text targetsText;
    private readonly List<Image> starIcons = new List<Image>();
    private readonly List<Image> ammoIcons = new List<Image>();

    private static readonly Color StarOn = new Color(1f, 0.84f, 0.15f, 1f);
    private static readonly Color StarOff = new Color(0.25f, 0.25f, 0.30f, 0.85f);
    private static readonly Color AmmoOn = new Color(0.85f, 0.85f, 0.90f, 1f);
    private static readonly Color AmmoOff = new Color(0.25f, 0.25f, 0.30f, 0.35f);

    void Start()
    {
        if (catapult == null) catapult = FindFirstObjectByType<CatapultAiming>();
        if (ammo == null) ammo = FindFirstObjectByType<LimitedProjectiles>();

        SetupCanvasScaler();
        BuildHUD();
    }

    void SetupCanvasScaler()
    {
        var scaler = GetComponentInParent<CanvasScaler>();
        if (scaler == null) return;

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    void BuildHUD()
    {
        // Panou compact in dreapta-jos, adaptat automat la rezolutie
        var panel = new GameObject("GameplayHUDPanel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        panel.transform.SetParent(transform, false);
        panel.transform.SetAsFirstSibling(); // Sta sub meniuri (MainMenu / Pause / End)

        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-340f, 24f);
        rt.sizeDelta = new Vector2(270f, 145f);

        panel.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.12f, 0.72f);

        var vLayout = panel.GetComponent<VerticalLayoutGroup>();
        vLayout.padding = new RectOffset(14, 14, 10, 10);
        vLayout.spacing = 8;
        vLayout.childAlignment = TextAnchor.MiddleLeft;
        vLayout.childControlWidth = false;
        vLayout.childControlHeight = false;

        // 1. Randul cu Tinte ramase
        Transform targetsRow = CreateRow(panel.transform, "TargetsRow", 240, 32, 10);
        CreateTargetIcon(targetsRow);
        targetsText = CreateLabel(targetsRow, "Tinte: 0 / 0", 22, Color.white, 190, 30);

        // 2. Randul cu Stele in timp real
        Transform starsRow = CreateRow(panel.transform, "StarsRow", 240, 32, 14);
        CreateLabel(starsRow, "Stele:", 20, new Color(0.9f, 0.9f, 0.9f), 70, 28);
        for (int i = 0; i < 3; i++)
        {
            var star = new GameObject("Star_" + i, typeof(RectTransform), typeof(Image));
            star.transform.SetParent(starsRow, false);
            var sRt = star.GetComponent<RectTransform>();
            sRt.sizeDelta = new Vector2(20, 20);
            sRt.localRotation = Quaternion.Euler(0, 0, 45);
            var img = star.GetComponent<Image>();
            img.color = StarOff;
            starIcons.Add(img);
        }

        // 3. Randul cu Proiectile ramase (iconite)
        Transform ammoRow = CreateRow(panel.transform, "AmmoIconsRow", 240, 32, 8);
        CreateLabel(ammoRow, "Munitie:", 18, new Color(0.9f, 0.9f, 0.9f), 85, 28);
        int maxAmmo = ammo != null ? ammo.MaxProjectiles : 3;
        for (int i = 0; i < maxAmmo; i++)
        {
            var icon = new GameObject("AmmoIcon_" + i, typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(ammoRow, false);
            var aRt = icon.GetComponent<RectTransform>();
            aRt.sizeDelta = new Vector2(20, 20);
            var img = icon.GetComponent<Image>();
            img.color = AmmoOn;
            ammoIcons.Add(img);
        }
    }

    void Update()
    {
        if (catapult != null && powerSlider != null)
            powerSlider.value = catapult.NormalizedPower;

        if (ammo != null)
        {
            int remaining = ammo.RemainingProjectiles;
            if (ammoText != null)
                ammoText.text = "Proiectile: " + remaining;

            for (int i = 0; i < ammoIcons.Count; i++)
                ammoIcons[i].color = i < remaining ? AmmoOn : AmmoOff;
        }

        if (GameManager.Instance != null)
        {
            if (targetsText != null)
                targetsText.text = $"Tinte: {GameManager.Instance.TargetsRemaining} / {GameManager.Instance.TargetsTotal}";

            int currentScore = GameManager.Instance.Score != null ? GameManager.Instance.Score.Score : 0;
            int liveStars = 0;
            if (GameManager.Instance.CurrentLevel != null && currentScore > 0)
                liveStars = GameManager.Instance.CurrentLevel.StarsFor(currentScore, true);

            for (int i = 0; i < starIcons.Count; i++)
                starIcons[i].color = i < liveStars ? StarOn : StarOff;
        }
    }

    Transform CreateRow(Transform parent, string name, float w, float h, float spacing)
    {
        var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(parent, false);
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
        var hl = row.GetComponent<HorizontalLayoutGroup>();
        hl.spacing = spacing;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = false;
        hl.childControlHeight = false;
        return row.transform;
    }

    void CreateTargetIcon(Transform parent)
    {
        var outer = new GameObject("TargetIcon", typeof(RectTransform), typeof(Image));
        outer.transform.SetParent(parent, false);
        outer.GetComponent<RectTransform>().sizeDelta = new Vector2(22, 22);
        outer.GetComponent<Image>().color = new Color(0.9f, 0.25f, 0.2f);

        var inner = new GameObject("Inner", typeof(RectTransform), typeof(Image));
        inner.transform.SetParent(outer.transform, false);
        inner.GetComponent<RectTransform>().sizeDelta = new Vector2(10, 10);
        inner.GetComponent<Image>().color = Color.white;
    }

    TMP_Text CreateLabel(Transform parent, string text, float size, Color color, float w, float h)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        return tmp;
    }
}