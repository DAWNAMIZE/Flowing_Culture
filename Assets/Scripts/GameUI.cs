using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Builds and drives all runtime UI: home screen, HUD, mobile controls,
/// pause menu, death screen and toasts. No prefabs or extra assets required.
/// </summary>
public class GameUI : MonoBehaviour
{
    private Canvas canvas;
    private RectTransform safeRoot;

    private GameObject hudRoot;
    private GameObject homeRoot;
    private GameObject pauseRoot;
    private GameObject deathRoot;
    private GameObject footRoot;
    private GameObject boatRoot;
    private GameObject interactRoot;

    private Image healthFill;
    private Image lowHealthVignette;
    private Text healthText;
    private Text interactPromptText;
    private Text toastText;
    private Text throttleValueText;
    private Text saveStatusText;

    private CanvasGroup toastGroup;
    private float toastTimer;

    private VirtualJoystick joystick;
    private ThrottleSlider throttle;
    private Button continueButton;
    private Button quitButton;

    private PlayerHealth health;
    private BoatController boat;

    private void Awake()
    {
        BuildEventSystem();
        BuildCanvas();
        BuildHUD();
        BuildHome();
        BuildPause();
        BuildDeath();
    }

    private void Start()
    {
        health = Object.FindFirstObjectByType<PlayerHealth>();
        boat = Object.FindFirstObjectByType<BoatController>();

        if (health != null)
        {
            health.OnHealthChanged += SetHealth;
            SetHealth(health.Current, health.Max);
        }
    }

    private void OnDestroy()
    {
        if (health != null) health.OnHealthChanged -= SetHealth;
    }

