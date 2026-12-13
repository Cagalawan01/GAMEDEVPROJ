using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class ClassroomController : MonoBehaviour
{
    public const string SCENE_NAME = "ClassroomScene";
    public const string CLUE_MIRA_POCKET = "CLUE_MIRA_POCKET";
    public const string CLUE_HART_WORD = "CLUE_HART_WORD";

    public static bool SheetSigned = false;
    public static bool SheetTaken = false;
    public static bool PressedFlowerTaken = false;

    public static void ResetState()
    {
        SheetSigned = false;
        SheetTaken = false;
        PressedFlowerTaken = false;
        PlayerPrefs.SetInt(CLUE_MIRA_POCKET, 0);
        PlayerPrefs.SetInt(CLUE_HART_WORD, 0);
        PlayerPrefs.Save();
    }

    private enum FlowPhase
    {
        StoryIntro,
        Choice1Reply,
        FreeLook,
        Inspecting,
        ChapterTransitionHold
    }

    private enum InspectTarget
    {
        None,
        SignUpSheet,
        Hana,
        PressedFlower,
        Door
    }

    private enum StageLayout
    {
        None,
        SingleCenter,
        TwoLeftRight
    }

    private struct StoryLine
    {
        public string speaker;
        public string text;
        public StageLayout layout;
        public string centerSprite;
        public bool centerSpeaking;
        public string leftSprite;
        public bool leftSpeaking;
        public string rightSprite;
        public bool rightSpeaking;

        public StoryLine(
            string speaker,
            string text,
            StageLayout layout,
            string centerSprite = null,
            bool centerSpeaking = true,
            string leftSprite = null,
            bool leftSpeaking = false,
            string rightSprite = null,
            bool rightSpeaking = false)
        {
            this.speaker = speaker;
            this.text = text;
            this.layout = layout;
            this.centerSprite = centerSprite;
            this.centerSpeaking = centerSpeaking;
            this.leftSprite = leftSprite;
            this.leftSpeaking = leftSpeaking;
            this.rightSprite = rightSprite;
            this.rightSpeaking = rightSpeaking;
        }
    }

    [Header("Background")]
    [SerializeField] private Image backgroundImage;

    [Header("Character Portraits (Center when 1, Left+Right when 2)")]
    [SerializeField] private Image centerPortraitImage;
    [SerializeField] private Image leftPortraitImage;
    [SerializeField] private Image rightPortraitImage;

    [Header("UI & Dialogue")]
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private GameObject speakerPlateObject;
    [SerializeField] private TextMeshProUGUI speakerNameText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private Button nextButton;

    [Header("Scene 1 Item Gate Hotspots")]
    [SerializeField] private Button signUpSheetHotspotButton;
    [SerializeField] private Button hanaHotspotButton;
    [SerializeField] private Button pressedFlowerHotspotButton;
    [SerializeField] private Button doorHotspotButton;
    [SerializeField] private Image sheetGoldGlow;
    [SerializeField] private Image flowerSilverGlow;
    [SerializeField] private Image hanaTabHighlight;
    [SerializeField] private Image doorTabHighlight;

    [Header("Inspection Modal")]
    [SerializeField] private CanvasGroup inspectModalCanvasGroup;
    [SerializeField] private Image inspectModalImage;
    [SerializeField] private Button inspectModalCloseButton;

    [Header("Menus & Audio")]
    [SerializeField] private Button settingsIconButton;
    [SerializeField] private SettingsMenu settingsMenu;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioClip bgmClip;
    [SerializeField] private float typingSpeed = 0.030f;

    private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
    private readonly List<StoryLine> queue = new List<StoryLine>();
    private int queueIndex = 0;

    private FlowPhase currentPhase = FlowPhase.StoryIntro;
    private InspectTarget currentInspectTarget = InspectTarget.None;

    private GameObject inspectActionBar;
    private Button openBagActionButton;
    private Button takeActionButton;
    private Button dismissActionButton;

    private RectTransform objectivePromptRect;
    private CanvasGroup objectivePromptCg;
    private TextMeshProUGUI objectiveTitleText;
    private TextMeshProUGUI objectiveBodyText;
    private TextMeshProUGUI objectiveTrackerText;
    private RectTransform objectiveCheckBadge;
    private RectTransform objectiveTickShort;
    private RectTransform objectiveTickLong;
    private Coroutine objectiveAnimCoroutine;
    private Coroutine checkAnimCoroutine;

    private bool isTyping = false;
    private bool isFading = true;
    private bool isTransitioning = false;
    private bool wasTabHeld = false;
    private bool hasShownObjective = false;
    private string activeLine = "";

    private Coroutine typingCoroutine;
    private Coroutine inspectFadeCoroutine;
    private Coroutine uiFadeCoroutine;
    private readonly Dictionary<Image, Coroutine> portraitFadeCoroutines = new Dictionary<Image, Coroutine>();
    private readonly Dictionary<Image, Coroutine> portraitPopCoroutines = new Dictionary<Image, Coroutine>();
    private readonly Dictionary<Image, Vector2> portraitBasePositions = new Dictionary<Image, Vector2>();
    private readonly Dictionary<Image, string> portraitCharacters = new Dictionary<Image, string>();
    private SceneBagMenu bagMenu;
    private NotebookMenu notebookMenu;
    private DialogueChoiceUI choiceUI;

    private void Start()
    {
        if (backgroundImage != null && backgroundImage.sprite == null)
        {
            backgroundImage.sprite = GetSprite("bg_classroom_morning");
        }

        if (nextButton != null)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(OnAdvanceClicked);
        }

        WireHotspot(signUpSheetHotspotButton, OnSignUpSheetClicked);
        WireHotspot(hanaHotspotButton, OnHanaClicked);
        WireHotspot(pressedFlowerHotspotButton, OnPressedFlowerClicked);
        WireHotspot(doorHotspotButton, OnClassroomDoorClicked);
        SetHotspotsActive(false);

        if (inspectModalCloseButton != null)
        {
            inspectModalCloseButton.onClick.RemoveAllListeners();
            inspectModalCloseButton.onClick.AddListener(CloseInspectModal);
        }
        if (inspectModalCanvasGroup != null)
        {
            inspectModalCanvasGroup.alpha = 0f;
            inspectModalCanvasGroup.interactable = false;
            inspectModalCanvasGroup.blocksRaycasts = false;
            inspectModalCanvasGroup.gameObject.SetActive(false);
        }
        EnsureInspectActionBar();

        if (settingsMenu == null)
        {
            settingsMenu = Object.FindAnyObjectByType<SettingsMenu>(FindObjectsInactive.Include);
        }
        if (settingsIconButton != null && settingsMenu != null && settingsIconButton.onClick.GetPersistentEventCount() == 0)
        {
            settingsIconButton.onClick.RemoveAllListeners();
            settingsIconButton.onClick.AddListener(settingsMenu.ToggleSettings);
        }

        bagMenu = GetComponent<SceneBagMenu>();
        if (bagMenu == null) bagMenu = gameObject.AddComponent<SceneBagMenu>();
        bagMenu.Initialize(audioSource, clickClip);
        bagMenu.RegisterTargetResolver(() => currentPhase == FlowPhase.Inspecting ? (SceneBagMenu.BagTargetUseHandler)HandleBagItemUseOnTarget : null);
        bagMenu.RegisterScreenDropHandler(HandleBagItemDroppedOnScreen, HandleBagDragHover);

        if (hoverClip == null) hoverClip = Resources.Load<AudioClip>("hover");
        choiceUI = GetComponent<DialogueChoiceUI>();
        if (choiceUI == null) choiceUI = gameObject.AddComponent<DialogueChoiceUI>();
        choiceUI.Initialize(audioSource, clickClip, hoverClip);

        notebookMenu = GetComponent<NotebookMenu>();
        if (notebookMenu == null) notebookMenu = gameObject.AddComponent<NotebookMenu>();
        notebookMenu.Initialize(audioSource, clickClip, () =>
            !isFading && !isTransitioning && !IsSettingsOpen() &&
            (bagMenu == null || !bagMenu.IsOpen) &&
            (choiceUI == null || !choiceUI.IsOpen));

        CaptureBasePosition(centerPortraitImage);
        CaptureBasePosition(leftPortraitImage);
        CaptureBasePosition(rightPortraitImage);
        ApplyStage(StageLayout.None, null, false, null, false, null, false, instant: true);
        EnsureMorningBGM();

        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        StartCoroutine(FadeInSceneRoutine());
    }

    private void WireHotspot(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
        btn.gameObject.SetActive(false);
    }

    private void EnsureMorningBGM()
    {
        if (bgmSource == null)
        {
            GameObject bgmObj = GameObject.Find("BGM");
            if (bgmObj == null) bgmObj = new GameObject("BGM", typeof(AudioSource));
            bgmSource = bgmObj.GetComponent<AudioSource>();
            if (bgmSource == null) bgmSource = bgmObj.AddComponent<AudioSource>();
        }
        if (bgmClip == null) bgmClip = Resources.Load<AudioClip>("classroom_morning_bgm");

        if (bgmSource != null && bgmClip != null)
        {
            bgmSource.spatialBlend = 0f;
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;
            bgmSource.clip = bgmClip;
            bgmSource.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("BGM_Volume", 0.8f) * 0.65f);
            if (!bgmSource.isPlaying) bgmSource.Play();
        }
    }

    private IEnumerator FadeInSceneRoutine()
    {
        isFading = true;
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.blocksRaycasts = true;
            fadeOverlay.alpha = 1f;
            float elapsed = 0f;
            float dur = 1.15f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeOverlay.alpha = Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur)));
                yield return null;
            }
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
            fadeOverlay.gameObject.SetActive(false);
        }

        isFading = false;
        StartScene1IntroQueue();
    }

    private void StartScene1IntroQueue()
    {
        currentPhase = FlowPhase.StoryIntro;
        queue.Clear();

        // 1 character: Adrian narrating -> Center
        queue.Add(new StoryLine(
            "ADRIAN (NARR)",
            "Elara was always in her seat before the bell, pressing a blue flower into her notebook like it was a ritual.",
            StageLayout.SingleCenter, centerSprite: "adrian_gentle", centerSpeaking: true));

        // 2 characters: Elara (Left) & Adrian (Right)
        queue.Add(new StoryLine(
            "ELARA",
            "Don't look at me like that, Adrian. I slept fine.",
            StageLayout.TwoLeftRight,
            leftSprite: "elara_neutral", leftSpeaking: true,
            rightSprite: "adrian_tense", rightSpeaking: false));

        queue.Add(new StoryLine(
            "ADRIAN",
            "You said that before you fell asleep in chemistry last week.",
            StageLayout.TwoLeftRight,
            leftSprite: "elara_neutral", leftSpeaking: false,
            rightSprite: "adrian_awkward", rightSpeaking: true));

        queue.Add(new StoryLine(
            "",
            "(She laughs and sets a flower on his desk.)",
            StageLayout.TwoLeftRight,
            leftSprite: "elara_neutral", leftSpeaking: false,
            rightSprite: "adrian_gentle", rightSpeaking: false));

        queue.Add(new StoryLine(
            "ELARA",
            "Insurance. For tonight.",
            StageLayout.TwoLeftRight,
            leftSprite: "elara_neutral", leftSpeaking: true,
            rightSprite: "adrian_gentle", rightSpeaking: false));

        // 1 character: Hana -> Center
        queue.Add(new StoryLine(
            "HANA",
            "Sign-up sheets, everyone! Lantern committee needs hands. Elara, you're on it. Mira, you too.",
            StageLayout.SingleCenter, centerSprite: "hana_talking", centerSpeaking: true));

        // 2 characters: Elara (Left) & Mira (Right)
        queue.Add(new StoryLine(
            "",
            "(Mira stops in the doorway. Elara turns toward her, hopeful.)",
            StageLayout.TwoLeftRight,
            leftSprite: "elara_worried", leftSpeaking: false,
            rightSprite: "mira_aloof", rightSpeaking: false));

        queue.Add(new StoryLine(
            "ELARA",
            "Mira, wait. Please?",
            StageLayout.TwoLeftRight,
            leftSprite: "elara_worried", leftSpeaking: true,
            rightSprite: "mira_aloof", rightSpeaking: false));

        queue.Add(new StoryLine(
            "MIRA",
            "You don't get to ask me for things anymore.",
            StageLayout.TwoLeftRight,
            leftSprite: "elara_worried", leftSpeaking: false,
            rightSprite: "mira_serious", rightSpeaking: true));

        // Mira leaves -> 1 character in center (Elara)
        queue.Add(new StoryLine(
            "",
            "(Silence. Mira leaves with one hand pressed flat against her coat pocket. Elara's fingers tighten on her bag strap. Hana's eyes follow the bag.)",
            StageLayout.SingleCenter, centerSprite: "elara_worried", centerSpeaking: false));

        // 2 characters: Elara (Left) & Ms. Hart (Right)
        queue.Add(new StoryLine(
            "MS. HART",
            "Miss Veyne. A word after class.",
            StageLayout.TwoLeftRight,
            leftSprite: "elara_surprised", leftSpeaking: false,
            rightSprite: "ms_hart_serious", rightSpeaking: true));

        queue.Add(new StoryLine(
            "ELARA",
            "Not today, ma'am.",
            StageLayout.TwoLeftRight,
            leftSprite: "elara_worried", leftSpeaking: true,
            rightSprite: "ms_hart_serious", rightSpeaking: false));

        queue.Add(new StoryLine(
            "",
            "(Ms. Hart's jaw tightens. She lets it go, but not easily.)",
            StageLayout.TwoLeftRight,
            leftSprite: "elara_worried", leftSpeaking: false,
            rightSprite: "ms_hart_serious", rightSpeaking: false));

        queueIndex = 0;
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
        if (nextButton != null) nextButton.gameObject.SetActive(true);
        ShowCurrentLine();
    }

    private void ShowChoice1()
    {
        if (nextButton != null) nextButton.gameObject.SetActive(false);
        choiceUI.ShowChoices(
            "WHAT DO YOU FOCUS ON?",
            new[]
            {
                "Notice: Mira's hand on her pocket",
                "Notice: Ms. Hart asking for a word",
                "Say: \"Elara looked scared. Did you ask her why?\""
            },
            OnChoice1Selected
        );
    }

    private void OnChoice1Selected(int optionIndex)
    {
        currentPhase = FlowPhase.Choice1Reply;
        queue.Clear();

        if (optionIndex == 0)
        {
            PlayerPrefs.SetInt(CLUE_MIRA_POCKET, 1);
            PlayerPrefs.Save();

            queue.Add(new StoryLine(
                "ADRIAN",
                "She always did that when she was hiding something.",
                StageLayout.SingleCenter, centerSprite: "adrian_tense", centerSpeaking: true));
        }
        else if (optionIndex == 1)
        {
            PlayerPrefs.SetInt(CLUE_HART_WORD, 1);
            PlayerPrefs.Save();

            queue.Add(new StoryLine(
                "ADRIAN",
                "Ms. Hart rarely asked for a private word unless someone had filed a complaint.",
                StageLayout.SingleCenter, centerSprite: "adrian_neutral", centerSpeaking: true));
        }
        else
        {
            int trust = Mathf.Clamp(PlayerPrefs.GetInt(GreenhouseInteriorController.PREF_ADRIAN_TRUST, 2) + 1, 0, 5);
            PlayerPrefs.SetInt(GreenhouseInteriorController.PREF_ADRIAN_TRUST, trust);
            PlayerPrefs.Save();

            queue.Add(new StoryLine(
                "YOU",
                "Elara looked scared. Did you ask her why?",
                StageLayout.SingleCenter, centerSprite: "adrian_awkward", centerSpeaking: false));

            queue.Add(new StoryLine(
                "ADRIAN",
                "She said it was nothing. I should have pushed.",
                StageLayout.SingleCenter, centerSprite: "adrian_awkward", centerSpeaking: true));
        }

        queueIndex = 0;
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
        if (nextButton != null) nextButton.gameObject.SetActive(true);
        ShowCurrentLine();
    }

    private void EnterFreeLook()
    {
        currentPhase = FlowPhase.FreeLook;
        currentInspectTarget = InspectTarget.None;
        CaptureBasePosition(centerPortraitImage);
        CaptureBasePosition(leftPortraitImage);
        CaptureBasePosition(rightPortraitImage);
        ApplyStage(StageLayout.None, null, false, null, false, null, false, instant: true);
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (nextButton != null) nextButton.gameObject.SetActive(false);
        SetHotspotsActive(true);

        if (!hasShownObjective && !SheetSigned)
        {
            hasShownObjective = true;
            SlideInObjectivePrompt();
        }
    }

    private void SetHotspotsActive(bool active)
    {
        if (signUpSheetHotspotButton != null) signUpSheetHotspotButton.gameObject.SetActive(active && !SheetTaken);
        if (hanaHotspotButton != null) hanaHotspotButton.gameObject.SetActive(active && !SheetSigned);
        if (pressedFlowerHotspotButton != null) pressedFlowerHotspotButton.gameObject.SetActive(active && !PressedFlowerTaken);
        if (doorHotspotButton != null) doorHotspotButton.gameObject.SetActive(active);
        if (!active) SetTabHighlights(false);
    }

    private void SetTabHighlights(bool active)
    {
        InteractableItemHighlight sheetHl = signUpSheetHotspotButton != null ? signUpSheetHotspotButton.GetComponent<InteractableItemHighlight>() : null;
        if (sheetHl != null) sheetHl.SetHighlight(active);

        InteractableItemHighlight flowerHl = pressedFlowerHotspotButton != null ? pressedFlowerHotspotButton.GetComponent<InteractableItemHighlight>() : null;
        if (flowerHl != null) flowerHl.SetHighlight(active);

        if (hanaTabHighlight != null)
        {
            hanaTabHighlight.transform.localScale = active ? new Vector3(1.045f, 1.045f, 1f) : Vector3.one;
            hanaTabHighlight.color = active ? new Color(1f, 0.99f, 0.94f, 1f) : new Color(0.98f, 0.96f, 0.93f, 1f);
        }

        Color hlCol = active ? new Color(1f, 0.92f, 0.55f, 0.22f) : new Color(1f, 0.92f, 0.55f, 0f);
        if (doorTabHighlight != null) doorTabHighlight.color = hlCol;
    }

    public bool CanHighlightItems()
    {
        if (isFading || isTransitioning || currentPhase != FlowPhase.FreeLook) return false;
        if (bagMenu != null && bagMenu.IsOpen) return false;
        if (notebookMenu != null && notebookMenu.IsOpen) return false;
        if (choiceUI != null && choiceUI.IsOpen) return false;
        return !IsSettingsOpen();
    }

    public void PlayHoverSound()
    {
        if (hoverClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(hoverClip, SettingsMenu.GlobalSoundVolume * 0.45f);
        }
    }

    private void Update()
    {
        if (isFading || isTransitioning) return;
        bool settingsOpen = IsSettingsOpen();

        if (sheetGoldGlow != null && signUpSheetHotspotButton != null && signUpSheetHotspotButton.gameObject.activeInHierarchy)
        {
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.8f);
            sheetGoldGlow.color = !SheetTaken ? new Color(1f, 0.85f, 0.30f, pulse) : Color.clear;
        }
        if (flowerSilverGlow != null && pressedFlowerHotspotButton != null && pressedFlowerHotspotButton.gameObject.activeInHierarchy)
        {
            float pulse = 0.45f + 0.35f * Mathf.Sin(Time.unscaledTime * 3.2f);
            flowerSilverGlow.color = !PressedFlowerTaken ? new Color(0.76f, 0.88f, 1f, pulse) : Color.clear;
        }

        bool tabHeld = false;
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null)
        {
            tabHeld = UnityEngine.InputSystem.Keyboard.current.tabKey.isPressed;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        tabHeld = Input.GetKey(KeyCode.Tab);
#endif
        bool canTab = currentPhase == FlowPhase.FreeLook && !settingsOpen &&
                      (bagMenu == null || !bagMenu.IsOpen) &&
                      (notebookMenu == null || !notebookMenu.IsOpen) &&
                      (choiceUI == null || !choiceUI.IsOpen);
        bool activeTab = tabHeld && canTab;
        if (activeTab != wasTabHeld)
        {
            wasTabHeld = activeTab;
            SetTabHighlights(activeTab);
        }

        if (currentPhase == FlowPhase.FreeLook || currentPhase == FlowPhase.ChapterTransitionHold) return;
        if (bagMenu != null && bagMenu.IsOpen) return;
        if (notebookMenu != null && notebookMenu.IsOpen) return;
        if (choiceUI != null && choiceUI.IsOpen) return;
        if (settingsOpen) return;

        bool advance = false;
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            (UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame ||
             UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame))
        {
            advance = true;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            advance = true;
        }
