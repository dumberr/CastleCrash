using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class GameScreensUI : MonoBehaviour
{
    private static bool skipMenuOnce = false;
    private static bool introShown = false;

    private GameObject storyIntroPanel;
    private GameObject storyEndingPanel;
    private TMP_Text endingStatsText;

    private GameObject mainMenuPanel;
    private GameObject levelSelectPanel;
    private Transform levelsRow;

    private GameObject endPanel;
    private TMP_Text endTitleText;
    private TMP_Text endInfoText;
    private GameObject nextBtnObj;

    private CatapultAiming aiming;

    void Start()
    {
        var oldPlaceholder = FindFirstObjectByType<LevelEndPlaceholder>();
        if (oldPlaceholder != null) oldPlaceholder.enabled = false;

        aiming = FindFirstObjectByType<CatapultAiming>();

        BuildMainMenu();
        BuildLevelSelect();
        BuildEndScreen();
        BuildStoryIntro();
        BuildStoryEnding();

        if (GameManager.Instance != null)
            GameManager.Instance.LevelEnded += OnLevelEnded;

        if (skipMenuOnce)
        {
            skipMenuOnce = false;
            mainMenuPanel.SetActive(false);
        }
        else if (!introShown)
        {
            introShown = true;
            mainMenuPanel.SetActive(false);
            storyIntroPanel.SetActive(true);
            if (aiming != null) aiming.InputEnabled = false;
        }
        else
        {
            mainMenuPanel.SetActive(true);
            if (aiming != null) aiming.InputEnabled = false;
        }
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.LevelEnded -= OnLevelEnded;
    }

    void BuildMainMenu()
    {
        mainMenuPanel = CreateBackdrop("MainMenuPanel");
        Transform box = CreateBox(mainMenuPanel.transform, 460, 445);

        CreateText(box, "CASTLE CRASH", 44, Color.white, 420, 70);

        CreateButton(box, "PLAY", new Color(0.2f, 0.65f, 0.25f), () =>
        {
            mainMenuPanel.SetActive(false);
            if (aiming != null) aiming.InputEnabled = true;
        });

        CreateButton(box, "LEVELS", new Color(0.2f, 0.45f, 0.8f), () =>
        {
            mainMenuPanel.SetActive(false);
            RefreshLevelSelect();
            levelSelectPanel.SetActive(true);
        });

        CreateButton(box, "POVESTE", new Color(0.6f, 0.42f, 0.15f), () =>
        {
            mainMenuPanel.SetActive(false);
            storyIntroPanel.SetActive(true);
        });

        CreateButton(box, "QUIT", new Color(0.75f, 0.25f, 0.2f), () =>
        {
            Application.Quit();
            Debug.Log("Quit apasat (inchide jocul in Build).");
        });
    }

    void BuildLevelSelect()
    {
        levelSelectPanel = CreateBackdrop("LevelSelectPanel");
        Transform box = CreateBox(levelSelectPanel.transform, 720, 460);

        CreateText(box, "ALEGE NIVELUL", 36, new Color(1f, 0.85f, 0.2f), 600, 55);

        var rowGo = new GameObject("LevelsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        rowGo.transform.SetParent(box, false);
        rowGo.GetComponent<RectTransform>().sizeDelta = new Vector2(660, 240);

        var rowLayout = rowGo.GetComponent<HorizontalLayoutGroup>();
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.spacing = 18;
        rowLayout.childControlWidth = false;
        rowLayout.childControlHeight = false;
        levelsRow = rowGo.transform;

        CreateButton(box, "BACK", new Color(0.45f, 0.45f, 0.5f), () =>
        {
            levelSelectPanel.SetActive(false);
            mainMenuPanel.SetActive(true);
        });

        levelSelectPanel.SetActive(false);
    }

    void RefreshLevelSelect()
    {
        for (int i = levelsRow.childCount - 1; i >= 0; i--)
            Destroy(levelsRow.GetChild(i).gameObject);

        LevelCatalog catalog = GameManager.Instance != null ? GameManager.Instance.Catalog : null;
        if (catalog == null || catalog.Count == 0)
        {
            CreateText(levelsRow, "Nu exista niveluri in LevelCatalog.", 22, Color.white, 500, 60);
            return;
        }

        for (int i = 0; i < catalog.Count; i++)
        {
            LevelData level = catalog.Get(i);
            if (level == null) continue;

            bool unlocked = LevelProgression.IsUnlocked(catalog, i);
            int stars = LevelProgression.GetBestStars(level);
            int bestScore = LevelProgression.GetBestScore(level);

            CreateLevelCard(level, unlocked, stars, bestScore);
        }
    }

    void CreateLevelCard(LevelData level, bool unlocked, int stars, int bestScore)
    {
        var card = new GameObject(level.DisplayName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(VerticalLayoutGroup));
        card.transform.SetParent(levelsRow, false);
        card.GetComponent<RectTransform>().sizeDelta = new Vector2(195, 220);

        var img = card.GetComponent<Image>();
        img.color = unlocked ? new Color(0.22f, 0.34f, 0.48f, 1f) : new Color(0.22f, 0.22f, 0.25f, 0.9f);

        var layout = card.GetComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 10;
        layout.padding = new RectOffset(10, 10, 14, 14);
        layout.childControlWidth = false;
        layout.childControlHeight = false;

        CreateText(card.transform, level.DisplayName, 24, unlocked ? Color.white : new Color(0.6f, 0.6f, 0.6f), 175, 34);

        var btn = card.GetComponent<Button>();
        btn.interactable = unlocked;

        if (unlocked)
        {
            CreateStarsRow(card.transform, stars);
            CreateText(card.transform, $"Stele: {stars} / 3", 18, new Color(1f, 0.85f, 0.2f), 175, 26);
            string recordText = bestScore > 0 ? $"Record: {bestScore}" : "Record: -";
            CreateText(card.transform, recordText, 18, Color.white, 175, 28);

            string targetScene = level.SceneName;
            btn.onClick.AddListener(() =>
            {
                if (SceneManager.GetActiveScene().name == targetScene)
                {
                    levelSelectPanel.SetActive(false);
                    if (aiming != null) aiming.InputEnabled = true;
                }
                else
                {
                    skipMenuOnce = true;
                    GameManager.LoadScene(targetScene);
                }
            });
        }
        else
        {
            CreatePadlockIcon(card.transform);
            CreateText(card.transform, "BLOCAT", 18, new Color(0.7f, 0.7f, 0.7f), 175, 28);
        }
    }

    void CreateStarsRow(Transform parent, int earnedStars)
    {
        var row = new GameObject("StarsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(parent, false);
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(140, 32);

        var hl = row.GetComponent<HorizontalLayoutGroup>();
        hl.childAlignment = TextAnchor.MiddleCenter;
        hl.spacing = 14;
        hl.childControlWidth = false;
        hl.childControlHeight = false;

        for (int i = 0; i < 3; i++)
        {
            var star = new GameObject("Star" + i, typeof(RectTransform), typeof(Image));
            star.transform.SetParent(row.transform, false);
            var rt = star.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(20, 20);
            rt.localRotation = Quaternion.Euler(0, 0, 45);
            star.GetComponent<Image>().color = i < earnedStars
                ? new Color(1f, 0.82f, 0.15f)
                : new Color(0.12f, 0.15f, 0.2f);
        }
    }

    void CreatePadlockIcon(Transform parent)
    {
        var icon = new GameObject("Padlock", typeof(RectTransform));
        icon.transform.SetParent(parent, false);
        icon.GetComponent<RectTransform>().sizeDelta = new Vector2(54, 62);

        // Toarta lacatului (sus)
        var shackle = new GameObject("Shackle", typeof(RectTransform), typeof(Image));
        shackle.transform.SetParent(icon.transform, false);
        var sRt = shackle.GetComponent<RectTransform>();
        sRt.sizeDelta = new Vector2(28, 24);
        sRt.anchoredPosition = new Vector2(0, 14);
        shackle.GetComponent<Image>().color = new Color(0.65f, 0.65f, 0.7f);

        // Gaura din toarta
        var hole = new GameObject("ShackleHole", typeof(RectTransform), typeof(Image));
        hole.transform.SetParent(shackle.transform, false);
        var hRt = hole.GetComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(16, 16);
        hRt.anchoredPosition = new Vector2(0, -3);
        hole.GetComponent<Image>().color = new Color(0.22f, 0.22f, 0.25f);

        // Corpul lacatului (jos)
        var body = new GameObject("Body", typeof(RectTransform), typeof(Image));
        body.transform.SetParent(icon.transform, false);
        var bRt = body.GetComponent<RectTransform>();
        bRt.sizeDelta = new Vector2(44, 34);
        bRt.anchoredPosition = new Vector2(0, -10);
        body.GetComponent<Image>().color = new Color(0.75f, 0.6f, 0.2f);

        // Gaura cheii
        var keyhole = new GameObject("Keyhole", typeof(RectTransform), typeof(Image));
        keyhole.transform.SetParent(body.transform, false);
        var kRt = keyhole.GetComponent<RectTransform>();
        kRt.sizeDelta = new Vector2(8, 12);
        kRt.anchoredPosition = new Vector2(0, -1);
        keyhole.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.18f);
    }

    void BuildEndScreen()
    {
        endPanel = CreateBackdrop("LevelEndPanel");
        Transform box = CreateBox(endPanel.transform, 480, 400);

        endTitleText = CreateText(box, "LEVEL COMPLETE!", 38, Color.yellow, 440, 60);
        endInfoText = CreateText(box, "Scor: 0", 28, Color.white, 440, 75);

        nextBtnObj = CreateButton(box, "Next", new Color(0.2f, 0.65f, 0.25f), () =>
        {
            skipMenuOnce = true;
            if (GameManager.Instance != null) GameManager.Instance.LoadNextLevel();
        });

        CreateButton(box, "Retry", new Color(0.2f, 0.5f, 0.8f), () =>
        {
            skipMenuOnce = true;
            if (GameManager.Instance != null) GameManager.Instance.Retry();
        });

        CreateButton(box, "Menu", new Color(0.55f, 0.35f, 0.2f), () =>
        {
            skipMenuOnce = false;
            if (GameManager.Instance != null) GameManager.Instance.Retry();
        });

        endPanel.SetActive(false);
    }

    void BuildStoryIntro()
    {
        storyIntroPanel = CreateBackdrop("StoryIntroPanel");
        storyIntroPanel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.92f);
        Transform box = CreateBox(storyIntroPanel.transform, 900, 620);

        CreateText(box, "REGELE NEBUN", 34, new Color(1f, 0.82f, 0.2f), 820, 48);
        CreateStoryImage(box, "Story/Intro_MadKing", 760, 340);

        var storyTxt = CreateText(
            box,
            "Regele Nebun a ridicat fortarete din piatra pe stancile furtunii si rade de tot regatul.\n" +
            "Pregateste catapulta, gaseste punctele slabe si darama-i castelele unul cate unul!",
            21, new Color(0.92f, 0.92f, 0.92f), 800, 82);
        storyTxt.fontStyle = FontStyles.Normal;

        CreateButton(box, "CONTINUA", new Color(0.2f, 0.65f, 0.25f), () =>
        {
            storyIntroPanel.SetActive(false);
            mainMenuPanel.SetActive(true);
        });

        storyIntroPanel.SetActive(false);
    }

    void BuildStoryEnding()
    {
        storyEndingPanel = CreateBackdrop("StoryEndingPanel");
        storyEndingPanel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.92f);
        Transform box = CreateBox(storyEndingPanel.transform, 900, 660);

        CreateText(box, "VICTORIE! CADEREA REGELUI NEBUN", 32, new Color(1f, 0.85f, 0.2f), 840, 48);
        CreateStoryImage(box, "Story/Ending_Victory", 760, 330);

        var storyTxt = CreateText(
            box,
            "Ultima fortareata s-a prabusit sub loviturile catapultei!\n" +
            "Coroana Regelui Nebun zace printre ruine, iar regatul este in sfarsit liber.",
            21, new Color(0.92f, 0.92f, 0.92f), 800, 74);
        storyTxt.fontStyle = FontStyles.Normal;

        endingStatsText = CreateText(box, "Scor final: 0  |  Stele: 3 / 3", 24, Color.white, 600, 34);

        var btnRow = new GameObject("ButtonsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        btnRow.transform.SetParent(box, false);
        btnRow.GetComponent<RectTransform>().sizeDelta = new Vector2(520, 56);
        var hl = btnRow.GetComponent<HorizontalLayoutGroup>();
        hl.childAlignment = TextAnchor.MiddleCenter;
        hl.spacing = 24;
        hl.childControlWidth = false;
        hl.childControlHeight = false;

        CreateButton(btnRow.transform, "REJOACA", new Color(0.2f, 0.5f, 0.8f), () =>
        {
            skipMenuOnce = true;
            if (GameManager.Instance != null) GameManager.Instance.Retry();
        });

        CreateButton(btnRow.transform, "MENIU", new Color(0.55f, 0.35f, 0.2f), () =>
        {
            skipMenuOnce = false;
            if (GameManager.Instance != null) GameManager.Instance.GoToMainMenu();
        });

        storyEndingPanel.SetActive(false);
    }

    void CreateStoryImage(Transform parent, string resourcePath, float w, float h)
    {
        var frame = new GameObject("StoryImageFrame", typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(parent, false);
        frame.GetComponent<RectTransform>().sizeDelta = new Vector2(w + 8, h + 8);
        frame.GetComponent<Image>().color = new Color(0.75f, 0.6f, 0.2f, 0.9f);

        var imgGo = new GameObject("StoryImage", typeof(RectTransform), typeof(RawImage));
        imgGo.transform.SetParent(frame.transform, false);
        var rt = imgGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(w, h);

        var raw = imgGo.GetComponent<RawImage>();
        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex != null)
            raw.texture = tex;
        else
            raw.color = new Color(0.2f, 0.2f, 0.25f);
    }

    void OnLevelEnded(LevelResult r)
    {
        if (r.Won && GameManager.Instance != null && !GameManager.Instance.HasNextLevel)
        {
            storyEndingPanel.SetActive(true);
            endingStatsText.text = $"Scor final: {r.Score}  |  Stele: {r.Stars} / 3";
            return;
        }

        endPanel.SetActive(true);

        if (r.Won)
        {
            endTitleText.text = "LEVEL COMPLETE!";
            endTitleText.color = new Color(1f, 0.85f, 0.2f);
            endInfoText.text = $"Scor: {r.Score}\nStele: {r.Stars} / 3";
            nextBtnObj.SetActive(GameManager.Instance != null && GameManager.Instance.HasNextLevel);
        }
        else
        {
            endTitleText.text = "GAME OVER";
            endTitleText.color = new Color(1f, 0.35f, 0.35f);
            endInfoText.text = $"Scor: {r.Score}";
            nextBtnObj.SetActive(false);
        }
    }

    GameObject CreateBackdrop(string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);
        return go;
    }

    Transform CreateBox(Transform parent, float w, float h)
    {
        var box = new GameObject("Box", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        box.transform.SetParent(parent, false);
        box.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
        box.GetComponent<Image>().color = new Color(0.14f, 0.14f, 0.18f, 0.96f);

        var layout = box.GetComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 16;
        layout.padding = new RectOffset(25, 25, 25, 25);
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        return box.transform;
    }

    TMP_Text CreateText(Transform parent, string text, float size, Color color, float w, float h)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);

        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        return tmp;
    }

    GameObject CreateButton(Transform parent, string label, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(240, 52);
        go.GetComponent<Image>().color = bgColor;

        var btn = go.GetComponent<Button>();
        btn.onClick.AddListener(onClick);

        var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(go.transform, false);
        var txtRt = txtGo.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;

        var tmp = txtGo.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 24;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;

        return go;
    }
}