    private void Update()
    {
        if (toastGroup != null && toastTimer > 0f)
        {
            toastTimer -= Time.unscaledDeltaTime;
            if (toastTimer <= 0.45f) toastGroup.alpha = Mathf.Clamp01(toastTimer / 0.45f);
        }

        if (lowHealthVignette != null && health != null)
        {
            float ratio = health.Max > 0f ? health.Current / health.Max : 0f;
            if (ratio < 0.5f && health.Current > 0f)
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 3.5f);
                float alpha = Mathf.Lerp(0.3f, 0.06f, ratio / 0.5f) * pulse;
                lowHealthVignette.color = new Color(0.55f, 0.02f, 0.02f, alpha);
            }
            else
            {
                lowHealthVignette.color = new Color(0.55f, 0.02f, 0.02f, 0f);
            }
        }

        if (throttleValueText != null && throttle != null)
        {
            float display = throttle.Value;
            if (!throttle.IsDragging && boat != null && BoatController.IsControlling)
                display = boat.CurrentThrottle;

            if (!throttle.IsDragging) throttle.SetDisplay(display);

            int percent = Mathf.RoundToInt(display * 100f);
            throttleValueText.text = percent > 0 ? "+" + percent + "%" : percent + "%";
        }
    }

    // ------------------------------------------------------------------ BUILD

    private void BuildEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;

        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        eventSystem.transform.SetParent(transform, false);
    }

    private void BuildCanvas()
    {
        GameObject canvasObject = new GameObject("GameCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    private RectTransform FullScreen(string name, Transform parent)
    {
        RectTransform rt = UIFactory.CreateRect(name, parent);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    private Button AddButton(Transform parent, string name, string label, Vector2 size, Vector2 position,
        Color color, int fontSize, UnityAction action)
    {
        Button button = UIFactory.CreateButton(name, parent, label, color, fontSize);
        UIFactory.Place(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
        if (action != null) button.onClick.AddListener(action);
        return button;
    }

    private void BuildHUD()
    {
        hudRoot = FullScreen("HUD", canvas.transform).gameObject;

        lowHealthVignette = UIFactory.CreateImage("LowHealthVignette", hudRoot.transform, UIFactory.White, new Color(0.55f, 0.02f, 0.02f, 0f), false);
        UIFactory.Stretch(lowHealthVignette.rectTransform, 0f, 0f, 0f, 0f);

        RectTransform safe = FullScreen("SafeArea", hudRoot.transform);
        safe.gameObject.AddComponent<SafeAreaFitter>();
        safeRoot = safe;

        // ---- Health bar -------------------------------------------------
        Image healthPanel = UIFactory.CreateImage("HealthPanel", safeRoot, UIFactory.Rounded, new Color(0.02f, 0.04f, 0.06f, 0.62f), false);
        UIFactory.Place(healthPanel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -36f), new Vector2(430f, 74f));

        healthFill = UIFactory.CreateImage("HealthFill", healthPanel.transform, UIFactory.Rounded, new Color(0.25f, 0.8f, 0.35f, 1f), false);
        UIFactory.Stretch(healthFill.rectTransform, 6f, 6f, 6f, 6f);
        healthFill.type = Image.Type.Filled;
        healthFill.fillMethod = Image.FillMethod.Horizontal;
        healthFill.fillOrigin = 0;
        healthFill.fillAmount = 1f;

        Image healthIcon = UIFactory.CreateImage("HealthIcon", healthPanel.transform, UIFactory.Circle, new Color(0.95f, 0.3f, 0.3f, 1f), false);
        UIFactory.Place(healthIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(34f, 0f), new Vector2(34f, 34f));

        healthText = UIFactory.CreateText("HealthText", healthPanel.transform, "HEALTH 100 / 100", 26, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIFactory.Stretch(healthText.rectTransform, 62f, 16f, 0f, 0f);

        // ---- Pause button -----------------------------------------------
        Button pauseButton = AddButton(safeRoot, "PauseButton", "II", new Vector2(90f, 90f), Vector2.zero,
            new Color(0.08f, 0.12f, 0.16f, 0.82f), 34, OnPauseClicked);
        UIFactory.Place(pauseButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -36f), new Vector2(90f, 90f));

        // ---- Joystick ----------------------------------------------------
        Image joystickBase = UIFactory.CreateImage("JoystickBase", safeRoot, UIFactory.Circle, new Color(0.01f, 0.02f, 0.03f, 0.28f), false);
        UIFactory.Place(joystickBase.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(235f, 235f), new Vector2(336f, 336f));

        Image joystickBg = UIFactory.CreateImage("Joystick", safeRoot, UIFactory.Circle, new Color(1f, 1f, 1f, 0.18f), true);
        UIFactory.Place(joystickBg.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(235f, 235f), new Vector2(310f, 310f));

        Image joystickRing = UIFactory.CreateImage("Ring", joystickBg.transform, UIFactory.Circle, new Color(1f, 1f, 1f, 0.14f), false);
        UIFactory.Stretch(joystickRing.rectTransform, -10f, -10f, -10f, -10f);

        Image knob = UIFactory.CreateImage("Knob", joystickBg.transform, UIFactory.Circle, new Color(1f, 1f, 1f, 0.75f), false);
        UIFactory.Place(knob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124f, 124f));

        joystick = joystickBg.gameObject.AddComponent<VirtualJoystick>();
        joystick.Initialize(joystickBg.rectTransform, knob.rectTransform, 112f);

        // ---- On-foot controls -------------------------------------------
        footRoot = FullScreen("FootControls", safeRoot).gameObject;

        Button jumpButton = AddButton(footRoot.transform, "JumpButton", "JUMP", new Vector2(140f, 140f), Vector2.zero,
            new Color(0.16f, 0.38f, 0.62f, 0.85f), 26, null);
        UIFactory.Place(jumpButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-392f, 190f), new Vector2(140f, 140f));
        jumpButton.gameObject.AddComponent<HoldButton>();

        interactRoot = FullScreen("InteractGroup", footRoot.transform).gameObject;

        Image promptPanel = UIFactory.CreateImage("PromptPanel", interactRoot.transform, UIFactory.Rounded, new Color(0.02f, 0.04f, 0.06f, 0.78f), false);
        UIFactory.Place(promptPanel.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 318f), new Vector2(380f, 54f));

        interactPromptText = UIFactory.CreateText("PromptText", promptPanel.transform, "Take the Helm", 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIFactory.Stretch(interactPromptText.rectTransform, 10f, 10f, 0f, 0f);

        Button interactButton = AddButton(interactRoot.transform, "InteractButton", "USE", new Vector2(190f, 190f), Vector2.zero,
            new Color(0.2f, 0.65f, 0.42f, 0.92f), 34, OnInteractClicked);
        UIFactory.Place(interactButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-190f, 205f), new Vector2(190f, 190f));

        interactRoot.SetActive(false);

        // ---- Boat controls ----------------------------------------------
        boatRoot = FullScreen("BoatControls", safeRoot).gameObject;

        Button exitButton = AddButton(boatRoot.transform, "ExitBoatButton", "LEAVE HELM", new Vector2(310f, 88f), Vector2.zero,
            new Color(0.62f, 0.22f, 0.16f, 0.9f), 28, OnExitBoatClicked);
        UIFactory.Place(exitButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -146f), new Vector2(310f, 88f));

        Image throttlePanel = UIFactory.CreateImage("ThrottlePanel", boatRoot.transform, UIFactory.Rounded, new Color(0.02f, 0.04f, 0.06f, 0.72f), false);
        UIFactory.Place(throttlePanel.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-110f, 15f), new Vector2(160f, 480f));

        Text throttleTitle = UIFactory.CreateText("ThrottleTitle", throttlePanel.transform, "THROTTLE", 22, new Color(0.8f, 0.88f, 0.95f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIFactory.Place(throttleTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(200f, 40f));

        Text fwdLabel = UIFactory.CreateText("ForwardLabel", throttlePanel.transform, "FWD", 18, new Color(0.55f, 0.85f, 0.65f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIFactory.Place(fwdLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(100f, 30f));

        Text revLabel = UIFactory.CreateText("ReverseLabel", throttlePanel.transform, "REV", 18, new Color(0.9f, 0.55f, 0.5f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIFactory.Place(revLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(100f, 30f));

        Image rail = UIFactory.CreateImage("Rail", throttlePanel.transform, UIFactory.Rounded, new Color(0.08f, 0.1f, 0.14f, 0.95f), false);
        UIFactory.Place(rail.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(22f, 280f));

        Image throttleTrack = UIFactory.CreateImage("ThrottleTrack", throttlePanel.transform, UIFactory.White, new Color(1f, 1f, 1f, 0f), true);
        UIFactory.Place(throttleTrack.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(130f, 300f));

        Image throttleKnob = UIFactory.CreateImage("ThrottleKnob", throttleTrack.transform, UIFactory.Circle, new Color(0.92f, 0.96f, 1f, 0.95f), false);
        UIFactory.Place(throttleKnob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f));

        throttle = throttleTrack.gameObject.AddComponent<ThrottleSlider>();
        throttle.Initialize(throttleTrack.rectTransform, throttleKnob.rectTransform);

        throttleValueText = UIFactory.CreateText("ThrottleValue", throttlePanel.transform, "0%", 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIFactory.Place(throttleValueText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -210f), new Vector2(160f, 34f));

        Button stopButton = AddButton(boatRoot.transform, "StopButton", "STOP", new Vector2(130f, 58f), Vector2.zero,
            new Color(0.18f, 0.22f, 0.28f, 0.9f), 22, OnStopThrottleClicked);
        UIFactory.Place(stopButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-110f, 58f), new Vector2(130f, 58f));

        Text boatHint = UIFactory.CreateText("BoatHint", boatRoot.transform, "LEFT STICK STEERS   •   THROTTLE SETS SPEED", 22, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIFactory.Place(boatHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(1100f, 40f));

        boatRoot.SetActive(false);

        // ---- Toast -------------------------------------------------------
        Image toastPanel = UIFactory.CreateImage("Toast", safeRoot, UIFactory.Rounded, new Color(0.02f, 0.05f, 0.07f, 0.9f), false);
        UIFactory.Place(toastPanel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(820f, 76f));
        toastGroup = toastPanel.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;

        toastText = UIFactory.CreateText("ToastText", toastPanel.transform, string.Empty, 28, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIFactory.Stretch(toastText.rectTransform, 18f, 18f, 4f, 4f);

        hudRoot.SetActive(false);
    }

    private void BuildHome()
    {
        homeRoot = FullScreen("HomeScreen", canvas.transform).gameObject;

        Image background = UIFactory.CreateImage("Background", homeRoot.transform, UIFactory.White, new Color(0.015f, 0.045f, 0.06f, 0.96f), true);
        UIFactory.Stretch(background.rectTransform, 0f, 0f, 0f, 0f);

        Image glowA = UIFactory.CreateImage("GlowA", homeRoot.transform, UIFactory.Circle, new Color(0.1f, 0.55f, 0.6f, 0.08f), false);
        UIFactory.Place(glowA.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-640f, 300f), new Vector2(1100f, 1100f));

        Image glowB = UIFactory.CreateImage("GlowB", homeRoot.transform, UIFactory.Circle, new Color(0.9f, 0.55f, 0.2f, 0.06f), false);
        UIFactory.Place(glowB.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(720f, -320f), new Vector2(900f, 900f));

        Text title = UIFactory.CreateText("Title", homeRoot.transform, "FLOWING CULTURE", 104, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 280f), new Vector2(1500f, 150f));

        Text subtitle = UIFactory.CreateText("Subtitle", homeRoot.transform, "A houseboat journey on the river", 32, new Color(0.6f, 0.82f, 0.85f, 1f), TextAnchor.MiddleCenter, FontStyle.Italic);
        UIFactory.Place(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 165f), new Vector2(1100f, 60f));

        AddButton(homeRoot.transform, "StartButton", "START GAME", new Vector2(520f, 112f), new Vector2(0f, 20f),
            new Color(0.16f, 0.58f, 0.42f, 1f), 40, OnStartClicked);

        continueButton = AddButton(homeRoot.transform, "ContinueButton", "CONTINUE", new Vector2(520f, 92f), new Vector2(0f, -120f),
            new Color(0.16f, 0.42f, 0.66f, 1f), 34, OnContinueClicked);

        quitButton = AddButton(homeRoot.transform, "QuitButton", "QUIT", new Vector2(320f, 70f), new Vector2(0f, -245f),
            new Color(0.18f, 0.22f, 0.28f, 0.95f), 28, OnQuitClicked);

        Text hint = UIFactory.CreateText("ControlsHint", homeRoot.transform,
            "LEFT STICK TO MOVE   •   DRAG RIGHT SIDE TO LOOK   •   TAP USE TO TAKE THE HELM", 24,
            new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIFactory.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(1500f, 40f));

        homeRoot.SetActive(false);
    }

    private void BuildPause()
    {
        pauseRoot = FullScreen("PauseScreen", canvas.transform).gameObject;

        Image dim = UIFactory.CreateImage("Dim", pauseRoot.transform, UIFactory.White, new Color(0f, 0f, 0f, 0.8f), true);
        UIFactory.Stretch(dim.rectTransform, 0f, 0f, 0f, 0f);

        Image panel = UIFactory.CreateImage("Panel", pauseRoot.transform, UIFactory.Rounded, new Color(0.03f, 0.065f, 0.085f, 0.98f), false);
        UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 700f));

        Text title = UIFactory.CreateText("Title", panel.transform, "PAUSED", 78, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(600f, 100f));

        Text subtitle = UIFactory.CreateText("Subtitle", panel.transform, "Take a breath on the river", 26, new Color(0.6f, 0.8f, 0.84f, 1f), TextAnchor.MiddleCenter, FontStyle.Italic);
        UIFactory.Place(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(600f, 40f));

        AddButton(panel.transform, "ResumeButton", "RESUME", new Vector2(540f, 100f), new Vector2(0f, 85f),
            new Color(0.16f, 0.58f, 0.42f, 1f), 34, OnResumeClicked);

        AddButton(panel.transform, "SaveButton", "SAVE GAME", new Vector2(540f, 90f), new Vector2(0f, -25f),
            new Color(0.16f, 0.42f, 0.66f, 1f), 30, OnSaveClicked);

        AddButton(panel.transform, "HomeButton", "MAIN MENU", new Vector2(540f, 90f), new Vector2(0f, -130f),
            new Color(0.18f, 0.22f, 0.28f, 1f), 30, OnHomeClicked);

        AddButton(panel.transform, "RestartButton", "RESTART VOYAGE", new Vector2(540f, 80f), new Vector2(0f, -235f),
            new Color(0.5f, 0.18f, 0.16f, 1f), 26, OnRestartClicked);

        saveStatusText = UIFactory.CreateText("SaveStatus", panel.transform, "No saved voyage yet", 20, new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleCenter, FontStyle.Normal);
        UIFactory.Place(saveStatusText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -315f), new Vector2(700f, 40f));

        pauseRoot.SetActive(false);
    }

    private void BuildDeath()
    {
        deathRoot = FullScreen("DeathScreen", canvas.transform).gameObject;

        Image dim = UIFactory.CreateImage("Dim", deathRoot.transform, UIFactory.White, new Color(0.12f, 0f, 0f, 0.86f), true);
        UIFactory.Stretch(dim.rectTransform, 0f, 0f, 0f, 0f);

        Image panel = UIFactory.CreateImage("Panel", deathRoot.transform, UIFactory.Rounded, new Color(0.055f, 0.03f, 0.03f, 0.98f), false);
        UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 540f));

        Text title = UIFactory.CreateText("Title", panel.transform, "YOU BLACKED OUT", 66, new Color(0.95f, 0.4f, 0.35f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(700f, 90f));

        Text subtitle = UIFactory.CreateText("Subtitle", panel.transform, "The river pulled you under. Climb back aboard.", 26, new Color(0.9f, 0.85f, 0.82f, 0.85f), TextAnchor.MiddleCenter, FontStyle.Italic);
        UIFactory.Place(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 95f), new Vector2(700f, 50f));

        AddButton(panel.transform, "RespawnButton", "RESPAWN", new Vector2(500f, 100f), new Vector2(0f, -10f),
            new Color(0.16f, 0.58f, 0.42f, 1f), 34, OnRespawnClicked);

        AddButton(panel.transform, "HomeButton", "MAIN MENU", new Vector2(500f, 88f), new Vector2(0f, -130f),
            new Color(0.18f, 0.22f, 0.28f, 1f), 28, OnHomeClicked);

        deathRoot.SetActive(false);
    }

    // --------------------------------------------------------------- PUBLIC API

    public void ShowHome(bool hasSave)
    {
        homeRoot.SetActive(true);
        hudRoot.SetActive(false);
        pauseRoot.SetActive(false);
        deathRoot.SetActive(false);
        if (continueButton != null) continueButton.gameObject.SetActive(hasSave);
        if (quitButton != null)
        {
            RectTransform quitRect = quitButton.GetComponent<RectTransform>();
            quitRect.anchoredPosition = new Vector2(0f, hasSave ? -245f : -120f);
        }
        ResetControls();
        SetCursorFree(true);
    }

    public void HideHome()
    {
        homeRoot.SetActive(false);
    }

    public void ShowHUD(bool show)
    {
        hudRoot.SetActive(show);
        if (!show)
        {
            footRoot.SetActive(false);
            boatRoot.SetActive(false);
        }
        else
        {
            footRoot.SetActive(!BoatController.IsControlling);
            boatRoot.SetActive(BoatController.IsControlling);
        }
    }

    public void ShowPause(bool show)
    {
        pauseRoot.SetActive(show);
        if (show)
        {
            if (saveStatusText != null) saveStatusText.text = SaveSystem.LastSavedText;
            ResetControls();
            SetCursorFree(true);
        }
    }

    public void ShowDeath(bool show)
    {
        deathRoot.SetActive(show);
        if (show)
        {
            ResetControls();
            SetCursorFree(true);
        }
    }

    public void SetBoatMode(bool on)
    {
        if (footRoot != null) footRoot.SetActive(!on);
        if (boatRoot != null) boatRoot.SetActive(on);
        if (interactRoot != null) interactRoot.SetActive(false);
        if (joystick != null) joystick.ResetJoystick();
        if (throttle != null) throttle.ResetThrottle();
        MobileInput.ResetAll();
        if (on) SetCursorFree(true);
        else SetCursorFree(false);
    }

    public void SetInteractPrompt(string prompt, bool visible)
    {
        if (interactRoot != null) interactRoot.SetActive(visible);
        if (interactPromptText != null) interactPromptText.text = prompt;
    }

    public void SetHealth(float current, float max)
    {
        float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        if (healthFill != null)
        {
            healthFill.fillAmount = ratio;
            healthFill.color = HealthColor(ratio);
        }

        if (healthText != null)
        {
            healthText.text = "HEALTH " + Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(max);
        }
    }

    public void ShowToast(string message, float duration = 2.6f)
    {
        if (toastText == null || toastGroup == null) return;
        toastText.text = message;
        toastGroup.alpha = 1f;
        toastTimer = duration;
    }

    public void ResetControls()
    {
        if (joystick != null) joystick.ResetJoystick();
        if (throttle != null) throttle.ResetThrottle();
        MobileInput.ResetAll();
    }

    private static Color HealthColor(float ratio)
    {
        Color red = new Color(0.85f, 0.18f, 0.16f, 1f);
        Color yellow = new Color(0.95f, 0.72f, 0.18f, 1f);
        Color green = new Color(0.24f, 0.8f, 0.36f, 1f);

        if (ratio < 0.5f) return Color.Lerp(red, yellow, ratio / 0.5f);
        return Color.Lerp(yellow, green, (ratio - 0.5f) / 0.5f);
    }

    private static void SetCursorFree(bool free)
    {
        Cursor.visible = free;
        Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
    }

    // ---------------------------------------------------------------- CALLBACKS

    private void OnStartClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.StartNewGame();
    }

    private void OnContinueClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.ContinueGame();
    }

    private void OnQuitClicked()
    {
        Application.Quit();
    }

    private void OnPauseClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.PauseGame();
    }

    private void OnResumeClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.ResumeGame();
    }

    private void OnSaveClicked()
    {
        if (GameManager.Instance == null) return;

        bool saved = GameManager.Instance.SaveGame(true);
        if (saveStatusText != null)
            saveStatusText.text = saved ? SaveSystem.LastSavedText : "Could not save. Try again.";
    }

    private void OnHomeClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.ReturnToHome();
    }

    private void OnRestartClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.StartNewGame();
    }

    private void OnRespawnClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.Respawn();
    }

    private void OnInteractClicked()
    {
        MobileInput.InteractRequested = true;
    }

    private void OnExitBoatClicked()
    {
        BoatController controller = boat != null ? boat : BoatController.Instance;
        if (controller != null) controller.ExitControl();
    }

    private void OnStopThrottleClicked()
    {
        if (throttle != null) throttle.ResetThrottle();
    }
}
