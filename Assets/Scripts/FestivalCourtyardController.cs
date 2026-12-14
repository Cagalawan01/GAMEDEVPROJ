using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class FestivalCourtyardController : MonoBehaviour
{
    public const string SCENE_NAME = "FestivalCourtyardScene";
    public const string CLUE_ORIGINAL_SCHEDULE = "CLUE_ORIGINAL_SCHEDULE";
    public const string CLUE_TORN_PAPER = "CLUE_TORN_PAPER";
    public const string CLUE_ELARA_SPEECH = "CLUE_ELARA_SPEECH";
    public const string FLAG_FELIX_MIC_CH2 = "FLAG_FELIX_MIC_CH2";

    public static bool CardTaken = false;
    public static bool BarrierCleared = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionStatics()
    {
        CardTaken = false;
        BarrierCleared = false;
    }

    public static void ResetScene2Flags()
    {
        CardTaken = false;
        BarrierCleared = false;
        PlayerPrefs.SetInt(CLUE_ORIGINAL_SCHEDULE, 0);
        PlayerPrefs.SetInt(CLUE_TORN_PAPER, 0);
        PlayerPrefs.SetInt(CLUE_ELARA_SPEECH, 0);
        PlayerPrefs.SetInt(FLAG_FELIX_MIC_CH2, 0);
        PlayerPrefs.Save();
    }

    private enum FlowPhase
    {
        StoryIntro,
        Choice2Reply,
        FreeLook,
        Inspecting,
        ChapterTransitionHold
    }

    private enum StageLayout
    {
        None,
        SingleCenter,
        TwoLeftRight
    }

    private enum InspectTarget
    {
        None,
        ScheduleCardStack,
        ScheduleBoard,
        StageBarrier,
        LanternCrates,
        Celeste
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
            StageLayout layout = StageLayout.None,
            string centerSprite = null, bool centerSpeaking = false,
            string leftSprite = null, bool leftSpeaking = false,
            string rightSprite = null, bool rightSpeaking = false)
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

    [Header("Scene 2 Courtyard Hotspots")]
    [SerializeField] private Button scheduleStackHotspotButton;
    [SerializeField] private Button scheduleBoardHotspotButton;
    [SerializeField] private Button stageBarrierHotspotButton;
    [SerializeField] private Button cratesHotspotButton;
    [SerializeField] private Button celesteHotspotButton;
    [SerializeField] private Button felixHotspotButton;
    [SerializeField] private Image stackGoldGlow;
    [SerializeField] private Image boardTabHighlight;
    [SerializeField] private Image barrierTabHighlight;
    [SerializeField] private Image cratesTabHighlight;
    [SerializeField] private Image celesteTabHighlight;
    [SerializeField] private Image felixTabHighlight;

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
    private bool pendingSceneAdvance = false;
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
    private RectTransform celesteShadowRect;
    private RectTransform felixShadowRect;
    private Vector2 celesteVisualBasePos;
    private Vector2 felixVisualBasePos;
    private bool celesteHovered = false;
    private bool felixHovered = false;
    private bool felixDragHovered = false;

    private void Start()
    {
        if (backgroundImage != null && backgroundImage.sprite == null)
        {
            backgroundImage.sprite = GetSprite("bg_courtyard_festival");
        }

        if (nextButton != null)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(OnAdvanceClicked);
        }

        WireHotspot(scheduleStackHotspotButton, OnScheduleStackClicked);
        WireHotspot(scheduleBoardHotspotButton, OnScheduleBoardClicked);
        WireHotspot(stageBarrierHotspotButton, OnStageBarrierClicked);
        WireHotspot(cratesHotspotButton, OnCratesClicked);
        WireHotspot(celesteHotspotButton, OnCelesteClicked);
        WireHotspot(felixHotspotButton, OnStageBarrierClicked);
        WireCharacterAmbient(celesteHotspotButton, celesteTabHighlight, out celesteShadowRect, out celesteVisualBasePos, hovered => celesteHovered = hovered);
        WireCharacterAmbient(felixHotspotButton, felixTabHighlight, out felixShadowRect, out felixVisualBasePos, hovered => felixHovered = hovered);
        SetHotspotsActive(false);

        if (inspectModalCloseButton != null)
        {
            inspectModalCloseButton.onClick.RemoveAllListeners();
            inspectModalCloseButton.onClick.AddListener(() => CloseInspectModal(false));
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

        notebookMenu = GetComponent<NotebookMenu>();
        if (notebookMenu == null) notebookMenu = gameObject.AddComponent<NotebookMenu>();
        notebookMenu.Initialize(audioSource, clickClip, () =>
            !isFading && !isTransitioning && !IsSettingsOpen() &&
            (bagMenu == null || !bagMenu.IsOpen) &&
            (choiceUI == null || !choiceUI.IsOpen));

        if (hoverClip == null) hoverClip = Resources.Load<AudioClip>("hover");
        choiceUI = GetComponent<DialogueChoiceUI>();
        if (choiceUI == null) choiceUI = gameObject.AddComponent<DialogueChoiceUI>();
        choiceUI.Initialize(audioSource, clickClip, hoverClip);

        CaptureBasePosition(centerPortraitImage);
        CaptureBasePosition(leftPortraitImage);
        CaptureBasePosition(rightPortraitImage);
        ApplyStage(StageLayout.None, null, false, null, false, null, false, instant: true);

        EnsureCourtyardBGM();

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

    private void WireCharacterAmbient(
        Button btn,
        Image visualImg,
        out RectTransform shadowRect,
        out Vector2 baseVisualPos,
        System.Action<bool> setHovered)
    {
        shadowRect = btn != null ? btn.transform.Find("Shadow") as RectTransform : null;
        baseVisualPos = visualImg != null ? visualImg.rectTransform.anchoredPosition : Vector2.zero;
        if (btn == null) return;

        EventTrigger trigger = btn.GetComponent<EventTrigger>();
        if (trigger == null) trigger = btn.gameObject.AddComponent<EventTrigger>();

        var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enterEntry.callback.AddListener(_ =>
        {
            setHovered(true);
            if (CanHighlightItems()) PlayHoverSound();
        });
        trigger.triggers.Add(enterEntry);

        var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exitEntry.callback.AddListener(_ => setHovered(false));
        trigger.triggers.Add(exitEntry);
    }

    private void EnsureCourtyardBGM()
    {
        if (bgmSource == null)
        {
            GameObject bgmObj = GameObject.Find("BGM");
            if (bgmObj == null) bgmObj = new GameObject("BGM", typeof(AudioSource));
            bgmSource = bgmObj.GetComponent<AudioSource>();
            if (bgmSource == null) bgmSource = bgmObj.AddComponent<AudioSource>();
        }
        if (bgmClip == null) bgmClip = Resources.Load<AudioClip>("courtyard_festival_bgm");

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
            fadeOverlay.alpha = 1f;
            fadeOverlay.blocksRaycasts = true;
            float elapsed = 0f;
            float dur = 0.80f;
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
        BeginScene2Intro();
    }

    private void BeginScene2Intro()
    {
        currentPhase = FlowPhase.StoryIntro;
        queue.Clear();

        queue.Add(new StoryLine(
            "VIVIAN",
            "The schedule is final. Doors at three, lantern walk at four-thirty, Elara's speech at five. Nobody improvises on my stage.",
            StageLayout.SingleCenter,
            centerSprite: "vivian_talking", centerSpeaking: true));

        queue.Add(new StoryLine(
            "ELARA",
            "Felix, can you put a microphone on the main stage tonight and record the whole thing?",
            StageLayout.TwoLeftRight,
            leftSprite: "elara_neutral", leftSpeaking: true,
            rightSprite: "felix_neutral", rightSpeaking: false));

        queue.Add(new StoryLine(
            "FELIX",
            "It's already on my list. Why? What are you planning to say?",
            StageLayout.TwoLeftRight,
            leftSprite: "elara_neutral", leftSpeaking: false,
            rightSprite: "felix_talking", rightSpeaking: true));

        queue.Add(new StoryLine(
            "ELARA",
            "Something people need to hear.",
            StageLayout.TwoLeftRight,
            leftSprite: "elara_neutral", leftSpeaking: true,
            rightSprite: "felix_neutral", rightSpeaking: false));

        queue.Add(new StoryLine(
            "",
            "(Sophie runs up with a crumpled scrap of paper.)",
            StageLayout.SingleCenter,
            centerSprite: "sophie_neutral", centerSpeaking: false));

        queue.Add(new StoryLine(
            "SOPHIE",
            "Elara, I found this in the courtyard. It looks torn out of something.",
            StageLayout.TwoLeftRight,
            leftSprite: "sophie_talking", leftSpeaking: true,
            rightSprite: "elara_neutral", rightSpeaking: false));

        queue.Add(new StoryLine(
            "",
            "(Elara glances at it, goes pale, and pockets it before anyone else reads it.)",
            StageLayout.TwoLeftRight,
            leftSprite: "sophie_neutral", leftSpeaking: false,
            rightSprite: "elara_worried", rightSpeaking: false));

        queue.Add(new StoryLine(
            "CELESTE",
            "The gossip page is closed for the festival. Mostly.",
            StageLayout.SingleCenter,
            centerSprite: "celeste_talking", centerSpeaking: true));

        queueIndex = 0;
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
        if (nextButton != null) nextButton.gameObject.SetActive(true);
        ShowCurrentLine();
    }

    private void ShowChoice2()
    {
        if (nextButton != null) nextButton.gameObject.SetActive(false);
        choiceUI.ShowChoices(
            "WHAT DO YOU FOCUS ON?",
            new[]
            {
                "Notice: The schedule board",
                "Notice: The torn paper",
                "Ask Elara: \"What are you going to say onstage?\""
            },
            OnChoice2Selected
        );
    }

    private void OnChoice2Selected(int optionIndex)
    {
        currentPhase = FlowPhase.Choice2Reply;
        queue.Clear();

        if (optionIndex == 0)
        {
            PlayerPrefs.SetInt(CLUE_ORIGINAL_SCHEDULE, 1);
            PlayerPrefs.Save();

            queue.Add(new StoryLine(
                "ADRIAN",
                "The board puts the lantern walk at 4:30 right between doors at 3:00 and Elara's speech at 5:00. Worth keeping noted.",
                StageLayout.SingleCenter, centerSprite: "adrian_neutral", centerSpeaking: true));
        }
        else if (optionIndex == 1)
        {
            PlayerPrefs.SetInt(CLUE_TORN_PAPER, 1);
            PlayerPrefs.Save();

            queue.Add(new StoryLine(
                "ADRIAN",
                "Just before Elara pocketed it, you caught blue ink across the crease—a torn fragment ending in \"...ember\".",
                StageLayout.SingleCenter, centerSprite: "adrian_tense", centerSpeaking: true));
        }
        else
        {
            PlayerPrefs.SetInt(CLUE_ELARA_SPEECH, 1);
            PlayerPrefs.SetInt(FLAG_FELIX_MIC_CH2, 1);
            PlayerPrefs.Save();

            queue.Add(new StoryLine(
                "YOU",
                "What are you going to say onstage?",
                StageLayout.SingleCenter, centerSprite: "elara_neutral", centerSpeaking: false));

            queue.Add(new StoryLine(
                "ELARA",
                "Something that will make people angry first, and honest second.",
                StageLayout.SingleCenter, centerSprite: "elara_worried", centerSpeaking: true));

            queue.Add(new StoryLine(
                "ADRIAN",
                "(Felix isn't going to forget she asked for that microphone either.)",
                StageLayout.SingleCenter, centerSprite: "adrian_neutral", centerSpeaking: true));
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
        ApplyStage(StageLayout.None, null, false, null, false, null, false);
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (nextButton != null) nextButton.gameObject.SetActive(false);
        SetHotspotsActive(true);

        if (!hasShownObjective && !BarrierCleared)
        {
            hasShownObjective = true;
            SlideInObjectivePrompt();
        }
    }

    private void SetHotspotsActive(bool active)
    {
        if (scheduleStackHotspotButton != null) scheduleStackHotspotButton.gameObject.SetActive(active);
        if (scheduleBoardHotspotButton != null) scheduleBoardHotspotButton.gameObject.SetActive(active);
        if (stageBarrierHotspotButton != null) stageBarrierHotspotButton.gameObject.SetActive(active);
        if (cratesHotspotButton != null) cratesHotspotButton.gameObject.SetActive(active);
        if (celesteHotspotButton != null) celesteHotspotButton.gameObject.SetActive(active);
        if (felixHotspotButton != null) felixHotspotButton.gameObject.SetActive(active);
        if (!active)
        {
            celesteHovered = false;
            felixHovered = false;
            felixDragHovered = false;
            SetTabHighlights(false);
        }
    }

    private void SetTabHighlights(bool active)
    {
        InteractableItemHighlight stackHl = scheduleStackHotspotButton != null ? scheduleStackHotspotButton.GetComponent<InteractableItemHighlight>() : null;
        if (stackHl != null) stackHl.SetHighlight(active && !CardTaken);

        Color hlCol = active ? new Color(1f, 0.92f, 0.55f, 0.20f) : new Color(1f, 0.92f, 0.55f, 0f);
        if (boardTabHighlight != null) boardTabHighlight.color = hlCol;
        if (barrierTabHighlight != null) barrierTabHighlight.color = hlCol;
        if (cratesTabHighlight != null) cratesTabHighlight.color = hlCol;
        if (celesteTabHighlight != null)
        {
            celesteTabHighlight.transform.localScale = active ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;
            celesteTabHighlight.color = active ? Color.white : new Color(0.99f, 0.98f, 0.96f, 1f);
        }
        if (felixTabHighlight != null)
        {
            felixTabHighlight.transform.localScale = active ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;
            felixTabHighlight.color = active ? Color.white : new Color(0.99f, 0.98f, 0.96f, 1f);
        }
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

        if (stackGoldGlow != null && scheduleStackHotspotButton != null && scheduleStackHotspotButton.gameObject.activeInHierarchy)
        {
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.8f);
            stackGoldGlow.color = !CardTaken ? new Color(1f, 0.85f, 0.30f, pulse) : Color.clear;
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

        if (currentPhase == FlowPhase.FreeLook)
        {
            UpdateAmbientCourtyardCharacters(activeTab, settingsOpen);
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

    private void UpdateAmbientCourtyardCharacters(bool tabHighlighted, bool settingsOpen)
    {
        bool canInteractive = !settingsOpen &&
                              (bagMenu == null || !bagMenu.IsOpen) &&
                              (notebookMenu == null || !notebookMenu.IsOpen) &&
                              (choiceUI == null || !choiceUI.IsOpen);

        if (celesteTabHighlight != null && celesteHotspotButton != null && celesteHotspotButton.gameObject.activeInHierarchy)
        {
            RectTransform rt = celesteTabHighlight.rectTransform;
            bool hl = canInteractive && (tabHighlighted || celesteHovered);
            Vector3 targetScale = hl ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;
            rt.localScale = Vector3.Lerp(rt.localScale, targetScale, Time.unscaledDeltaTime * 14f);
            rt.localRotation = Quaternion.identity;
            rt.anchoredPosition = celesteVisualBasePos;
            celesteTabHighlight.color = hl ? Color.white : new Color(0.99f, 0.98f, 0.96f, 1f);
            if (celesteShadowRect != null) celesteShadowRect.localScale = Vector3.one;
        }

        if (felixTabHighlight != null && felixHotspotButton != null && felixHotspotButton.gameObject.activeInHierarchy)
        {
            RectTransform rt = felixTabHighlight.rectTransform;
            bool hl = felixDragHovered || (canInteractive && (tabHighlighted || felixHovered));
            float targetScale = hl ? (felixDragHovered ? 1.07f : 1.06f) : 1f;
            rt.localScale = Vector3.Lerp(rt.localScale, new Vector3(targetScale, targetScale, 1f), Time.unscaledDeltaTime * 14f);
            rt.localRotation = Quaternion.identity;
            rt.anchoredPosition = felixVisualBasePos;
            felixTabHighlight.color = hl ? Color.white : new Color(0.99f, 0.98f, 0.96f, 1f);
            if (felixShadowRect != null) felixShadowRect.localScale = Vector3.one;
        }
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

        if (pendingSceneAdvance)
        {
            pendingSceneAdvance = false;
            StartCoroutine(FinishCourtyardSceneRoutine());
            return;
        }

        if (currentPhase == FlowPhase.Inspecting)
        {
            CloseInspectModal(false);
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
            ShowChoice2();
        }
        else if (currentPhase == FlowPhase.Choice2Reply)
        {
            EnterFreeLook();
        }
    }

    private string GetCurrentCardSpriteName()
    {
        return PlayerPrefs.GetInt(CLUE_ORIGINAL_SCHEDULE, 0) == 1
            ? "item_schedule_card_marked"
            : "item_schedule_card";
    }

    public void OnScheduleStackClicked()
    {
        if (currentPhase != FlowPhase.FreeLook || isFading || isTransitioning) return;
        currentInspectTarget = InspectTarget.ScheduleCardStack;
        bool canTake = !CardTaken;
        ConfigureInspectBar(showTakeDismiss: canTake, showOpenBag: false);
        string msg = CardTaken
            ? "A neat stack of Festival Schedule Cards sits beside the board. You already have one in your bag."
            : (PlayerPrefs.GetInt(CLUE_ORIGINAL_SCHEDULE, 0) == 1
                ? "Festival Schedule Card: \"Doors 3:00, Lantern walk 4:30, Speech 5:00.\" Your notes already mark the 4:30 line."
                : "Festival Schedule Card: \"Doors 3:00, Lantern walk 4:30, Speech 5:00.\"");
        ShowInspectLine(GetSprite(GetCurrentCardSpriteName()), msg);
    }

    public void OnScheduleBoardClicked()
    {
        if (currentPhase != FlowPhase.FreeLook || isFading || isTransitioning) return;
        currentInspectTarget = InspectTarget.ScheduleBoard;
        ConfigureInspectBar(showTakeDismiss: false, showOpenBag: false);
        ShowInspectLine(GetSprite("prop_schedule_board_closeup"), "Festival Schedule Board: \"Doors 3:00 | Lantern walk 4:30 | Speech 5:00.\" Clean festival banners flank the courtyard notice.");
    }

    public void OnCratesClicked()
    {
        if (currentPhase != FlowPhase.FreeLook || isFading || isTransitioning) return;
        currentInspectTarget = InspectTarget.LanternCrates;
        ConfigureInspectBar(showTakeDismiss: false, showOpenBag: false);
        ShowInspectLine(GetSprite("prop_lantern_crates_closeup"), "Wooden crates stacked by the wall hold unlit paper lanterns packed for tonight's four-thirty walk.");
    }

    public void OnCelesteClicked()
    {
        if (currentPhase != FlowPhase.FreeLook || isFading || isTransitioning) return;
        currentInspectTarget = InspectTarget.Celeste;
        ConfigureInspectBar(showTakeDismiss: false, showOpenBag: false);
        ShowInspectWithCharacter("celeste_talking", "CELESTE", "The gossip page is closed for the festival. Mostly.");
    }

    public void OnStageBarrierClicked()
    {
        if (currentPhase != FlowPhase.FreeLook || isFading || isTransitioning) return;
        currentInspectTarget = InspectTarget.StageBarrier;

        if (!CardTaken)
        {
            ConfigureInspectBar(showTakeDismiss: false, showOpenBag: false);
            ShowInspectWithCharacter("felix_talking", "FELIX", "Nobody steps past the stage barrier without a Festival Schedule Card. Grab one from the table beside the board first.");
            return;
        }

        if (!BarrierCleared)
        {
            ConfigureInspectBar(showTakeDismiss: false, showOpenBag: true);
            ShowInspectWithCharacter("felix_talking", "FELIX", "Got a Festival Schedule Card? Open your bag and show it to step past the barrier.");
            return;
        }

        CompleteBarrierGate();
    }

    private void OnTakeInspectItemClicked()
    {
        if (clickClip != null && audioSource != null) audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);

        if (currentInspectTarget == InspectTarget.ScheduleCardStack && !CardTaken)
        {
            CardTaken = true;
            GameInventory.AddItem("Festival Schedule Card");
            if (bagMenu != null) bagMenu.RefreshBagUI();
            if (notebookMenu != null) notebookMenu.RefreshNotebookUI();

            if (objectiveTrackerText != null)
            {
                objectiveTrackerText.text = "1/1";
                objectiveTrackerText.color = new Color(0.75f, 1f, 0.85f, 1f);
            }
            if (objectiveBodyText != null)
            {
                bool noted = PlayerPrefs.GetInt(CLUE_ORIGINAL_SCHEDULE, 0) == 1;
                objectiveBodyText.text = noted
                    ? "Card added! Notebook highlighted 4:30 (press N). Show Felix the card at the stage barrier."
                    : "Card added to bag! Show Felix your Festival Schedule Card at the stage barrier.";
            }
            if (checkAnimCoroutine != null) StopCoroutine(checkAnimCoroutine);
            checkAnimCoroutine = StartCoroutine(PlayCheckAnimationRoutine());
            FadeOutObjectivePromptToRight(2.0f);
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
            typingCoroutine = null;
        }
        bagMenu.OpenForTarget(HandleBagItemUseOnTarget);
    }

    private bool HandleBagItemUseOnTarget(string itemName, out string feedbackMessage)
    {
        if (currentInspectTarget == InspectTarget.StageBarrier && !BarrierCleared && itemName == "Festival Schedule Card")
        {
            CompleteBarrierGate();
            feedbackMessage = "";
            return true;
        }
        feedbackMessage = "This item cannot be used here.";
        return false;
    }

    private void HandleBagDragHover(bool isDragging, string itemName, Vector2 screenPos)
    {
        bool overBarrier = !BarrierCleared && isDragging &&
            (IsScreenPointOverHotspot(felixHotspotButton, screenPos, 18f) ||
             IsScreenPointOverHotspot(stageBarrierHotspotButton, screenPos, 18f));
        felixDragHovered = overBarrier;
        if (barrierTabHighlight != null)
        {
            barrierTabHighlight.color = overBarrier ? new Color(1f, 0.92f, 0.55f, 0.30f) : new Color(1f, 0.92f, 0.55f, 0f);
        }
        if (felixTabHighlight != null)
        {
            felixTabHighlight.transform.localScale = overBarrier ? new Vector3(1.07f, 1.07f, 1f) : Vector3.one;
            felixTabHighlight.color = overBarrier ? Color.white : new Color(0.99f, 0.98f, 0.96f, 1f);
        }
    }

    private bool HandleBagItemDroppedOnScreen(string itemName, Vector2 screenPos, out string feedbackMessage)
    {
        bool onFelixOrBarrier = IsScreenPointOverHotspot(felixHotspotButton, screenPos, 18f) ||
                                IsScreenPointOverHotspot(stageBarrierHotspotButton, screenPos, 18f);
        if (!BarrierCleared && onFelixOrBarrier)
        {
            if (itemName == "Festival Schedule Card")
            {
                CompleteBarrierGate();
                feedbackMessage = "";
                return true;
            }
            feedbackMessage = "Felix checks for a Festival Schedule Card, not that.";
            return false;
        }
        feedbackMessage = "";
        return false;
    }

    private void CompleteBarrierGate()
    {
        BarrierCleared = true;
        if (inspectActionBar != null) inspectActionBar.SetActive(false);
        pendingSceneAdvance = true;
        ShowInspectWithCharacter("felix_talking", "FELIX", "Schedule card checks out. Head on through behind the stage.");
    }

    private IEnumerator FinishCourtyardSceneRoutine()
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

        if (Application.CanStreamedLevelBeLoaded(BehindGymController.SCENE_NAME))
        {
            SceneManager.LoadScene(BehindGymController.SCENE_NAME);
        }
        else if (Application.CanStreamedLevelBeLoaded("MenuScreen"))
        {
            SceneManager.LoadScene("MenuScreen");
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
            EnsureCourtyardBGM();
            isTransitioning = false;
            EnterFreeLook();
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
        ApplyStage(StageLayout.None, null, false, null, false, null, false);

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
        Transform existing = transform.Find("CourtyardObjectivePrompt");
        if (existing != null)
        {
            objectivePromptRect = existing.GetComponent<RectTransform>();
            objectivePromptCg = existing.GetComponent<CanvasGroup>();
            return;
        }

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        Sprite frameSprite = GetSprite("tutorial_prompt_frame");

        GameObject boxObj = new GameObject("CourtyardObjectivePrompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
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

        objectiveTitleText = CreatePromptText(boxObj.transform, "TitleText", "ITEM GATE: Schedule Card", new Vector2(0.158f, 0.650f), new Vector2(0.600f, 0.760f), font, 17, new Color(1f, 0.94f, 0.76f, 1f));
        objectiveBodyText = CreatePromptText(boxObj.transform, "BodyText", "Take a Festival Schedule Card from the table beside the board. Hold Tab to highlight.", new Vector2(0.075f, 0.365f), new Vector2(0.895f, 0.605f), font, 17, Color.white);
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
        checkObj.GetComponent<Image>().color = new Color(0.14f, 0.72f, 0.45f, 0.98f);
        checkObj.GetComponent<Outline>().effectColor = new Color(0.85f, 1f, 0.92f, 0.95f);
        checkObj.GetComponent<Outline>().effectDistance = new Vector2(1.2f, -1.2f);
        checkObj.GetComponent<Image>().raycastTarget = false;

        GameObject tickPivotObj = new GameObject("TickPivot", typeof(RectTransform));
        tickPivotObj.transform.SetParent(checkObj.transform, false);
        RectTransform tpRt = tickPivotObj.GetComponent<RectTransform>();
        tpRt.anchorMin = new Vector2(0.5f, 0.5f);
        tpRt.anchorMax = new Vector2(0.5f, 0.5f);
        tpRt.anchoredPosition = new Vector2(-1f, -2f);
        tpRt.localRotation = Quaternion.Euler(0f, 0f, -45f);

        objectiveTickShort = CreateTickBar(tickPivotObj.transform, "Short", new Vector2(-5f, 4f), new Vector2(0f, 1f), new Vector2(3.2f, 7f));
        objectiveTickLong = CreateTickBar(tickPivotObj.transform, "Long", new Vector2(-5f, -2.5f), new Vector2(0f, 0.5f), new Vector2(13f, 3.2f));
        boxObj.SetActive(false);
    }

    private RectTransform CreateTickBar(Transform parent, string name, Vector2 pos, Vector2 pivot, Vector2 size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        obj.GetComponent<Image>().color = Color.white;
        obj.GetComponent<Image>().raycastTarget = false;
        return rt;
    }

    private TextMeshProUGUI CreatePromptText(Transform parent, string name, string content, Vector2 min, Vector2 max, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    private void SlideInObjectivePrompt()
    {
        EnsureObjectivePromptBox();
        if (objectivePromptRect == null) return;
        if (objectiveAnimCoroutine != null) StopCoroutine(objectiveAnimCoroutine);
        objectiveAnimCoroutine = StartCoroutine(SlidePromptRoutine(true, 0f));
    }

    private void FadeOutObjectivePromptToRight(float delay)
    {
        if (objectivePromptRect == null) return;
        if (objectiveAnimCoroutine != null) StopCoroutine(objectiveAnimCoroutine);
        objectiveAnimCoroutine = StartCoroutine(SlidePromptRoutine(false, delay));
    }

    private IEnumerator SlidePromptRoutine(bool slideIn, float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        if (slideIn) objectivePromptRect.gameObject.SetActive(true);
        Vector2 startPos = slideIn ? new Vector2(610f, -18f) : objectivePromptRect.anchoredPosition;
        Vector2 endPos = slideIn ? new Vector2(-24f, -18f) : new Vector2(610f, -18f);
        float startAlpha = slideIn ? 0f : objectivePromptCg.alpha;
        float endAlpha = slideIn ? 1f : 0f;
        float elapsed = 0f;
        float dur = 0.42f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
            objectivePromptRect.anchoredPosition = Vector2.Lerp(startPos, endPos, s);
            objectivePromptCg.alpha = Mathf.Lerp(startAlpha, endAlpha, s);
            yield return null;
        }
        objectivePromptRect.anchoredPosition = endPos;
        objectivePromptCg.alpha = endAlpha;
        if (!slideIn) objectivePromptRect.gameObject.SetActive(false);
        objectiveAnimCoroutine = null;
    }

    private IEnumerator PlayCheckAnimationRoutine()
    {
        if (objectiveCheckBadge == null) yield break;
        if (objectiveTickShort != null) objectiveTickShort.localScale = new Vector3(1f, 0f, 1f);
        if (objectiveTickLong != null) objectiveTickLong.localScale = new Vector3(0f, 1f, 1f);
        float e = 0f;
        while (e < 0.22f)
        {
            e += Time.unscaledDeltaTime;
            objectiveCheckBadge.localScale = Vector3.one * Mathf.SmoothStep(0f, 1.15f, Mathf.Clamp01(e / 0.22f));
            yield return null;
        }
        objectiveCheckBadge.localScale = Vector3.one;
        e = 0f;
        while (e < 0.14f)
        {
            e += Time.unscaledDeltaTime;
            if (objectiveTickShort != null) objectiveTickShort.localScale = new Vector3(1f, Mathf.Clamp01(e / 0.14f), 1f);
            yield return null;
        }
        if (objectiveTickShort != null) objectiveTickShort.localScale = Vector3.one;
        e = 0f;
        while (e < 0.16f)
        {
            e += Time.unscaledDeltaTime;
            if (objectiveTickLong != null) objectiveTickLong.localScale = new Vector3(Mathf.Clamp01(e / 0.16f), 1f, 1f);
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
