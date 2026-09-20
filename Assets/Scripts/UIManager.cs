using UnityEngine;
using UnityEngine.UI;

// Hypercasual UI manager for Do Not Fall .io.
// Creates & manages:
//   - Main Menu ("TAP TO START", Level Indicator, Skin Selector)
//   - HUD (Alive counter, Floor badge, Coins display, Mobile joystick, Jump button)
//   - Countdown (3-2-1-GO)
//   - Result / Game Over Modal (Victory/Defeat, Placement, Coins earned, Next/Retry button)
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Main Canvas")]
    public Canvas mainCanvas;

    [Header("HUD")]
    public Text aliveText;
    public Text floorText;
    public Image floorBadgeBg;
    public Text coinsText;
    public Button hudRetryButton;
    public Text countdownText;
    public VirtualJoystick joystick;
    public Button jumpButton;
    public bool showJumpButton = true;

    [Header("Main Menu")]
    public GameObject menuPanel;
    public Text menuLevelText;
    public Text skinNameText;
    public Button skinPrevBtn;
    public Button skinNextBtn;
    public Button skinActionBtn;
    public Text skinActionBtnText;
    public Button tapToStartBtn;

    [Header("Game Over Modal")]
    public GameObject gameOverPanel;
    public Text gameOverTitleText;
    public Text gameOverRankText;
    public Text gameOverCoinsText;
    public Button restartButton;
    public Text restartButtonText;

    private int previewSkinIndex = 0;

    void Awake()
    {
        Instance = this;
        if (mainCanvas == null)
        {
            SetupUI();
        }
    }

    private void SetupUI()
    {
        mainCanvas = FindObjectOfType<Canvas>();
        if (mainCanvas == null)
        {
            GameObject canvasObj = new GameObject("GameCanvas");
            mainCanvas = canvasObj.AddComponent<Canvas>();
            mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasObj.AddComponent<GraphicRaycaster>();

            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
        }

        Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (defaultFont == null) defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // 1. Top Alive Counter
        if (aliveText == null)
        {
            GameObject aliveObj = new GameObject("AliveBanner");
            aliveObj.transform.SetParent(mainCanvas.transform, false);

            Image bannerBg = aliveObj.AddComponent<Image>();
            bannerBg.color = new Color(0.1f, 0.15f, 0.25f, 0.85f);

            RectTransform rt = aliveObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0, -20);
            rt.sizeDelta = new Vector2(200, 45);

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(aliveObj.transform, false);
            aliveText = txtObj.AddComponent<Text>();
            aliveText.font = defaultFont;
            aliveText.fontSize = 22;
            aliveText.fontStyle = FontStyle.Bold;
            aliveText.alignment = TextAnchor.MiddleCenter;
            aliveText.color = Color.white;
            txtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 45);
        }

        // 1b. Floor Indicator Badge
        if (floorText == null)
        {
            GameObject floorObj = new GameObject("FloorBadge");
            floorObj.transform.SetParent(mainCanvas.transform, false);

            floorBadgeBg = floorObj.AddComponent<Image>();
            floorBadgeBg.color = new Color(0.15f, 0.55f, 0.25f, 0.9f);

            RectTransform frt = floorObj.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0.5f, 1f);
            frt.anchorMax = new Vector2(0.5f, 1f);
            frt.pivot = new Vector2(0.5f, 1f);
            frt.anchoredPosition = new Vector2(0, -70);
            frt.sizeDelta = new Vector2(150, 32);

            GameObject ftxtObj = new GameObject("Text");
            ftxtObj.transform.SetParent(floorObj.transform, false);
            floorText = ftxtObj.AddComponent<Text>();
            floorText.font = defaultFont;
            floorText.fontSize = 16;
            floorText.fontStyle = FontStyle.Bold;
            floorText.alignment = TextAnchor.MiddleCenter;
            floorText.color = Color.white;
            floorText.text = "FLOOR 1 / 3";
            ftxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(150, 32);
        }

        // 1c. Top Right Coins Counter
        if (coinsText == null)
        {
            GameObject coinObj = new GameObject("CoinsBadge");
            coinObj.transform.SetParent(mainCanvas.transform, false);

            Image cBg = coinObj.AddComponent<Image>();
            cBg.color = new Color(0.1f, 0.12f, 0.18f, 0.85f);

            RectTransform crt = coinObj.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(1f, 1f);
            crt.anchoredPosition = new Vector2(-20, -20);
            crt.sizeDelta = new Vector2(140, 45);

            GameObject cTxtObj = new GameObject("Text");
            cTxtObj.transform.SetParent(coinObj.transform, false);
            coinsText = cTxtObj.AddComponent<Text>();
            coinsText.font = defaultFont;
            coinsText.fontSize = 20;
            coinsText.fontStyle = FontStyle.Bold;
            coinsText.alignment = TextAnchor.MiddleCenter;
            coinsText.color = new Color(1f, 0.85f, 0.2f);
            coinsText.text = $"🪙 {SaveSystem.GetCoins()}";
            cTxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(140, 45);
        }

        // 1d. Top Left In-Game Retry Button
        if (hudRetryButton == null)
        {
            GameObject retryObj = new GameObject("HudRetryBtn");
            retryObj.transform.SetParent(mainCanvas.transform, false);

            Image rBg = retryObj.AddComponent<Image>();
            rBg.color = new Color(0.2f, 0.25f, 0.35f, 0.85f);
            hudRetryButton = retryObj.AddComponent<Button>();

            RectTransform rrt = retryObj.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0f, 1f);
            rrt.anchorMax = new Vector2(0f, 1f);
            rrt.pivot = new Vector2(0f, 1f);
            rrt.anchoredPosition = new Vector2(20, -20);
            rrt.sizeDelta = new Vector2(110, 45);

            GameObject rTxtObj = new GameObject("Text");
            rTxtObj.transform.SetParent(retryObj.transform, false);
            Text rTxt = rTxtObj.AddComponent<Text>();
            rTxt.font = defaultFont;
            rTxt.fontSize = 18;
            rTxt.fontStyle = FontStyle.Bold;
            rTxt.text = "🔄 RETRY";
            rTxt.alignment = TextAnchor.MiddleCenter;
            rTxt.color = Color.white;
            rTxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(110, 45);

            hudRetryButton.onClick.AddListener(() =>
            {
                GameManager.Instance?.RestartMatch();
            });
        }

        // 2. Countdown Display
        if (countdownText == null)
        {
            GameObject cdObj = new GameObject("CountdownText");
            cdObj.transform.SetParent(mainCanvas.transform, false);

            countdownText = cdObj.AddComponent<Text>();
            countdownText.font = defaultFont;
            countdownText.fontSize = 75;
            countdownText.fontStyle = FontStyle.Bold;
            countdownText.alignment = TextAnchor.MiddleCenter;
            countdownText.color = new Color(1f, 0.85f, 0.1f);

            Outline outline = cdObj.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, 0.8f);
            outline.effectDistance = new Vector2(3, -3);

            RectTransform rt = cdObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(400, 200);
            rt.anchoredPosition = Vector2.zero;
            countdownText.gameObject.SetActive(false);
        }

        // 3. Virtual Joystick
        if (joystick == null)
        {
            GameObject joyBgObj = new GameObject("VirtualJoystick");
            joyBgObj.transform.SetParent(mainCanvas.transform, false);

            Image joyBgImg = joyBgObj.AddComponent<Image>();
            joyBgImg.color = new Color(1f, 1f, 1f, 0.25f);

            RectTransform bgRt = joyBgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0, 0);
            bgRt.anchorMax = new Vector2(0, 0);
            bgRt.pivot = new Vector2(0.5f, 0.5f);
            bgRt.anchoredPosition = new Vector2(150, 150);
            bgRt.sizeDelta = new Vector2(150, 150);

            GameObject joyHandleObj = new GameObject("Handle");
            joyHandleObj.transform.SetParent(joyBgObj.transform, false);

            Image handleImg = joyHandleObj.AddComponent<Image>();
            handleImg.color = new Color(1f, 1f, 1f, 0.65f);

            RectTransform handleRt = joyHandleObj.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(65, 65);

            joystick = joyBgObj.AddComponent<VirtualJoystick>();
            joystick.background = bgRt;
            joystick.handle = handleRt;
            joystick.handleRange = 65f;
        }

        // 4. Main Menu Panel ("Tap to Start" & Skin Selector)
        SetupMainMenuUI(defaultFont);

        // 5. Game Over / Victory Modal
        SetupGameOverUI(defaultFont);
    }

    private void SetupMainMenuUI(Font defaultFont)
    {
        if (menuPanel != null) return;

        menuPanel = new GameObject("MainMenuPanel");
        menuPanel.transform.SetParent(mainCanvas.transform, false);

        RectTransform menuRt = menuPanel.AddComponent<RectTransform>();
        menuRt.anchorMin = Vector2.zero;
        menuRt.anchorMax = Vector2.one;
        menuRt.sizeDelta = Vector2.zero;

        // Level Title
        GameObject lvlObj = new GameObject("LevelTitle");
        lvlObj.transform.SetParent(menuPanel.transform, false);
        menuLevelText = lvlObj.AddComponent<Text>();
        menuLevelText.font = defaultFont;
        menuLevelText.fontSize = 32;
        menuLevelText.fontStyle = FontStyle.Bold;
        menuLevelText.alignment = TextAnchor.MiddleCenter;
        menuLevelText.color = new Color(1f, 0.9f, 0.3f);
        RectTransform lrt = lvlObj.GetComponent<RectTransform>();
        lrt.anchorMin = new Vector2(0.5f, 0.75f);
        lrt.anchorMax = new Vector2(0.5f, 0.75f);
        lrt.anchoredPosition = Vector2.zero;
        lrt.sizeDelta = new Vector2(300, 50);

        // Tap to Start Button
        GameObject tapObj = new GameObject("TapToStartBtn");
        tapObj.transform.SetParent(menuPanel.transform, false);
        Image tapImg = tapObj.AddComponent<Image>();
        tapImg.color = new Color(0.2f, 0.75f, 0.35f, 0.95f);
        tapToStartBtn = tapObj.AddComponent<Button>();

        RectTransform tapRt = tapObj.GetComponent<RectTransform>();
        tapRt.anchorMin = new Vector2(0.5f, 0.25f);
        tapRt.anchorMax = new Vector2(0.5f, 0.25f);
        tapRt.sizeDelta = new Vector2(260, 65);

        GameObject tapTxtObj = new GameObject("Text");
        tapTxtObj.transform.SetParent(tapObj.transform, false);
        Text tapTxt = tapTxtObj.AddComponent<Text>();
        tapTxt.font = defaultFont;
        tapTxt.fontSize = 26;
        tapTxt.fontStyle = FontStyle.Bold;
        tapTxt.text = "TAP TO START";
        tapTxt.alignment = TextAnchor.MiddleCenter;
        tapTxt.color = Color.white;
        tapTxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(260, 65);

        tapToStartBtn.onClick.AddListener(() =>
        {
            GameManager.Instance?.StartMatch();
        });

        // Skin Selector Bar
        GameObject skinBar = new GameObject("SkinBar");
        skinBar.transform.SetParent(menuPanel.transform, false);
        RectTransform sbrt = skinBar.AddComponent<RectTransform>();
        sbrt.anchorMin = new Vector2(0.5f, 0.45f);
        sbrt.anchorMax = new Vector2(0.5f, 0.45f);
        sbrt.sizeDelta = new Vector2(340, 60);

        // Prev Button
        GameObject prevObj = new GameObject("PrevBtn");
        prevObj.transform.SetParent(skinBar.transform, false);
        Image pImg = prevObj.AddComponent<Image>();
        pImg.color = new Color(0.2f, 0.25f, 0.35f, 0.8f);
        skinPrevBtn = prevObj.AddComponent<Button>();
        RectTransform prt = prevObj.GetComponent<RectTransform>();
        prt.anchoredPosition = new Vector2(-130, 0);
        prt.sizeDelta = new Vector2(45, 45);
        GameObject ptxt = new GameObject("Text");
        ptxt.transform.SetParent(prevObj.transform, false);
        Text pt = ptxt.AddComponent<Text>();
        pt.font = defaultFont; pt.fontSize = 26; pt.text = "◀"; pt.alignment = TextAnchor.MiddleCenter; pt.color = Color.white;
        ptxt.GetComponent<RectTransform>().sizeDelta = new Vector2(45, 45);

        // Next Button
        GameObject nextObj = new GameObject("NextBtn");
        nextObj.transform.SetParent(skinBar.transform, false);
        Image nImg = nextObj.AddComponent<Image>();
        nImg.color = new Color(0.2f, 0.25f, 0.35f, 0.8f);
        skinNextBtn = nextObj.AddComponent<Button>();
        RectTransform nrt = nextObj.GetComponent<RectTransform>();
        nrt.anchoredPosition = new Vector2(130, 0);
        nrt.sizeDelta = new Vector2(45, 45);
        GameObject ntxt = new GameObject("Text");
        ntxt.transform.SetParent(nextObj.transform, false);
        Text nt = ntxt.AddComponent<Text>();
        nt.font = defaultFont; nt.fontSize = 26; nt.text = "▶"; nt.alignment = TextAnchor.MiddleCenter; nt.color = Color.white;
        ntxt.GetComponent<RectTransform>().sizeDelta = new Vector2(45, 45);

        // Skin Name
        GameObject snObj = new GameObject("SkinName");
        snObj.transform.SetParent(skinBar.transform, false);
        skinNameText = snObj.AddComponent<Text>();
        skinNameText.font = defaultFont;
        skinNameText.fontSize = 20;
        skinNameText.fontStyle = FontStyle.Bold;
        skinNameText.alignment = TextAnchor.MiddleCenter;
        skinNameText.color = Color.white;
        snObj.GetComponent<RectTransform>().sizeDelta = new Vector2(190, 40);

        // Skin Select/Unlock Action Button
        GameObject actObj = new GameObject("SkinActionBtn");
        actObj.transform.SetParent(menuPanel.transform, false);
        Image aImg = actObj.AddComponent<Image>();
        aImg.color = new Color(0.15f, 0.5f, 0.85f, 0.9f);
        skinActionBtn = actObj.AddComponent<Button>();
        RectTransform art = actObj.GetComponent<RectTransform>();
        art.anchorMin = new Vector2(0.5f, 0.37f);
        art.anchorMax = new Vector2(0.5f, 0.37f);
        art.sizeDelta = new Vector2(180, 40);

        GameObject atxtObj = new GameObject("Text");
        atxtObj.transform.SetParent(actObj.transform, false);
        skinActionBtnText = atxtObj.AddComponent<Text>();
        skinActionBtnText.font = defaultFont;
        skinActionBtnText.fontSize = 18;
        skinActionBtnText.fontStyle = FontStyle.Bold;
        skinActionBtnText.text = "EQUIPPED";
        skinActionBtnText.alignment = TextAnchor.MiddleCenter;
        skinActionBtnText.color = Color.white;
        atxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(180, 40);

        previewSkinIndex = SaveSystem.GetSelectedSkinIndex();

        skinPrevBtn.onClick.AddListener(() =>
        {
            previewSkinIndex--;
            if (previewSkinIndex < 0) previewSkinIndex = SaveSystem.AvailableSkins.Length - 1;
            UpdateSkinSelectorView();
        });

        skinNextBtn.onClick.AddListener(() =>
        {
            previewSkinIndex++;
            if (previewSkinIndex >= SaveSystem.AvailableSkins.Length) previewSkinIndex = 0;
            UpdateSkinSelectorView();
        });

        skinActionBtn.onClick.AddListener(OnSkinActionButtonClicked);
    }

    private void SetupGameOverUI(Font defaultFont)
    {
        if (gameOverPanel != null) return;

        gameOverPanel = new GameObject("GameOverModal");
        gameOverPanel.transform.SetParent(mainCanvas.transform, false);

        Image modalBg = gameOverPanel.AddComponent<Image>();
        modalBg.color = new Color(0.08f, 0.1f, 0.16f, 0.95f);

        RectTransform modalRt = gameOverPanel.GetComponent<RectTransform>();
        modalRt.anchorMin = new Vector2(0.5f, 0.5f);
        modalRt.anchorMax = new Vector2(0.5f, 0.5f);
        modalRt.sizeDelta = new Vector2(380, 320);
        modalRt.anchoredPosition = Vector2.zero;

        // Title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(gameOverPanel.transform, false);
        gameOverTitleText = titleObj.AddComponent<Text>();
        gameOverTitleText.font = defaultFont;
        gameOverTitleText.fontSize = 38;
        gameOverTitleText.fontStyle = FontStyle.Bold;
        gameOverTitleText.alignment = TextAnchor.MiddleCenter;
        RectTransform titleRt = titleObj.GetComponent<RectTransform>();
        titleRt.anchoredPosition = new Vector2(0, 95);
        titleRt.sizeDelta = new Vector2(360, 50);

        // Rank
        GameObject rankObj = new GameObject("Rank");
        rankObj.transform.SetParent(gameOverPanel.transform, false);
        gameOverRankText = rankObj.AddComponent<Text>();
        gameOverRankText.font = defaultFont;
        gameOverRankText.fontSize = 22;
        gameOverRankText.alignment = TextAnchor.MiddleCenter;
        gameOverRankText.color = Color.white;
        RectTransform rankRt = rankObj.GetComponent<RectTransform>();
        rankRt.anchoredPosition = new Vector2(0, 45);
        rankRt.sizeDelta = new Vector2(360, 40);

        // Coins Reward
        GameObject cObj = new GameObject("CoinsEarned");
        cObj.transform.SetParent(gameOverPanel.transform, false);
        gameOverCoinsText = cObj.AddComponent<Text>();
        gameOverCoinsText.font = defaultFont;
        gameOverCoinsText.fontSize = 24;
        gameOverCoinsText.fontStyle = FontStyle.Bold;
        gameOverCoinsText.alignment = TextAnchor.MiddleCenter;
        gameOverCoinsText.color = new Color(1f, 0.85f, 0.2f);
        RectTransform cEarnRt = cObj.GetComponent<RectTransform>();
        cEarnRt.anchoredPosition = new Vector2(0, -5);
        cEarnRt.sizeDelta = new Vector2(360, 40);

        // Restart / Next Button
        GameObject btnObj = new GameObject("PlayAgainButton");
        btnObj.transform.SetParent(gameOverPanel.transform, false);
        Image btnImg = btnObj.AddComponent<Image>();
        btnImg.color = new Color(0.2f, 0.75f, 0.35f, 1f);
        restartButton = btnObj.AddComponent<Button>();

        RectTransform btnRt = btnObj.GetComponent<RectTransform>();
        btnRt.anchoredPosition = new Vector2(0, -75);
        btnRt.sizeDelta = new Vector2(210, 55);

        GameObject btnTxtObj = new GameObject("Text");
        btnTxtObj.transform.SetParent(btnObj.transform, false);
        restartButtonText = btnTxtObj.AddComponent<Text>();
        restartButtonText.font = defaultFont;
        restartButtonText.fontSize = 22;
        restartButtonText.fontStyle = FontStyle.Bold;
        restartButtonText.text = "PLAY AGAIN";
        restartButtonText.alignment = TextAnchor.MiddleCenter;
        restartButtonText.color = Color.white;
        btnTxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(210, 55);

        restartButton.onClick.AddListener(() =>
        {
            GameManager.Instance?.RestartMatch();
        });

        gameOverPanel.SetActive(false);
    }

    public void ShowMainMenu(int level)
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(true);
            if (menuLevelText != null) menuLevelText.text = $"LEVEL {level}";
            UpdateSkinSelectorView();
        }
    }

    public void HideMainMenu()
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(false);
        }
    }

    private void UpdateSkinSelectorView()
    {
        SkinData skin = SaveSystem.AvailableSkins[previewSkinIndex];
        if (skinNameText != null)
        {
            skinNameText.text = skin.Name;
            skinNameText.color = skin.Color;
        }

        bool isUnlocked = SaveSystem.IsSkinUnlocked(previewSkinIndex);
        bool isEquipped = (SaveSystem.GetSelectedSkinIndex() == previewSkinIndex);

        if (skinActionBtnText != null)
        {
            if (isEquipped)
            {
                skinActionBtnText.text = "EQUIPPED";
                skinActionBtn.GetComponent<Image>().color = new Color(0.3f, 0.75f, 0.4f);
            }
            else if (isUnlocked)
            {
                skinActionBtnText.text = "EQUIP";
                skinActionBtn.GetComponent<Image>().color = new Color(0.2f, 0.55f, 0.9f);
            }
            else
            {
                skinActionBtnText.text = $"UNLOCK (🪙{skin.Price})";
                skinActionBtn.GetComponent<Image>().color = new Color(0.95f, 0.65f, 0.15f);
            }
        }

        // Apply preview color to player
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            Renderer[] rends = p.GetComponentsInChildren<Renderer>();
            foreach (var r in rends)
            {
                if (r.sharedMaterial != null)
                {
                    Material m = new Material(r.sharedMaterial);
                    if (m.HasProperty("_Color")) m.color = skin.Color;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", skin.Color);
                    if (m.HasProperty("_EmissionColor"))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", skin.Color * 0.5f);
                    }
                    r.material = m;
                }
            }

            Transform marker = p.transform.Find("PlayerMarker");
            if (marker != null)
            {
                Renderer mr = marker.GetComponent<Renderer>();
                if (mr != null)
                {
                    Material mMat = new Material(mr.sharedMaterial);
                    if (mMat.HasProperty("_BaseColor")) mMat.SetColor("_BaseColor", skin.Color);
                    if (mMat.HasProperty("_Color")) mMat.color = skin.Color;
                    if (mMat.HasProperty("_EmissionColor"))
                    {
                        mMat.EnableKeyword("_EMISSION");
                        mMat.SetColor("_EmissionColor", skin.Color * 0.8f);
                    }
                    mr.material = mMat;
                }
            }

            TrailRenderer tr = p.GetComponent<TrailRenderer>();
            if (tr != null)
            {
                tr.startColor = skin.Color;
                tr.endColor = new Color(skin.Color.r, skin.Color.g, skin.Color.b, 0f);
            }
        }
    }

    private void OnSkinActionButtonClicked()
    {
        SkinData skin = SaveSystem.AvailableSkins[previewSkinIndex];
        bool isUnlocked = SaveSystem.IsSkinUnlocked(previewSkinIndex);

        if (isUnlocked)
        {
            SaveSystem.SetSelectedSkinIndex(previewSkinIndex);
            UpdateSkinSelectorView();
            GameManager.Instance?.ApplyPlayerSkin();
        }
        else
        {
            if (SaveSystem.SpendCoins(skin.Price))
            {
                SaveSystem.UnlockSkin(previewSkinIndex);
                SaveSystem.SetSelectedSkinIndex(previewSkinIndex);
                UpdateCoinsDisplay();
                UpdateSkinSelectorView();
                GameManager.Instance?.ApplyPlayerSkin();
                AudioManager.Instance?.PlayCoin();
            }
        }
    }

    public void UpdateCoinsDisplay()
    {
        if (coinsText != null)
        {
            coinsText.text = $"🪙 {SaveSystem.GetCoins()}";
        }
    }

    void Update()
    {
        UpdateFloorIndicator();
    }

    private void UpdateFloorIndicator()
    {
        if (floorText == null) return;

        Transform followTarget = null;
        CameraFollow cf = FindObjectOfType<CameraFollow>();
        if (cf != null && cf.target != null)
        {
            followTarget = cf.target;
        }
        else
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) followTarget = player.transform;
        }

        if (followTarget != null)
        {
            float y = followTarget.position.y;
            int floor = 1;
            int totalFloors = (ArenaGenerator.Instance != null) ? ArenaGenerator.Instance.floorCount : 3;
            float spacing = (ArenaGenerator.Instance != null) ? ArenaGenerator.Instance.floorHeightSpacing : 7.5f;

            if (y < -(spacing * 1.5f)) floor = 3;
            else if (y < -(spacing * 0.5f)) floor = 2;
            else floor = 1;

            floor = Mathf.Clamp(floor, 1, totalFloors);
            floorText.text = $"FLOOR {floor} / {totalFloors}";

            if (floorBadgeBg != null && ArenaGenerator.Instance != null && ArenaGenerator.Instance.floorColors != null)
            {
                if (floor - 1 < ArenaGenerator.Instance.floorColors.Length)
                {
                    floorBadgeBg.color = ArenaGenerator.Instance.floorColors[floor - 1];
                }
            }
        }
    }

    public void UpdateAliveCount(int alive, int total)
    {
        if (aliveText != null)
        {
            aliveText.text = $"ALIVE: {alive} / {total}";
        }
    }

    public void ShowCountdownText(string text)
    {
        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(true);
            countdownText.text = text;
        }
    }

    public void HideCountdown()
    {
        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(false);
        }
    }

    public void ShowGameOver(bool isWinner, int rank, int total, int coinsEarned)
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);

            if (isWinner)
            {
                gameOverTitleText.text = "VICTORY!";
                gameOverTitleText.color = new Color(1f, 0.85f, 0.15f); // Gold
                gameOverRankText.text = $"WINNER! #1 of {total}";
                if (restartButtonText != null) restartButtonText.text = "NEXT LEVEL";
            }
            else
            {
                gameOverTitleText.text = "ELIMINATED";
                gameOverTitleText.color = new Color(0.95f, 0.3f, 0.3f); // Red
                gameOverRankText.text = $"You placed #{rank} of {total}";
                if (restartButtonText != null) restartButtonText.text = "RETRY";
            }

            if (gameOverCoinsText != null)
            {
                gameOverCoinsText.text = $"+{coinsEarned} 🪙 REWARD";
            }
        }
    }
}
