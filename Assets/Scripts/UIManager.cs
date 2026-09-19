using UnityEngine;
using UnityEngine.UI;

// Hypercasual UI manager for Do Not Fall .io.
// Creates or manages the in-game Canvas, Countdown display,
// Live competitor counter, mobile touch Joystick, Jump button, and Victory/Defeat dialogs.
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("UI Elements (Optional inspector link or auto-generated)")]
    public Canvas mainCanvas;
    public Text aliveText;
    public Text floorText;
    public Image floorBadgeBg;
    public Text countdownText;
    public GameObject gameOverPanel;
    public Text gameOverTitleText;
    public Text gameOverRankText;
    public Button restartButton;
    public Button jumpButton;
    public VirtualJoystick joystick;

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
        // Check if a Canvas already exists in scene
        mainCanvas = FindObjectOfType<Canvas>();
        if (mainCanvas == null)
        {
            GameObject canvasObj = new GameObject("GameCanvas");
            mainCanvas = canvasObj.AddComponent<Canvas>();
            mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Ensure EventSystem exists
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
            rt.sizeDelta = new Vector2(220, 50);

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(aliveObj.transform, false);
            aliveText = txtObj.AddComponent<Text>();
            aliveText.font = defaultFont;
            aliveText.fontSize = 24;
            aliveText.fontStyle = FontStyle.Bold;
            aliveText.alignment = TextAnchor.MiddleCenter;
            aliveText.color = Color.white;
            txtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(220, 50);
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
            frt.anchoredPosition = new Vector2(0, -75);
            frt.sizeDelta = new Vector2(160, 36);

            GameObject ftxtObj = new GameObject("Text");
            ftxtObj.transform.SetParent(floorObj.transform, false);
            floorText = ftxtObj.AddComponent<Text>();
            floorText.font = defaultFont;
            floorText.fontSize = 18;
            floorText.fontStyle = FontStyle.Bold;
            floorText.alignment = TextAnchor.MiddleCenter;
            floorText.color = Color.white;
            floorText.text = "FLOOR 1 / 3";
            ftxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(160, 36);
        }

        // 2. Center Countdown
        if (countdownText == null)
        {
            GameObject cdObj = new GameObject("CountdownText");
            cdObj.transform.SetParent(mainCanvas.transform, false);

            countdownText = cdObj.AddComponent<Text>();
            countdownText.font = defaultFont;
            countdownText.fontSize = 80;
            countdownText.fontStyle = FontStyle.Bold;
            countdownText.alignment = TextAnchor.MiddleCenter;
            countdownText.color = new Color(1f, 0.85f, 0.1f);

            // Add subtle shadow outline
            Outline outline = cdObj.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, 0.7f);
            outline.effectDistance = new Vector2(3, -3);

            RectTransform rt = cdObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(400, 200);
            rt.anchoredPosition = Vector2.zero;
        }

        // 3. Virtual Joystick (Bottom Left)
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
            bgRt.anchoredPosition = new Vector2(160, 160);
            bgRt.sizeDelta = new Vector2(160, 160);

            GameObject joyHandleObj = new GameObject("Handle");
            joyHandleObj.transform.SetParent(joyBgObj.transform, false);

            Image handleImg = joyHandleObj.AddComponent<Image>();
            handleImg.color = new Color(1f, 1f, 1f, 0.6f);

            RectTransform handleRt = joyHandleObj.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(70, 70);

            joystick = joyBgObj.AddComponent<VirtualJoystick>();
            joystick.background = bgRt;
            joystick.handle = handleRt;
            joystick.handleRange = 70f;
        }

        // 4. Jump Button (Bottom Right)
        if (jumpButton == null)
        {
            GameObject jumpObj = new GameObject("JumpButton");
            jumpObj.transform.SetParent(mainCanvas.transform, false);

            Image jumpImg = jumpObj.AddComponent<Image>();
            jumpImg.color = new Color(0.2f, 0.8f, 0.4f, 0.8f);

            jumpButton = jumpObj.AddComponent<Button>();

            RectTransform jrt = jumpObj.GetComponent<RectTransform>();
            jrt.anchorMin = new Vector2(1, 0);
            jrt.anchorMax = new Vector2(1, 0);
            jrt.pivot = new Vector2(0.5f, 0.5f);
            jrt.anchoredPosition = new Vector2(-160, 160);
            jrt.sizeDelta = new Vector2(120, 120);

            GameObject jtxtObj = new GameObject("Text");
            jtxtObj.transform.SetParent(jumpObj.transform, false);
            Text jtxt = jtxtObj.AddComponent<Text>();
            jtxt.font = defaultFont;
            jtxt.fontSize = 26;
            jtxt.fontStyle = FontStyle.Bold;
            jtxt.text = "JUMP";
            jtxt.alignment = TextAnchor.MiddleCenter;
            jtxt.color = Color.white;
            jtxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(120, 120);

            jumpButton.onClick.AddListener(() =>
            {
                PlayerMovement pm = FindObjectOfType<PlayerMovement>();
                if (pm != null) pm.Jump();
            });
        }

        // 5. Game Over / Victory Modal
        if (gameOverPanel == null)
        {
            gameOverPanel = new GameObject("GameOverModal");
            gameOverPanel.transform.SetParent(mainCanvas.transform, false);

            Image modalBg = gameOverPanel.AddComponent<Image>();
            modalBg.color = new Color(0.08f, 0.1f, 0.16f, 0.94f);

            RectTransform modalRt = gameOverPanel.GetComponent<RectTransform>();
            modalRt.anchorMin = new Vector2(0.5f, 0.5f);
            modalRt.anchorMax = new Vector2(0.5f, 0.5f);
            modalRt.sizeDelta = new Vector2(380, 300);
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
            titleRt.anchoredPosition = new Vector2(0, 80);
            titleRt.sizeDelta = new Vector2(360, 60);

            // Rank
            GameObject rankObj = new GameObject("Rank");
            rankObj.transform.SetParent(gameOverPanel.transform, false);
            gameOverRankText = rankObj.AddComponent<Text>();
            gameOverRankText.font = defaultFont;
            gameOverRankText.fontSize = 24;
            gameOverRankText.alignment = TextAnchor.MiddleCenter;
            gameOverRankText.color = Color.white;
            RectTransform rankRt = rankObj.GetComponent<RectTransform>();
            rankRt.anchoredPosition = new Vector2(0, 15);
            rankRt.sizeDelta = new Vector2(360, 50);

            // Restart Button
            GameObject btnObj = new GameObject("PlayAgainButton");
            btnObj.transform.SetParent(gameOverPanel.transform, false);
            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.color = new Color(0.2f, 0.7f, 0.35f, 1f);
            restartButton = btnObj.AddComponent<Button>();

            RectTransform btnRt = btnObj.GetComponent<RectTransform>();
            btnRt.anchoredPosition = new Vector2(0, -65);
            btnRt.sizeDelta = new Vector2(200, 55);

            GameObject btnTxtObj = new GameObject("Text");
            btnTxtObj.transform.SetParent(btnObj.transform, false);
            Text btxt = btnTxtObj.AddComponent<Text>();
            btxt.font = defaultFont;
            btxt.fontSize = 22;
            btxt.fontStyle = FontStyle.Bold;
            btxt.text = "PLAY AGAIN";
            btxt.alignment = TextAnchor.MiddleCenter;
            btxt.color = Color.white;
            btnTxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 55);

            restartButton.onClick.AddListener(() =>
            {
                GameManager.Instance?.RestartMatch();
            });

            gameOverPanel.SetActive(false);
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

            if (y < -(spacing * 1.5f))
            {
                floor = 3;
            }
            else if (y < -(spacing * 0.5f))
            {
                floor = 2;
            }
            else
            {
                floor = 1;
            }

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

    public void ShowGameOver(bool isWinner, int rank, int total)
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);

            if (isWinner)
            {
                gameOverTitleText.text = "VICTORY!";
                gameOverTitleText.color = new Color(1f, 0.85f, 0.15f); // Gold
                gameOverRankText.text = $"WINNER! #1 of {total}";
            }
            else
            {
                gameOverTitleText.text = "ELIMINATED";
                gameOverTitleText.color = new Color(0.95f, 0.3f, 0.3f); // Red
                gameOverRankText.text = $"You placed #{rank} of {total}";
            }
        }
    }
}