#endif
        if (advance) OnAdvanceClicked();
    }

    private bool IsSettingsOpen()
    {
        if (settingsMenu == null || !settingsMenu.gameObject.activeInHierarchy) return false;
        CanvasGroup cg = settingsMenu.GetComponent<CanvasGroup>();
        return cg == null || cg.alpha > 0.05f;
    }

    public void OnAdvanceClicked()
    {
        if (isFading || isTransitioning) return;
        if (currentPhase == FlowPhase.FreeLook || currentPhase == FlowPhase.ChapterTransitionHold) return;
        if (bagMenu != null && bagMenu.IsOpen) return;
        if (notebookMenu != null && notebookMenu.IsOpen) return;
        if (choiceUI != null && choiceUI.IsOpen) return;
        if (IsSettingsOpen()) return;

        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        if (isTyping)
        {
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            dialogueText.text = activeLine;
            isTyping = false;
            typingCoroutine = null;
            return;
        }

        if (currentPhase == FlowPhase.Inspecting)
        {
            CloseInspectModal();
            return;
        }

        if (queueIndex < queue.Count - 1)
        {
            queueIndex++;
            ShowCurrentLine();
            return;
        }

        if (currentPhase == FlowPhase.StoryIntro)
        {
            ShowChoice1();
        }
        else if (currentPhase == FlowPhase.Choice1Reply)
        {
            EnterFreeLook();
        }
    }

    public void OnSignUpSheetClicked()
    {
        if (currentPhase != FlowPhase.FreeLook || SheetTaken || isFading || isTransitioning) return;
        currentInspectTarget = InspectTarget.SignUpSheet;
        ConfigureInspectBar(showTakeDismiss: true, showOpenBag: false);
        ShowInspectLine(GetSprite("item_lantern_sheet"), "Lantern Committee Sheet. It lies on the teacher's table with two names missing.");
    }

    public void OnPressedFlowerClicked()
    {
        if (currentPhase != FlowPhase.FreeLook || PressedFlowerTaken || isFading || isTransitioning) return;
        currentInspectTarget = InspectTarget.PressedFlower;
        ConfigureInspectBar(showTakeDismiss: true, showOpenBag: false);
        ShowInspectLine(GetSprite("item_pressed_flower"), "A Pressed Blue Flower resting beside Adrian's notebook. The petals are pressed flat with careful folds.");
    }

    public void OnHanaClicked()
    {
        if (currentPhase != FlowPhase.FreeLook || SheetSigned || isFading || isTransitioning) return;
        currentInspectTarget = InspectTarget.Hana;
        bool canOpenBag = !SheetSigned && SheetTaken;
        ConfigureInspectBar(showTakeDismiss: false, showOpenBag: canOpenBag);
        string msg = SheetSigned
            ? "Signed up for the lantern committee. Everything here is ready."
            : (SheetTaken
                ? "Hana looks up from the desk edge. \"Did you grab the sign-up sheet? Pass it over and I'll log both names.\""
                : "Hana is sitting on her desk. The Lantern Committee Sheet still needs two signatures.");
        ShowInspectWithCharacter(SheetSigned ? "hana_talking" : "hana_neutral", "HANA", msg);
    }

    public void OnClassroomDoorClicked()
    {
        if (currentPhase != FlowPhase.FreeLook || isFading || isTransitioning) return;
        if (!SheetSigned)
        {
            currentInspectTarget = InspectTarget.Door;
            ConfigureInspectBar(showTakeDismiss: false, showOpenBag: false);
            ShowInspectWithCharacter("hana_talking", "HANA", "Sign the sheet first!");
            return;
        }

        StartCoroutine(FinishClassroomSceneRoutine());
    }

    private void OnTakeInspectItemClicked()
    {
        if (clickClip != null && audioSource != null) audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);

        if (currentInspectTarget == InspectTarget.SignUpSheet && !SheetTaken)
        {
            SheetTaken = true;
            GameInventory.AddItem("Lantern Committee Sheet");
            if (bagMenu != null) bagMenu.RefreshBagUI();
            if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
            if (signUpSheetHotspotButton != null) signUpSheetHotspotButton.gameObject.SetActive(false);
            if (objectiveBodyText != null)
            {
                objectiveBodyText.text = "Use the Lantern Committee Sheet on Hana (drag from your bag or click Hana -> Open Bag).";
            }
            CloseInspectModal(true);
        }
        else if (currentInspectTarget == InspectTarget.PressedFlower && !PressedFlowerTaken)
        {
            PressedFlowerTaken = true;
            GameInventory.AddItem("Pressed Blue Flower");
            if (bagMenu != null) bagMenu.RefreshBagUI();
            if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
            if (pressedFlowerHotspotButton != null) pressedFlowerHotspotButton.gameObject.SetActive(false);
            CloseInspectModal(true);
        }
    }

    private void OnDismissInspectItemClicked()
    {
        if (clickClip != null && audioSource != null) audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        CloseInspectModal(true);
    }

    private void OnOpenBagForTargetClicked()
    {
        if (currentPhase != FlowPhase.Inspecting || bagMenu == null) return;
        if (isTyping)
        {
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            dialogueText.text = activeLine;
            isTyping = false;
        }
        bagMenu.OpenForTarget(HandleBagItemUseOnTarget);
    }

    private bool HandleBagItemUseOnTarget(string itemName, out string feedbackMessage)
    {
        if (currentInspectTarget == InspectTarget.Hana && !SheetSigned && itemName == "Lantern Committee Sheet")
        {
            CompleteSheetGate();
            feedbackMessage = "";
            return true;
        }
        feedbackMessage = "This item cannot be used here.";
        return false;
    }

    private void HandleBagDragHover(bool isDragging, string itemName, Vector2 screenPos)
    {
        bool overHana = !SheetSigned && isDragging && IsScreenPointOverHotspot(hanaHotspotButton, screenPos, 28f);
        if (hanaTabHighlight != null)
        {
            hanaTabHighlight.transform.localScale = overHana ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;
            hanaTabHighlight.color = overHana ? new Color(1f, 0.99f, 0.94f, 1f) : new Color(0.98f, 0.96f, 0.93f, 1f);
        }
    }

    private bool HandleBagItemDroppedOnScreen(string itemName, Vector2 screenPos, out string feedbackMessage)
    {
        if (!SheetSigned && IsScreenPointOverHotspot(hanaHotspotButton, screenPos, 28f))
        {
            if (itemName == "Lantern Committee Sheet")
            {
                CompleteSheetGate();
                feedbackMessage = "";
                return true;
            }
            feedbackMessage = "This item cannot be used on this person.";
            return false;
        }
        feedbackMessage = "";
        return false;
    }

    private void CompleteSheetGate()
    {
        SheetSigned = true;
        GameInventory.RemoveItem("Lantern Committee Sheet");
        if (bagMenu != null) bagMenu.RefreshBagUI();
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
        if (hanaHotspotButton != null) hanaHotspotButton.gameObject.SetActive(false);

        if (inspectActionBar != null) inspectActionBar.SetActive(false);
        if (objectiveTrackerText != null)
        {
            objectiveTrackerText.text = "1/1";
            objectiveTrackerText.color = new Color(0.75f, 1f, 0.85f, 1f);
        }
        if (objectiveBodyText != null) objectiveBodyText.text = "Lantern Committee Sheet signed! Leave through the classroom door.";
        if (checkAnimCoroutine != null) StopCoroutine(checkAnimCoroutine);
        checkAnimCoroutine = StartCoroutine(PlayCheckAnimationRoutine());
        FadeOutObjectivePromptToRight(1.6f);

        currentInspectTarget = InspectTarget.Hana;
        ShowInspectWithCharacter("hana_talking", "HANA", "All signed! Thanks—head on out to the courtyard whenever you're ready.");
    }

    private IEnumerator FinishClassroomSceneRoutine()
    {
        isTransitioning = true;
        currentPhase = FlowPhase.ChapterTransitionHold;
        SetHotspotsActive(false);

        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        float startBgmVol = bgmSource != null ? bgmSource.volume : 0f;
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.blocksRaycasts = true;
        }

        float elapsed = 0f;
        float dur = 1.0f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
            if (fadeOverlay != null) fadeOverlay.alpha = Mathf.Lerp(0f, 1f, s);
            if (bgmSource != null) bgmSource.volume = Mathf.Lerp(startBgmVol, 0f, s);
            yield return null;
        }

        if (fadeOverlay != null) fadeOverlay.alpha = 1f;
        if (bgmSource != null)
        {
            bgmSource.volume = 0f;
            bgmSource.Stop();
        }

        // Next scene (Scene 2: Festival Preparations) if added later; otherwise fade back cleanly with courtyard message
        if (Application.CanStreamedLevelBeLoaded("FestivalCourtyardScene"))
        {
            SceneManager.LoadScene("FestivalCourtyardScene");
        }
        else
        {
            if (fadeOverlay != null)
            {
                float backElapsed = 0f;
                while (backElapsed < 0.7f)
                {
                    backElapsed += Time.unscaledDeltaTime;
                    fadeOverlay.alpha = Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(backElapsed / 0.7f)));
                    yield return null;
                }
                fadeOverlay.alpha = 0f;
                fadeOverlay.blocksRaycasts = false;
                fadeOverlay.gameObject.SetActive(false);
            }
            EnsureMorningBGM();
            isTransitioning = false;
            currentPhase = FlowPhase.Inspecting;
            currentInspectTarget = InspectTarget.Door;
            ConfigureInspectBar(false, false);
            if (nextButton != null) nextButton.gameObject.SetActive(true);
            ShowInspectWithCharacter("adrian_gentle", "ADRIAN (NARR)", "After the morning bell, everyone headed out to the courtyard for festival preparations. (End of built Scene 1.)");
        }
    }

    private void ShowCurrentLine()
    {
        if (queueIndex < 0 || queueIndex >= queue.Count) return;
        StoryLine s = queue[queueIndex];

        ApplyStage(s.layout, s.centerSprite, s.centerSpeaking, s.leftSprite, s.leftSpeaking, s.rightSprite, s.rightSpeaking);
        ShowDialogueLine(s.speaker, s.text);
    }

    private void ShowInspectLine(Sprite modalSprite, string text)
    {
        if (clickClip != null && audioSource != null) audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        currentPhase = FlowPhase.Inspecting;
        SetHotspotsActive(false);
        CaptureBasePosition(centerPortraitImage);
        CaptureBasePosition(leftPortraitImage);
        CaptureBasePosition(rightPortraitImage);
        ApplyStage(StageLayout.None, null, false, null, false, null, false, instant: true);

        if (inspectModalImage != null && modalSprite != null)
        {
            inspectModalImage.sprite = modalSprite;
            inspectModalImage.preserveAspect = true;
            inspectModalImage.color = Color.white;
        }
        if (inspectModalCanvasGroup != null)
        {
            inspectModalCanvasGroup.gameObject.SetActive(true);
            inspectModalCanvasGroup.interactable = true;
            inspectModalCanvasGroup.blocksRaycasts = true;
            if (inspectFadeCoroutine != null) StopCoroutine(inspectFadeCoroutine);
            inspectFadeCoroutine = StartCoroutine(FadeCanvasGroupRoutine(inspectModalCanvasGroup, 1f, 0.22f, false));
        }
        if (nextButton != null) nextButton.gameObject.SetActive(true);
        ShowDialogueLine("", text);
    }

    private void ShowInspectWithCharacter(string centerSpriteName, string speaker, string text)
    {
        if (clickClip != null && audioSource != null) audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        currentPhase = FlowPhase.Inspecting;
        SetHotspotsActive(false);
        if (inspectModalCanvasGroup != null) inspectModalCanvasGroup.gameObject.SetActive(false);
        ApplyStage(StageLayout.SingleCenter, centerSprite: centerSpriteName, centerSpeaking: true);
        if (nextButton != null) nextButton.gameObject.SetActive(true);
        ShowDialogueLine(speaker, text);
    }

    public void CloseInspectModal()
    {
        CloseInspectModal(false);
    }

    public void CloseInspectModal(bool forceClose)
    {
        if (currentPhase != FlowPhase.Inspecting) return;
        if (!forceClose && bagMenu != null && bagMenu.IsOpen) return;
        if (isTyping)
        {
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            dialogueText.text = activeLine;
            isTyping = false;
            typingCoroutine = null;
            if (!forceClose) return;
        }
        if (clickClip != null && audioSource != null) audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        if (inspectActionBar != null) inspectActionBar.SetActive(false);
        if (inspectModalCanvasGroup != null && inspectModalCanvasGroup.gameObject.activeSelf)
        {
            inspectModalCanvasGroup.interactable = false;
            inspectModalCanvasGroup.blocksRaycasts = false;
            if (inspectFadeCoroutine != null) StopCoroutine(inspectFadeCoroutine);
            inspectFadeCoroutine = StartCoroutine(FadeCanvasGroupRoutine(inspectModalCanvasGroup, 0f, 0.18f, true));
        }
        EnterFreeLook();
    }

    private void ApplyStage(
        StageLayout layout,
        string centerSprite = null, bool centerSpeaking = false,
        string leftSprite = null, bool leftSpeaking = false,
        string rightSprite = null, bool rightSpeaking = false,
        bool instant = false)
    {
        SetPortrait(centerPortraitImage, layout == StageLayout.SingleCenter ? centerSprite : null, centerSpeaking, instant);
        SetPortrait(leftPortraitImage, layout == StageLayout.TwoLeftRight ? leftSprite : null, leftSpeaking, instant);
        SetPortrait(rightPortraitImage, layout == StageLayout.TwoLeftRight ? rightSprite : null, rightSpeaking, instant);
    }

    private static string GetCharacterKey(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName)) return "";
        int lastUnderscore = spriteName.LastIndexOf('_');
        return lastUnderscore > 0 ? spriteName.Substring(0, lastUnderscore) : spriteName;
    }

    private void SetPortrait(Image img, string spriteName, bool isSpeaking, bool instant)
    {
        if (img == null) return;

        if (portraitFadeCoroutines.TryGetValue(img, out Coroutine running) && running != null)
        {
            StopCoroutine(running);
            portraitFadeCoroutines[img] = null;
        }
        if (portraitPopCoroutines.TryGetValue(img, out Coroutine runningPop) && runningPop != null)
        {
            StopCoroutine(runningPop);
            portraitPopCoroutines[img] = null;
        }
        Vector2 basePos = CaptureBasePosition(img);

        if (string.IsNullOrEmpty(spriteName))
        {
            portraitCharacters[img] = "";
            img.rectTransform.anchoredPosition = basePos;
            if (instant || !img.gameObject.activeInHierarchy)
            {
                SetCgAlpha(img.gameObject, 0f);
                img.gameObject.SetActive(false);
                return;
            }
            CanvasGroup cgOut = EnsureCg(img.gameObject);
            if (cgOut.alpha <= 0.01f)
            {
                cgOut.alpha = 0f;
                img.gameObject.SetActive(false);
                return;
            }
            portraitFadeCoroutines[img] = StartCoroutine(FadePortraitRoutine(img, 0f, 0.20f, deactivateOnZero: true));
            return;
        }

        bool wasActive = img.gameObject.activeSelf;
        string prevKey = portraitCharacters.TryGetValue(img, out string k) ? k : "";
        string nextKey = GetCharacterKey(spriteName);
        CanvasGroup cg = EnsureCg(img.gameObject);
        bool enteringOrChanged = !wasActive || cg.alpha < 0.05f || (!string.IsNullOrEmpty(prevKey) && prevKey != nextKey);

        Sprite sp = GetSprite(spriteName);
        if (sp != null) img.sprite = sp;
        img.preserveAspect = true;
        img.color = isSpeaking ? Color.white : new Color(0.58f, 0.60f, 0.68f, 1f);
        img.rectTransform.anchoredPosition = basePos;
        img.rectTransform.localScale = isSpeaking ? new Vector3(1.028f, 1.028f, 1f) : new Vector3(0.985f, 0.985f, 1f);
        portraitCharacters[img] = nextKey;
        img.gameObject.SetActive(true);

        if (instant)
        {
            cg.alpha = 1f;
            return;
        }

        if (isSpeaking)
        {
            portraitPopCoroutines[img] = StartCoroutine(PlaySpeakPopRoutine(img, basePos));
        }

        if (enteringOrChanged)
        {
            cg.alpha = 0f;
            portraitFadeCoroutines[img] = StartCoroutine(FadePortraitRoutine(img, 1f, 0.22f, deactivateOnZero: false));
        }
        else if (cg.alpha < 0.99f)
        {
            portraitFadeCoroutines[img] = StartCoroutine(FadePortraitRoutine(img, 1f, 0.16f, deactivateOnZero: false));
        }
    }

    private Vector2 CaptureBasePosition(Image img)
    {
        if (img == null) return Vector2.zero;
        if (!portraitBasePositions.TryGetValue(img, out Vector2 pos))
        {
            pos = img.rectTransform.anchoredPosition;
            portraitBasePositions[img] = pos;
        }
        return pos;
    }

    private IEnumerator PlaySpeakPopRoutine(Image img, Vector2 basePos)
    {
        if (img == null) yield break;
        RectTransform rt = img.rectTransform;
        float dur = 0.18f;
        float upPhase = 0.40f;
        float elapsed = 0f;
        Vector3 startScale = new Vector3(0.97f, 0.97f, 1f);
        Vector3 peakScale = new Vector3(1.072f, 1.072f, 1f);
        Vector3 endScale = new Vector3(1.028f, 1.028f, 1f);

        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            if (t < upPhase)
            {
                float s = Mathf.SmoothStep(0f, 1f, t / upPhase);
                rt.localScale = Vector3.Lerp(startScale, peakScale, s);
                rt.anchoredPosition = basePos + new Vector2(0f, Mathf.Lerp(0f, 9f, s));
            }
            else
            {
                float s = Mathf.SmoothStep(0f, 1f, (t - upPhase) / (1f - upPhase));
                rt.localScale = Vector3.Lerp(peakScale, endScale, s);
                rt.anchoredPosition = basePos + new Vector2(0f, Mathf.Lerp(9f, 0f, s));
            }
            yield return null;
        }

        rt.localScale = endScale;
        rt.anchoredPosition = basePos;
        portraitPopCoroutines[img] = null;
    }

    private IEnumerator FadePortraitRoutine(Image img, float targetAlpha, float duration, bool deactivateOnZero)
    {
        if (img == null) yield break;
        CanvasGroup cg = EnsureCg(img.gameObject);
        float startAlpha = cg.alpha;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            cg.alpha = Mathf.Lerp(startAlpha, targetAlpha, s);
            yield return null;
        }
        cg.alpha = targetAlpha;
        if (deactivateOnZero && targetAlpha <= 0.01f)
        {
            img.gameObject.SetActive(false);
        }
        portraitFadeCoroutines[img] = null;
    }

    private void ShowDialogueLine(string rawSpeaker, string line)
    {
        bool boxOpening = dialoguePanel != null && !dialoguePanel.activeSelf;
        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        if (boxOpening)
        {
            if (uiFadeCoroutine != null) StopCoroutine(uiFadeCoroutine);
            uiFadeCoroutine = StartCoroutine(FadeInBoxRoutine());
        }
        else
        {
            if (uiFadeCoroutine != null)
            {
                StopCoroutine(uiFadeCoroutine);
                uiFadeCoroutine = null;
            }
            SetCgAlpha(dialoguePanel, 1f);
        }

        string sp = rawSpeaker;
        if (sp == "YOU")
        {
            string saved = PlayerPrefs.GetString(OpeningSceneController.PLAYER_NAME_PREF_KEY, "Player");
            sp = string.IsNullOrWhiteSpace(saved) ? "Player" : saved.Trim();
        }
        bool hasSpeaker = !string.IsNullOrEmpty(sp);
        if (speakerPlateObject != null) speakerPlateObject.SetActive(hasSpeaker);
        if (speakerNameText != null)
        {
            speakerNameText.text = hasSpeaker ? $"<b>{sp}</b>" : "";
            speakerNameText.gameObject.SetActive(hasSpeaker);
        }

        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        activeLine = line;
        typingCoroutine = StartCoroutine(TypeRoutine(line));
    }

    private IEnumerator FadeInBoxRoutine()
    {
        CanvasGroup boxCg = EnsureCg(dialoguePanel);
        if (boxCg != null) boxCg.alpha = 0f;

        float elapsed = 0f;
        float dur = 0.22f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
            if (boxCg != null) boxCg.alpha = a;
            yield return null;
        }
        if (boxCg != null) boxCg.alpha = 1f;
        uiFadeCoroutine = null;
    }

    private static void SetCgAlpha(GameObject go, float a)
    {
        if (go == null) return;
        CanvasGroup cg = go.GetComponent<CanvasGroup>();
        if (cg != null) cg.alpha = a;
    }

    private static CanvasGroup EnsureCg(GameObject go)
    {
        if (go == null) return null;
        CanvasGroup cg = go.GetComponent<CanvasGroup>();
        if (cg == null) cg = go.AddComponent<CanvasGroup>();
        return cg;
    }

    private IEnumerator TypeRoutine(string line)
    {
        isTyping = true;
        dialogueText.text = "";
        for (int i = 0; i < line.Length; i++)
        {
            dialogueText.text += line[i];
            yield return new WaitForSeconds(typingSpeed);
        }
        isTyping = false;
        typingCoroutine = null;
    }

    private bool IsScreenPointOverHotspot(Button btn, Vector2 screenPos, float paddingPx = 0f)
    {
        if (btn == null || !btn.gameObject.activeInHierarchy) return false;
        RectTransform rt = btn.GetComponent<RectTransform>();
        if (rt == null) return false;
        Vector3[] corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        return screenPos.x >= corners[0].x - paddingPx && screenPos.x <= corners[2].x + paddingPx &&
               screenPos.y >= corners[0].y - paddingPx && screenPos.y <= corners[2].y + paddingPx;
    }

    private IEnumerator FadeCanvasGroupRoutine(CanvasGroup cg, float targetAlpha, float duration, bool deactivateOnZero)
    {
        float startAlpha = cg.alpha;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }
        cg.alpha = targetAlpha;
        if (deactivateOnZero && targetAlpha <= 0.01f) cg.gameObject.SetActive(false);
        inspectFadeCoroutine = null;
    }

    private void EnsureInspectActionBar()
    {
        Transform host = transform;
        Transform existing = host.Find("InspectActionBar");
        if (existing != null)
        {
            inspectActionBar = existing.gameObject;
            if (takeActionButton == null) takeActionButton = existing.Find("TakeButton")?.GetComponent<Button>();
            if (dismissActionButton == null) dismissActionButton = existing.Find("DismissButton")?.GetComponent<Button>();
            if (openBagActionButton == null) openBagActionButton = existing.Find("OpenBagButton")?.GetComponent<Button>();
            return;
        }

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        inspectActionBar = new GameObject("InspectActionBar", typeof(RectTransform));
        inspectActionBar.transform.SetParent(host, false);
        Transform fadeTf = transform.Find("BlackFadeOverlay");
        if (fadeTf != null) inspectActionBar.transform.SetSiblingIndex(fadeTf.GetSiblingIndex());

        RectTransform barRect = inspectActionBar.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0.36f, 0.305f);
        barRect.anchorMax = new Vector2(0.64f, 0.365f);
        barRect.offsetMin = Vector2.zero;
        barRect.offsetMax = Vector2.zero;

        takeActionButton = CreateActionBtn(inspectActionBar.transform, "TakeButton", "Take Item", new Vector2(0.02f, 0f), new Vector2(0.48f, 1f), font, OnTakeInspectItemClicked);
        dismissActionButton = CreateActionBtn(inspectActionBar.transform, "DismissButton", "Dismiss", new Vector2(0.52f, 0f), new Vector2(0.98f, 1f), font, OnDismissInspectItemClicked);
        openBagActionButton = CreateActionBtn(inspectActionBar.transform, "OpenBagButton", "Open Bag", new Vector2(0.24f, 0f), new Vector2(0.76f, 1f), font, OnOpenBagForTargetClicked);

        inspectActionBar.SetActive(false);
    }

    private Button CreateActionBtn(Transform parent, string name, string label, Vector2 min, Vector2 max, TMP_FontAsset font, UnityEngine.Events.UnityAction onClick)
    {
        GameObject bObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
        bObj.transform.SetParent(parent, false);
        RectTransform br = bObj.GetComponent<RectTransform>();
        br.anchorMin = min;
        br.anchorMax = max;
        br.offsetMin = Vector2.zero;
        br.offsetMax = Vector2.zero;
        bObj.GetComponent<Image>().color = new Color(0.14f, 0.36f, 0.42f, 0.96f);
        Outline ol = bObj.GetComponent<Outline>();
        ol.effectColor = new Color(0.96f, 0.84f, 0.54f, 0.95f);
        ol.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject tObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        tObj.transform.SetParent(bObj.transform, false);
        RectTransform tr = tObj.GetComponent<RectTransform>();
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = tObj.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        if (font != null) tmp.font = font;
        tmp.fontSize = 18;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        Button btn = bObj.GetComponent<Button>();
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.18f, 1.18f, 1.24f, 1f);
        cb.pressedColor = new Color(0.82f, 0.84f, 0.88f, 1f);
        btn.colors = cb;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(onClick);
        return btn;
    }

    private void ConfigureInspectBar(bool showTakeDismiss, bool showOpenBag)
    {
        EnsureInspectActionBar();
        if (takeActionButton != null) takeActionButton.gameObject.SetActive(showTakeDismiss);
        if (dismissActionButton != null) dismissActionButton.gameObject.SetActive(showTakeDismiss);
        if (openBagActionButton != null) openBagActionButton.gameObject.SetActive(showOpenBag);
        if (inspectActionBar != null)
        {
            inspectActionBar.SetActive(showTakeDismiss || showOpenBag);
            Transform dialogTf = dialoguePanel != null ? dialoguePanel.transform : transform.Find("DialogueBox");
            if (dialogTf != null)
            {
                inspectActionBar.transform.SetSiblingIndex(dialogTf.GetSiblingIndex() + 1);
            }
            else
            {
                inspectActionBar.transform.SetAsLastSibling();
            }
        }
    }

    private void EnsureObjectivePromptBox()
    {
        Transform existing = transform.Find("ClassroomObjectivePrompt");
        if (existing != null)
        {
            objectivePromptRect = existing.GetComponent<RectTransform>();
            objectivePromptCg = existing.GetComponent<CanvasGroup>();
            return;
        }

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        Sprite frameSprite = GetSprite("tutorial_prompt_frame");

        GameObject boxObj = new GameObject("ClassroomObjectivePrompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        boxObj.transform.SetParent(transform, false);
        Transform fadeTf = transform.Find("BlackFadeOverlay");
        if (fadeTf != null) boxObj.transform.SetSiblingIndex(fadeTf.GetSiblingIndex());

        objectivePromptRect = boxObj.GetComponent<RectTransform>();
        objectivePromptRect.anchorMin = new Vector2(1f, 1f);
        objectivePromptRect.anchorMax = new Vector2(1f, 1f);
        objectivePromptRect.pivot = new Vector2(1f, 1f);
        objectivePromptRect.anchoredPosition = new Vector2(610f, -18f);
        objectivePromptRect.sizeDelta = new Vector2(570f, 250f);

        Image bgImg = boxObj.GetComponent<Image>();
        if (frameSprite != null)
        {
            bgImg.sprite = frameSprite;
            bgImg.preserveAspect = true;
            bgImg.color = Color.white;
        }
        else bgImg.color = new Color(0.58f, 0.34f, 0.40f, 0.96f);
        bgImg.raycastTarget = false;

        objectivePromptCg = boxObj.GetComponent<CanvasGroup>();
        objectivePromptCg.alpha = 0f;
        objectivePromptCg.interactable = false;
        objectivePromptCg.blocksRaycasts = false;

        objectiveTitleText = CreatePromptText(boxObj.transform, "TitleText", "ITEM GATE: Lantern Sheet", new Vector2(0.158f, 0.650f), new Vector2(0.600f, 0.760f), font, 17, new Color(1f, 0.94f, 0.76f, 1f));
        objectiveBodyText = CreatePromptText(boxObj.transform, "BodyText", "Take the Lantern Committee Sheet from the teacher's table, then use it on Hana. Hold Tab to highlight.", new Vector2(0.075f, 0.365f), new Vector2(0.895f, 0.605f), font, 17, Color.white);
        CreatePromptText(boxObj.transform, "RequiredLabel", "Required", new Vector2(0.610f, 0.242f), new Vector2(0.762f, 0.352f), font, 16, new Color(0.38f, 0.16f, 0.20f, 1f), TextAlignmentOptions.Center);
        objectiveTrackerText = CreatePromptText(boxObj.transform, "TrackerText", "0/1", new Vector2(0.768f, 0.252f), new Vector2(0.855f, 0.332f), font, 15, Color.white, TextAlignmentOptions.Center);

        GameObject checkObj = new GameObject("CheckBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        checkObj.transform.SetParent(boxObj.transform, false);
        objectiveCheckBadge = checkObj.GetComponent<RectTransform>();
        objectiveCheckBadge.anchorMin = new Vector2(0.900f, 0.292f);
        objectiveCheckBadge.anchorMax = new Vector2(0.900f, 0.292f);
        objectiveCheckBadge.pivot = new Vector2(0.5f, 0.5f);
        objectiveCheckBadge.sizeDelta = new Vector2(24f, 24f);
        objectiveCheckBadge.localScale = Vector3.zero;
        checkObj.GetComponent<Image>().color = new Color(0.18f, 0.66f, 0.46f, 1f);
        Outline cOl = checkObj.GetComponent<Outline>();
        cOl.effectColor = new Color(0.96f, 0.86f, 0.56f, 0.95f);
        cOl.effectDistance = new Vector2(1.2f, -1.2f);

        GameObject tick1 = new GameObject("TickShort", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        tick1.transform.SetParent(checkObj.transform, false);
        objectiveTickShort = tick1.GetComponent<RectTransform>();
        objectiveTickShort.anchorMin = new Vector2(0.5f, 0.5f);
        objectiveTickShort.anchorMax = new Vector2(0.5f, 0.5f);
        objectiveTickShort.pivot = new Vector2(0f, 0.5f);
        objectiveTickShort.anchoredPosition = new Vector2(-6f, -1f);
        objectiveTickShort.sizeDelta = new Vector2(7f, 2.6f);
        objectiveTickShort.localRotation = Quaternion.Euler(0f, 0f, -45f);
        objectiveTickShort.localScale = new Vector3(0f, 1f, 1f);
        tick1.GetComponent<Image>().color = Color.white;

        GameObject tick2 = new GameObject("TickLong", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        tick2.transform.SetParent(checkObj.transform, false);
        objectiveTickLong = tick2.GetComponent<RectTransform>();
        objectiveTickLong.anchorMin = new Vector2(0.5f, 0.5f);
        objectiveTickLong.anchorMax = new Vector2(0.5f, 0.5f);
        objectiveTickLong.pivot = new Vector2(0f, 0.5f);
        objectiveTickLong.anchoredPosition = new Vector2(-2f, -4.5f);
        objectiveTickLong.sizeDelta = new Vector2(12f, 2.6f);
        objectiveTickLong.localRotation = Quaternion.Euler(0f, 0f, 45f);
        objectiveTickLong.localScale = new Vector3(0f, 1f, 1f);
        tick2.GetComponent<Image>().color = Color.white;

        checkObj.SetActive(false);
        boxObj.SetActive(false);
    }

    private TextMeshProUGUI CreatePromptText(Transform parent, string name, string text, Vector2 min, Vector2 max, TMP_FontAsset font, int size, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(Outline));
        obj.transform.SetParent(parent, false);
        RectTransform r = obj.GetComponent<RectTransform>();
        r.anchorMin = min;
        r.anchorMax = max;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.alignment = align;
        tmp.color = color;
        tmp.raycastTarget = false;
        Outline ol = obj.GetComponent<Outline>();
        ol.effectColor = new Color(0.28f, 0.12f, 0.16f, 0.92f);
        ol.effectDistance = new Vector2(1.1f, -1.1f);
        return tmp;
    }

    private void SlideInObjectivePrompt()
    {
        EnsureObjectivePromptBox();
        if (objectivePromptRect == null || objectivePromptCg == null) return;
        objectivePromptRect.gameObject.SetActive(true);
        if (objectiveAnimCoroutine != null) StopCoroutine(objectiveAnimCoroutine);
        objectiveAnimCoroutine = StartCoroutine(AnimateObjectivePromptRoutine(600f, -24f, 0f, 1f, 0.38f, false));
    }

    private void FadeOutObjectivePromptToRight(float delaySeconds)
    {
        if (objectivePromptRect == null || objectivePromptCg == null || !objectivePromptRect.gameObject.activeSelf) return;
        if (objectiveAnimCoroutine != null) StopCoroutine(objectiveAnimCoroutine);
        objectiveAnimCoroutine = StartCoroutine(DelayedCloseObjectiveRoutine(delaySeconds));
    }

    private IEnumerator DelayedCloseObjectiveRoutine(float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        yield return AnimateObjectivePromptRoutine(objectivePromptRect.anchoredPosition.x, 600f, objectivePromptCg.alpha, 0f, 0.35f, true);
    }

    private IEnumerator AnimateObjectivePromptRoutine(float fromX, float toX, float fromAlpha, float toAlpha, float duration, bool deactivateOnComplete)
    {
        float y = -18f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float smooth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            if (objectivePromptRect != null) objectivePromptRect.anchoredPosition = new Vector2(Mathf.Lerp(fromX, toX, smooth), y);
            if (objectivePromptCg != null) objectivePromptCg.alpha = Mathf.Lerp(fromAlpha, toAlpha, smooth);
            yield return null;
        }
        if (objectivePromptRect != null)
        {
            objectivePromptRect.anchoredPosition = new Vector2(toX, y);
            if (deactivateOnComplete) objectivePromptRect.gameObject.SetActive(false);
        }
        if (objectivePromptCg != null) objectivePromptCg.alpha = toAlpha;
        objectiveAnimCoroutine = null;
    }

    private IEnumerator PlayCheckAnimationRoutine()
    {
        if (objectiveCheckBadge == null) yield break;
        objectiveCheckBadge.gameObject.SetActive(true);
        objectiveCheckBadge.localScale = Vector3.zero;
        if (objectiveTickShort != null) objectiveTickShort.localScale = new Vector3(0f, 1f, 1f);
        if (objectiveTickLong != null) objectiveTickLong.localScale = new Vector3(0f, 1f, 1f);

        float elapsed = 0f;
        while (elapsed < 0.28f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / 0.28f);
            float s = t < 0.65f
                ? Mathf.Lerp(0f, 1.32f, Mathf.SmoothStep(0f, 1f, t / 0.65f))
                : Mathf.Lerp(1.32f, 1f, Mathf.SmoothStep(0f, 1f, (t - 0.65f) / 0.35f));
            objectiveCheckBadge.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        objectiveCheckBadge.localScale = Vector3.one;

        elapsed = 0f;
        while (elapsed < 0.14f)
        {
            elapsed += Time.unscaledDeltaTime;
            if (objectiveTickShort != null) objectiveTickShort.localScale = new Vector3(Mathf.Clamp01(elapsed / 0.14f), 1f, 1f);
            yield return null;
        }
        if (objectiveTickShort != null) objectiveTickShort.localScale = Vector3.one;

        elapsed = 0f;
        while (elapsed < 0.14f)
        {
            elapsed += Time.unscaledDeltaTime;
            if (objectiveTickLong != null) objectiveTickLong.localScale = new Vector3(Mathf.Clamp01(elapsed / 0.14f), 1f, 1f);
            yield return null;
        }
        if (objectiveTickLong != null) objectiveTickLong.localScale = Vector3.one;
        checkAnimCoroutine = null;
    }

    private Sprite GetSprite(string resourceName)
    {
        if (string.IsNullOrEmpty(resourceName)) return null;
        if (spriteCache.TryGetValue(resourceName, out Sprite cached) && cached != null) return cached;

        Texture2D tex = Resources.Load<Texture2D>(resourceName);
        Sprite sp = Resources.Load<Sprite>(resourceName);
        if (sp == null || (tex != null && sp.rect.width < tex.width * 0.65f))
        {
            if (tex != null) sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
        if (sp != null) spriteCache[resourceName] = sp;
        return sp;
    }
}
