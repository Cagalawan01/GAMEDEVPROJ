using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LibraryRooftopController : MonoBehaviour
{
    public const string SCENE_NAME = "LibraryRooftopScene";
    public const string CLUE_BLUE_417 = "CLUE_BLUE_417";
    public const string CLUE_REN_SLIP = "CLUE_REN_SLIP";
    public const string CLUE_LEDGER_LILY = "CLUE_LEDGER_LILY";
    public const string FLAG_ADRIAN_CRACK = "ADRIAN_CRACK";
    public const string FLAG_ADRIAN_LIE = "ADRIAN_LIE";

    public static bool RooftopKeyTaken = false;
    public static bool OverdueSlipTaken = false;
    public static bool StairwellUnlocked = false;

    private enum ScenePhase
    {
        LibraryIntro,
        LibraryFreeLook,
        LibraryInspecting,
        RooftopIntro,
        Choice4Reply
    }

    private enum InspectTarget
    {
        None,
        RooftopKey,
        OverdueSlip,
        StairwellDoor
    }

    private struct DialogueLine
    {
        public string speaker;
        public string text;
        public string leftSprite;
        public string rightSprite;
        public string centerSprite;
        public bool revealLilyBehindShelf;
        public bool triggerPhoneBuzz;
        public bool smashCutToBlack;

        public DialogueLine(
            string speaker,
            string text,
            string leftSprite = "",
            string rightSprite = "",
            string centerSprite = "",
            bool revealLilyBehindShelf = false,
            bool triggerPhoneBuzz = false,
            bool smashCutToBlack = false)
        {
            this.speaker = speaker;
            this.text = text;
            this.leftSprite = leftSprite;
            this.rightSprite = rightSprite;
            this.centerSprite = centerSprite;
            this.revealLilyBehindShelf = revealLilyBehindShelf;
            this.triggerPhoneBuzz = triggerPhoneBuzz;
            this.smashCutToBlack = smashCutToBlack;
        }
    }

    [Header("Background & Scene Layers")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private GameObject libraryHookEmptyPatch;
    [SerializeField] private GameObject libraryDeskEmptyPatch;
    [SerializeField] private GameObject lilyShadowObject;
    [SerializeField] private Image lilyInWorldImage;
    [SerializeField] private CanvasGroup lilyInWorldCg;
    [SerializeField] private GameObject libraryShelfFrontOverlay;

    [Header("Audio")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip doorLockedClip;
    [SerializeField] private AudioClip doorUnlockClip;
    [SerializeField] private AudioClip phoneBuzzClip;
    [SerializeField] private AudioClip libraryBgmClip;
    [SerializeField] private AudioClip rooftopBgmClip;

    [Header("HUD & Popups")]
    [SerializeField] private SettingsMenu settingsMenu;
    [SerializeField] private SaveArchiveMenu saveArchiveMenu;
    [SerializeField] private Button settingsIconButton;

    [Header("Dialogue & Portraits")]
    [SerializeField] private GameObject dialogueBox;
    [SerializeField] private TextMeshProUGUI speakerText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private Image leftPortraitImage;
    [SerializeField] private Image rightPortraitImage;
    [SerializeField] private Image centerPortraitImage;
    [SerializeField] private CanvasGroup leftPortraitCg;
    [SerializeField] private CanvasGroup rightPortraitCg;
    [SerializeField] private CanvasGroup centerPortraitCg;

    [Header("Library Free-Look Hotspots")]
    [SerializeField] private Button rooftopKeyHotspot;
    [SerializeField] private Image rooftopKeyHalo;
    [SerializeField] private Button overdueSlipHotspot;
    [SerializeField] private Image overdueSlipHalo;
    [SerializeField] private Button stairwellDoorHotspot;
    [SerializeField] private Image stairwellTabHighlight;
    [SerializeField] private Button eastTableHotspot;
    [SerializeField] private Button lilyBehindShelfHotspot;

    [Header("Item Inspect & Gate UI")]
    [SerializeField] private GameObject inspectModal;
    [SerializeField] private CanvasGroup inspectModalCg;
    [SerializeField] private Button inspectModalCloseButton;
    [SerializeField] private Image inspectItemImage;
    [SerializeField] private GameObject inspectActionBar;
    [SerializeField] private Button takeActionButton;
    [SerializeField] private Button dismissActionButton;
    [SerializeField] private Button openBagActionButton;

    [Header("Objective Prompt")]
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private CanvasGroup objectiveCg;
    [SerializeField] private RectTransform objectiveRect;
    [SerializeField] private TextMeshProUGUI objectiveTitleText;
    [SerializeField] private TextMeshProUGUI objectiveBodyText;
    [SerializeField] private TextMeshProUGUI objectiveCounterText;
    [SerializeField] private RectTransform objectiveCheckBadge;
    [SerializeField] private RectTransform objectiveTickShort;
    [SerializeField] private RectTransform objectiveTickLong;

    [Header("Fade Overlay")]
    [SerializeField] private CanvasGroup fadeOverlay;

    private DialogueChoiceUI choiceUI;
    private SceneBagMenu bagMenu;
    private NotebookMenu notebookMenu;

    private ScenePhase currentPhase = ScenePhase.LibraryIntro;
    private InspectTarget currentInspectTarget = InspectTarget.None;
    private readonly Queue<DialogueLine> lineQueue = new Queue<DialogueLine>();
    private DialogueLine currentLine;
    private string currentInspectText = "";
    private bool hasCurrentLine = false;
    private bool isTyping = false;
    private bool waitingForChoice = false;
    private bool isTransitioning = false;
    private bool isInspectOpen = false;
    private bool tabHighlightActive = false;
    private bool hasSlidInObjective = false;
    private bool doorDragHovered = false;
    private bool keyHovered = false;
    private bool slipHovered = false;
    private bool doorHovered = false;
    private bool introStarted = false;
    private float targetBgmVolume = 0.55f;

    private Coroutine typingCoroutine;
    private Coroutine objectiveAnimCoroutine;
    private Coroutine checkAnimCoroutine;
    private Coroutine inspectFadeCoroutine;
    private Coroutine lilyFadeCoroutine;
    private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
    private readonly Dictionary<Image, Coroutine> portraitFadeRoutines = new Dictionary<Image, Coroutine>();
    private readonly Dictionary<Image, Coroutine> portraitPopRoutines = new Dictionary<Image, Coroutine>();
    private readonly Dictionary<Image, Vector2> portraitBaseAnchors = new Dictionary<Image, Vector2>();

    public static void ResetScene4Flags()
    {
        RooftopKeyTaken = false;
        OverdueSlipTaken = false;
        StairwellUnlocked = false;
        PlayerPrefs.DeleteKey(CLUE_BLUE_417);
        PlayerPrefs.DeleteKey(CLUE_REN_SLIP);
        PlayerPrefs.DeleteKey(CLUE_LEDGER_LILY);
        PlayerPrefs.DeleteKey(FLAG_ADRIAN_CRACK);
        PlayerPrefs.DeleteKey(FLAG_ADRIAN_LIE);
    }

    private void Awake()
    {
        CachePortraitAnchors();
        EnsureRuntimeAudio();
        EnsureInspectOverlay();
        EnsureObjectivePromptBox();
        SetupMenus();
        SetupButtons();
        HideAllPortraitsImmediate();

        if (dialogueBox != null) dialogueBox.SetActive(false);
        if (inspectModal != null) inspectModal.SetActive(false);
        if (inspectActionBar != null) inspectActionBar.SetActive(false);

        if (objectivePanel != null)
        {
            objectivePanel.SetActive(false);
            if (objectiveCg != null) objectiveCg.alpha = 0f;
        }

        if (lilyShadowObject != null) lilyShadowObject.SetActive(false);
        if (lilyInWorldImage != null)
        {
            RectTransform lilyRt = lilyInWorldImage.rectTransform;
            lilyRt.anchorMin = new Vector2(0.468f, 0.320f);
            lilyRt.anchorMax = new Vector2(0.605f, 0.685f);
            lilyRt.offsetMin = Vector2.zero;
            lilyRt.offsetMax = Vector2.zero;
            lilyInWorldImage.color = new Color(0.96f, 0.94f, 0.92f, 1f);
            EnsureLilyShadowSibling();
            lilyInWorldImage.gameObject.SetActive(false);
            if (lilyInWorldCg != null) lilyInWorldCg.alpha = 0f;
        }
        if (libraryShelfFrontOverlay != null)
        {
            RectTransform shelfRt = libraryShelfFrontOverlay.GetComponent<RectTransform>();
            if (shelfRt != null)
            {
                shelfRt.anchorMin = new Vector2(0.468f, 0.232f);
                shelfRt.anchorMax = new Vector2(0.512f, 0.890f);
                shelfRt.offsetMin = Vector2.zero;
                shelfRt.offsetMax = Vector2.zero;
            }
            libraryShelfFrontOverlay.SetActive(false);
        }
        if (stairwellDoorHotspot != null)
        {
            RectTransform doorRt = stairwellDoorHotspot.GetComponent<RectTransform>();
            if (doorRt != null)
            {
                doorRt.anchorMin = new Vector2(0.621f, 0.467f);
                doorRt.anchorMax = new Vector2(0.671f, 0.676f);
                doorRt.offsetMin = Vector2.zero;
                doorRt.offsetMax = Vector2.zero;
            }
        }
        if (lilyBehindShelfHotspot != null)
        {
            RectTransform lilySpotRt = lilyBehindShelfHotspot.GetComponent<RectTransform>();
            if (lilySpotRt != null)
            {
                lilySpotRt.anchorMin = new Vector2(0.495f, 0.320f);
                lilySpotRt.anchorMax = new Vector2(0.585f, 0.685f);
                lilySpotRt.offsetMin = Vector2.zero;
                lilySpotRt.offsetMax = Vector2.zero;
            }
        }
        if (libraryHookEmptyPatch != null) libraryHookEmptyPatch.SetActive(RooftopKeyTaken);
        if (libraryDeskEmptyPatch != null) libraryDeskEmptyPatch.SetActive(OverdueSlipTaken);

        SetLibraryHotspotsActive(false);
    }

    private void Start()
    {
        StartCoroutine(BeginLibrarySequence());
    }

    private void Update()
    {
        if (bgmSource != null && introStarted && !isTransitioning)
        {
            float target = PlayerPrefs.GetFloat("BGM_Volume", targetBgmVolume);
            if (!Mathf.Approximately(bgmSource.volume, target))
            {
                bgmSource.volume = target;
            }
        }

        UpdateTabHighlight();
        UpdateHaloPulses();

        if (!CanProcessSceneInput()) return;

        if (isInspectOpen)
        {
            if (WasKeyboardAdvancePressedThisFrame()) OnInspectBackdropClicked();
            return;
        }

        if (hasCurrentLine && WasAdvancePressedThisFrame())
        {
            AdvanceDialogue();
        }
    }

    public bool CanHighlightItems()
    {
        return currentPhase == ScenePhase.LibraryFreeLook &&
               !isTransitioning &&
               !hasCurrentLine &&
               !waitingForChoice &&
               !isInspectOpen &&
               !IsAnyPopupOpen();
    }

    public void PlayHoverSound()
    {
        if (hoverClip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(hoverClip, SettingsMenu.GlobalSoundVolume * 0.7f);
        }
    }

    private void PlayClickSound()
    {
        if (clickClip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }
    }

    private void CachePortraitAnchors()
    {
        if (leftPortraitImage != null) portraitBaseAnchors[leftPortraitImage] = leftPortraitImage.rectTransform.anchoredPosition;
        if (rightPortraitImage != null) portraitBaseAnchors[rightPortraitImage] = rightPortraitImage.rectTransform.anchoredPosition;
        if (centerPortraitImage != null) portraitBaseAnchors[centerPortraitImage] = centerPortraitImage.rectTransform.anchoredPosition;
    }

    private void EnsureRuntimeAudio()
    {
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
        }
        sfxSource.spatialBlend = 0f;

        if (clickClip == null) clickClip = Resources.Load<AudioClip>("click");
        if (hoverClip == null) hoverClip = Resources.Load<AudioClip>("hover");
#if UNITY_EDITOR
        if (clickClip == null) clickClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sound Effect/click.mp3");
        if (hoverClip == null) hoverClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sound Effect/hover.mp3");
#endif
        if (doorLockedClip == null) doorLockedClip = Resources.Load<AudioClip>("door_locked_rattle");
        if (doorUnlockClip == null) doorUnlockClip = Resources.Load<AudioClip>("door_unlock");
        if (phoneBuzzClip == null) phoneBuzzClip = Resources.Load<AudioClip>("phone_buzz");
        if (libraryBgmClip == null) libraryBgmClip = Resources.Load<AudioClip>("library_bgm");
        if (rooftopBgmClip == null) rooftopBgmClip = Resources.Load<AudioClip>("rooftop_wind_bgm");

        if (bgmSource != null)
        {
            if (bgmSource.clip == null) bgmSource.clip = libraryBgmClip;
            bgmSource.spatialBlend = 0f;
            bgmSource.loop = true;
            bgmSource.volume = 0f;
            if (bgmSource.clip != null && !bgmSource.isPlaying) bgmSource.Play();
        }
    }

    private void SetupMenus()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = GetComponent<Canvas>();
        if (canvas == null) canvas = Object.FindAnyObjectByType<Canvas>();

        if (canvas != null)
        {
            choiceUI = canvas.GetComponent<DialogueChoiceUI>();
            if (choiceUI == null) choiceUI = canvas.gameObject.AddComponent<DialogueChoiceUI>();
            choiceUI.Initialize(sfxSource, clickClip, hoverClip);
            choiceUI.HideImmediate();

            bagMenu = canvas.GetComponent<SceneBagMenu>();
            if (bagMenu == null) bagMenu = canvas.gameObject.AddComponent<SceneBagMenu>();
            bagMenu.Initialize(sfxSource, clickClip);
            bagMenu.RegisterTargetResolver(() =>
                currentInspectTarget == InspectTarget.StairwellDoor ? (SceneBagMenu.BagTargetUseHandler)HandleBagItemUseOnDoor : null);
            bagMenu.RegisterScreenDropHandler(HandleBagItemDroppedOnScreen, HandleBagDragHover);
            bagMenu.RefreshBagUI();

            notebookMenu = canvas.GetComponent<NotebookMenu>();
            if (notebookMenu == null) notebookMenu = canvas.gameObject.AddComponent<NotebookMenu>();
            notebookMenu.Initialize(sfxSource, clickClip, () => !IsBlockingModalForNotebook());
            notebookMenu.RefreshNotebookUI();
        }

        if (settingsMenu != null)
        {
            if (saveArchiveMenu == null)
            {
                saveArchiveMenu = Object.FindAnyObjectByType<SaveArchiveMenu>(FindObjectsInactive.Include);
            }
            if (settingsIconButton != null)
            {
                settingsIconButton.onClick.RemoveAllListeners();
                settingsIconButton.onClick.AddListener(() =>
                {
                    if (isTransitioning) return;
                    PlayClickSound();
                    if (bagMenu != null && bagMenu.IsOpen) bagMenu.CloseBag();
                    if (notebookMenu != null && notebookMenu.IsOpen) notebookMenu.CloseNotebook();
                    settingsMenu.ToggleSettings();
                });
            }
        }
    }

    private void SetupButtons()
    {
        if (rooftopKeyHotspot != null)
        {
            rooftopKeyHotspot.onClick.RemoveAllListeners();
            rooftopKeyHotspot.onClick.AddListener(OnRooftopKeyClicked);
            WireHotspotHover(rooftopKeyHotspot, v => keyHovered = v);
        }
        if (overdueSlipHotspot != null)
        {
            overdueSlipHotspot.onClick.RemoveAllListeners();
            overdueSlipHotspot.onClick.AddListener(OnOverdueSlipClicked);
            WireHotspotHover(overdueSlipHotspot, v => slipHovered = v);
        }
        if (stairwellDoorHotspot != null)
        {
            stairwellDoorHotspot.onClick.RemoveAllListeners();
            stairwellDoorHotspot.onClick.AddListener(OnStairwellDoorClicked);
            WireHotspotHover(stairwellDoorHotspot, v =>
            {
                doorHovered = v;
                if (stairwellTabHighlight != null && !doorDragHovered && !tabHighlightActive)
                {
                    stairwellTabHighlight.color = v ? new Color(1f, 0.92f, 0.55f, 0.18f) : new Color(1f, 0.92f, 0.55f, 0f);
                }
            });
        }
        if (eastTableHotspot != null)
        {
            eastTableHotspot.onClick.RemoveAllListeners();
            eastTableHotspot.onClick.AddListener(OnEastTableClicked);
            WireHotspotHover(eastTableHotspot, _ => { });
        }
        if (lilyBehindShelfHotspot != null)
        {
            lilyBehindShelfHotspot.onClick.RemoveAllListeners();
            lilyBehindShelfHotspot.onClick.AddListener(OnLilyBehindShelfClicked);
            WireHotspotHover(lilyBehindShelfHotspot, _ => { });
        }
        if (inspectModalCloseButton != null)
        {
            inspectModalCloseButton.onClick.RemoveAllListeners();
            inspectModalCloseButton.onClick.AddListener(OnInspectBackdropClicked);
        }
        if (takeActionButton != null)
        {
            takeActionButton.onClick.RemoveAllListeners();
            takeActionButton.onClick.AddListener(OnTakeInspectItemClicked);
        }
        if (dismissActionButton != null)
        {
            dismissActionButton.onClick.RemoveAllListeners();
            dismissActionButton.onClick.AddListener(() => CloseInspectModal(true));
        }
        if (openBagActionButton != null)
        {
            openBagActionButton.onClick.RemoveAllListeners();
            openBagActionButton.onClick.AddListener(OnOpenBagForDoorClicked);
        }
    }

    private IEnumerator BeginLibrarySequence()
    {
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.transform.SetAsLastSibling();
            fadeOverlay.alpha = 1f;
            fadeOverlay.blocksRaycasts = true;
        }

        float elapsed = 0f;
        float fadeDur = 0.80f;
        float targetVol = PlayerPrefs.GetFloat("BGM_Volume", targetBgmVolume);
        while (elapsed < fadeDur)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDur);
            if (fadeOverlay != null) fadeOverlay.alpha = 1f - t;
            if (bgmSource != null) bgmSource.volume = Mathf.Lerp(0f, targetVol, t);
            yield return null;
        }
        introStarted = true;

        if (fadeOverlay != null)
        {
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
            fadeOverlay.gameObject.SetActive(false);
        }

        EnqueueLibraryIntro();
        ShowNextLine();
    }

    private void EnqueueLibraryIntro()
    {
        currentPhase = ScenePhase.LibraryIntro;
        lineQueue.Clear();

        lineQueue.Enqueue(new DialogueLine("OLIVER", "Elara, about that school ledger you borrowed. It's still not back.", leftSprite: "oliver_talking", rightSprite: "elara_neutral"));
        lineQueue.Enqueue(new DialogueLine("ELARA", "I'll bring it tonight. I promise.", leftSprite: "oliver_neutral", rightSprite: "elara_worried"));
        lineQueue.Enqueue(new DialogueLine("", "(Ren Ishikawa drifts over from the east aisle.)"));
        lineQueue.Enqueue(new DialogueLine("REN", "You always take the window seat. East aisle. Third table.", leftSprite: "ren_slight_smile", rightSprite: "elara_neutral"));
        lineQueue.Enqueue(new DialogueLine("ELARA", "Have we met?", leftSprite: "ren_neutral", rightSprite: "elara_surprised"));
        lineQueue.Enqueue(new DialogueLine("REN", "No. Sorry. Lucky guess.", leftSprite: "ren_slight_smile", rightSprite: "elara_surprised"));
        lineQueue.Enqueue(new DialogueLine("", "(Behind a shelf, Lily holds two cups of tea and says nothing.)", revealLilyBehindShelf: true));
    }

    private void EnqueueRooftopConversation()
    {
        currentPhase = ScenePhase.RooftopIntro;
        lineQueue.Clear();

        lineQueue.Enqueue(new DialogueLine("ELARA", "Adrian, if I told you something that could hurt a lot of people, would you still want me to say it?", leftSprite: "elara_worried", rightSprite: "adrian_neutral"));
        lineQueue.Enqueue(new DialogueLine("ADRIAN", "I'd want you safe.", leftSprite: "elara_worried", rightSprite: "adrian_gentle"));
        lineQueue.Enqueue(new DialogueLine("ELARA", "That's not an answer.", leftSprite: "elara_angry", rightSprite: "adrian_tense"));
        lineQueue.Enqueue(new DialogueLine("", "(Her phone buzzes. She reads it and her face drains.)", triggerPhoneBuzz: true));
        lineQueue.Enqueue(new DialogueLine("BLUE", "4:17. Where it all began. Don't."));
        lineQueue.Enqueue(new DialogueLine("ELARA", "Spam. Just spam. Anyway, there's one more thing, and it's—", centerSprite: "elara_worried"));
        lineQueue.Enqueue(new DialogueLine("ADRIAN (NARR)", "And that was everything she said.", smashCutToBlack: true));
    }

    private void ShowNextLine()
    {
        if (lineQueue.Count == 0)
        {
            hasCurrentLine = false;
            if (currentPhase == ScenePhase.LibraryIntro || currentPhase == ScenePhase.LibraryInspecting)
            {
                EnterLibraryFreeLook();
            }
            else if (currentPhase == ScenePhase.RooftopIntro)
            {
                PresentChoice4();
            }
            else if (currentPhase == ScenePhase.Choice4Reply)
            {
                StartCoroutine(FinishScene4Routine());
            }
            return;
        }

        currentLine = lineQueue.Dequeue();
        hasCurrentLine = true;

        if (currentLine.revealLilyBehindShelf)
        {
            RevealLilyInWorld();
        }
        if (currentLine.triggerPhoneBuzz && phoneBuzzClip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(phoneBuzzClip, SettingsMenu.GlobalSoundVolume);
        }
        if (currentLine.smashCutToBlack)
        {
            ApplySmashCutToBlack();
        }

        ShowDialogueBoxWithText(currentLine.speaker, currentLine.text);
        ApplyLinePortraits(currentLine);
    }

    private void ApplySmashCutToBlack()
    {
        PlayerPrefs.SetInt(CLUE_BLUE_417, 1);
        PlayerPrefs.Save();
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();

        HideAllPortraitsImmediate();
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.alpha = 1f;
            fadeOverlay.blocksRaycasts = false;
            if (backgroundImage != null)
            {
                fadeOverlay.transform.SetSiblingIndex(backgroundImage.transform.GetSiblingIndex() + 1);
            }
        }
        if (bgmSource != null)
        {
            bgmSource.volume = 0f;
            bgmSource.Stop();
        }
    }

    private void EnsureLilyShadowSibling()
    {
        if (lilyShadowObject == null && lilyInWorldImage != null)
        {
            Transform existing = lilyInWorldImage.transform.parent != null ? lilyInWorldImage.transform.parent.Find("LilyShadow") : null;
            if (existing != null)
            {
                lilyShadowObject = existing.gameObject;
            }
            else if (lilyInWorldImage.transform.parent != null)
            {
                GameObject shObj = new GameObject("LilyShadow", typeof(RectTransform), typeof(Image));
                shObj.transform.SetParent(lilyInWorldImage.transform.parent, false);
                shObj.transform.SetSiblingIndex(lilyInWorldImage.transform.GetSiblingIndex());
                Image shImg = shObj.GetComponent<Image>();
                shImg.sprite = LoadSprite("courtyard_char_shadow");
                shImg.color = new Color(0.18f, 0.12f, 0.08f, 0.55f);
                shImg.raycastTarget = false;
                lilyShadowObject = shObj;
            }
        }

        if (lilyShadowObject != null)
        {
            RectTransform shRt = lilyShadowObject.GetComponent<RectTransform>();
            if (shRt != null)
            {
                shRt.anchorMin = new Vector2(0.488f, 0.312f);
                shRt.anchorMax = new Vector2(0.562f, 0.338f);
                shRt.offsetMin = Vector2.zero;
                shRt.offsetMax = Vector2.zero;
            }
            Image shImg = lilyShadowObject.GetComponent<Image>();
            if (shImg != null) shImg.color = new Color(0.14f, 0.09f, 0.06f, 0.65f);
            lilyShadowObject.SetActive(false);
        }
    }

    private void RevealLilyInWorld()
    {
        if (libraryShelfFrontOverlay != null) libraryShelfFrontOverlay.SetActive(true);
        if (lilyShadowObject != null) lilyShadowObject.SetActive(true);
        if (lilyInWorldImage != null)
        {
            lilyInWorldImage.gameObject.SetActive(true);
            if (lilyFadeCoroutine != null) StopCoroutine(lilyFadeCoroutine);
            lilyFadeCoroutine = StartCoroutine(FadeCanvasGroupRoutine(lilyInWorldCg, 1f, 0.45f, false));
        }
    }

    private void ShowDialogueBoxWithText(string speaker, string bodyText)
    {
        if (dialogueBox != null)
        {
            dialogueBox.SetActive(true);
            dialogueBox.transform.SetAsLastSibling();
        }
        KeepHUDOnTop();

        if (speakerText != null)
        {
            speakerText.text = speaker;
            speakerText.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(speaker));
        }

        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypeDialogueRoutine(bodyText));
    }

    private IEnumerator TypeDialogueRoutine(string fullText)
    {
        isTyping = true;
        if (dialogueText != null) dialogueText.text = "";

        float charDelay = 0.018f;
        for (int i = 0; i < fullText.Length; i++)
        {
            if (dialogueText != null) dialogueText.text = fullText.Substring(0, i + 1);
            yield return new WaitForSeconds(charDelay);
        }

        if (dialogueText != null) dialogueText.text = fullText;
        isTyping = false;
        typingCoroutine = null;
    }

    private void AdvanceDialogue()
    {
        PlayClickSound();
        if (isTyping)
        {
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            typingCoroutine = null;
            if (dialogueText != null) dialogueText.text = currentLine.text;
            isTyping = false;
            return;
        }

        ShowNextLine();
    }

    private void EnterLibraryFreeLook()
    {
        currentPhase = ScenePhase.LibraryFreeLook;
        currentInspectTarget = InspectTarget.None;
        hasCurrentLine = false;
        isInspectOpen = false;
        HideAllPortraits();

        if (dialogueBox != null) dialogueBox.SetActive(false);
        if (inspectActionBar != null) inspectActionBar.SetActive(false);

        SetLibraryHotspotsActive(true);

        if (libraryHookEmptyPatch != null) libraryHookEmptyPatch.SetActive(RooftopKeyTaken);
        if (libraryDeskEmptyPatch != null) libraryDeskEmptyPatch.SetActive(OverdueSlipTaken);
        if (rooftopKeyHotspot != null) rooftopKeyHotspot.gameObject.SetActive(!RooftopKeyTaken);
        if (rooftopKeyHalo != null) rooftopKeyHalo.gameObject.SetActive(!RooftopKeyTaken);
        if (overdueSlipHotspot != null) overdueSlipHotspot.gameObject.SetActive(!OverdueSlipTaken);
        if (overdueSlipHalo != null) overdueSlipHalo.gameObject.SetActive(!OverdueSlipTaken);

        if (!StairwellUnlocked && !hasSlidInObjective)
        {
            hasSlidInObjective = true;
            SlideInObjectivePrompt();
        }
        KeepHUDOnTop();
    }

    private void SetLibraryHotspotsActive(bool active)
    {
        bool showKey = active && !RooftopKeyTaken;
        bool showSlip = active && !OverdueSlipTaken;

        if (rooftopKeyHotspot != null) rooftopKeyHotspot.gameObject.SetActive(showKey);
        if (rooftopKeyHalo != null) rooftopKeyHalo.gameObject.SetActive(showKey);
        if (overdueSlipHotspot != null) overdueSlipHotspot.gameObject.SetActive(showSlip);
        if (overdueSlipHalo != null) overdueSlipHalo.gameObject.SetActive(showSlip);
        if (stairwellDoorHotspot != null) stairwellDoorHotspot.gameObject.SetActive(active);
        if (eastTableHotspot != null) eastTableHotspot.gameObject.SetActive(active);
        if (lilyBehindShelfHotspot != null) lilyBehindShelfHotspot.gameObject.SetActive(active);
    }

    private void OnRooftopKeyClicked()
    {
        if (!CanHighlightItems()) return;
        PlayClickSound();
        currentInspectTarget = InspectTarget.RooftopKey;
        OpenItemInspect("item_rooftop_key", "A brass Rooftop Key hanging on a hook behind Oliver's desk.", true);
    }

    private void OnOverdueSlipClicked()
    {
        if (!CanHighlightItems()) return;
        PlayClickSound();
        currentInspectTarget = InspectTarget.OverdueSlip;
        OpenItemInspect("item_overdue_ledger_slip", "An overdue ledger slip naming a bound school ledger, three years old, never returned.", true);
    }

    private void OnEastTableClicked()
    {
        if (!CanHighlightItems()) return;
        PlayClickSound();
        currentPhase = ScenePhase.LibraryInspecting;
        currentInspectTarget = InspectTarget.None;
        SetLibraryHotspotsActive(false);
        lineQueue.Clear();
        lineQueue.Enqueue(new DialogueLine("ADRIAN", "East aisle, third table by the window. Ren knew Elara's exact spot.", centerSprite: "adrian_neutral"));
        ShowNextLine();
    }

    private void OnLilyBehindShelfClicked()
    {
        if (!CanHighlightItems()) return;
        PlayClickSound();
        currentPhase = ScenePhase.LibraryInspecting;
        currentInspectTarget = InspectTarget.None;
        SetLibraryHotspotsActive(false);
        lineQueue.Clear();
        lineQueue.Enqueue(new DialogueLine("ADRIAN", "Lily hasn't moved from behind the shelf. Two cups of tea, and neither one for us.", centerSprite: "adrian_tense"));
        ShowNextLine();
    }

    private void OnStairwellDoorClicked()
    {
        if (!CanHighlightItems()) return;
        if (StairwellUnlocked)
        {
            StartCoroutine(TransitionToRooftopRoutine());
            return;
        }

        if (doorLockedClip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(doorLockedClip, SettingsMenu.GlobalSoundVolume);
        }

        currentPhase = ScenePhase.LibraryInspecting;
        currentInspectTarget = InspectTarget.StairwellDoor;
        SetLibraryHotspotsActive(false);

        bool hasKey = RooftopKeyTaken || GameInventory.Items.Contains("Rooftop Key");
        if (!hasKey)
        {
            lineQueue.Clear();
            lineQueue.Enqueue(new DialogueLine("ADRIAN", "Locked. Maybe the library desk?", centerSprite: "adrian_tense"));
            ShowNextLine();
        }
        else
        {
            isInspectOpen = true;
            hasCurrentLine = false;
            currentInspectText = "Locked. Maybe the library desk?";
            ShowDialogueBoxWithText("ADRIAN", currentInspectText);
            ApplyLinePortraits(new DialogueLine("ADRIAN", currentInspectText, centerSprite: "adrian_tense"));
            ConfigureInspectBar(showTakeDismiss: false, showOpenBag: true);
        }
    }

    private void OpenItemInspect(string resourceName, string descriptionText, bool canTake)
    {
        EnsureInspectOverlay();
        if (inspectModal == null) return;

        currentPhase = ScenePhase.LibraryInspecting;
        isInspectOpen = true;
        HideAllPortraits();
        SetLibraryHotspotsActive(false);

        if (inspectItemImage != null)
        {
            inspectItemImage.sprite = LoadSprite(resourceName);
            inspectItemImage.preserveAspect = true;
            inspectItemImage.color = Color.white;
        }

        inspectModal.SetActive(true);
        inspectModal.transform.SetAsLastSibling();
        if (inspectModalCg != null)
        {
            inspectModalCg.interactable = true;
            inspectModalCg.blocksRaycasts = true;
            if (inspectFadeCoroutine != null) StopCoroutine(inspectFadeCoroutine);
            inspectFadeCoroutine = StartCoroutine(FadeCanvasGroupRoutine(inspectModalCg, 1f, 0.22f, false));
        }

        currentInspectText = descriptionText;
        ShowDialogueBoxWithText("", descriptionText);
        ConfigureInspectBar(showTakeDismiss: canTake, showOpenBag: false);
        KeepHUDOnTop();
    }

    private void OnInspectBackdropClicked()
    {
        if (!isInspectOpen) return;
        if (isTyping)
        {
            PlayClickSound();
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            typingCoroutine = null;
            if (dialogueText != null) dialogueText.text = currentInspectText;
            isTyping = false;
            return;
        }
        CloseInspectModal(false);
    }

    private void CloseInspectModal(bool forceClose)
    {
        if (!isInspectOpen) return;
        if (!forceClose && isTyping)
        {
            OnInspectBackdropClicked();
            return;
        }

        PlayClickSound();
        isInspectOpen = false;
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = null;
        isTyping = false;

        if (inspectActionBar != null) inspectActionBar.SetActive(false);
        if (inspectModalCg != null && inspectModal != null && inspectModal.activeSelf)
        {
            inspectModalCg.interactable = false;
            inspectModalCg.blocksRaycasts = false;
            if (inspectFadeCoroutine != null) StopCoroutine(inspectFadeCoroutine);
            inspectFadeCoroutine = StartCoroutine(FadeCanvasGroupRoutine(inspectModalCg, 0f, 0.18f, true));
        }

        EnterLibraryFreeLook();
    }

    private void OnTakeInspectItemClicked()
    {
        PlayClickSound();
        if (currentInspectTarget == InspectTarget.RooftopKey && !RooftopKeyTaken)
        {
            RooftopKeyTaken = true;
            GameInventory.AddItem("Rooftop Key");
            if (libraryHookEmptyPatch != null) libraryHookEmptyPatch.SetActive(true);
            if (objectiveBodyText != null)
            {
                objectiveBodyText.text = "Got the Rooftop Key! Open your bag and use it on the stairwell door.";
            }
        }
        else if (currentInspectTarget == InspectTarget.OverdueSlip && !OverdueSlipTaken)
        {
            OverdueSlipTaken = true;
            GameInventory.AddItem("Overdue Ledger Slip");
            if (libraryDeskEmptyPatch != null) libraryDeskEmptyPatch.SetActive(true);
        }

        if (bagMenu != null) bagMenu.RefreshBagUI();
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
        CloseInspectModal(true);
    }

    private void OnOpenBagForDoorClicked()
    {
        if (bagMenu == null) return;
        PlayClickSound();
        if (isTyping)
        {
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            typingCoroutine = null;
            if (dialogueText != null) dialogueText.text = currentInspectText;
            isTyping = false;
        }
        bagMenu.OpenForTarget(HandleBagItemUseOnDoor);
    }

    private bool HandleBagItemUseOnDoor(string itemName, out string feedbackMessage)
    {
        if (currentInspectTarget == InspectTarget.StairwellDoor && !StairwellUnlocked && itemName == "Rooftop Key")
        {
            UnlockStairwellAndAdvance();
            feedbackMessage = "";
            return true;
        }
        feedbackMessage = "This item cannot be used on the stairwell lock.";
        return false;
    }

    private void HandleBagDragHover(bool isDragging, string itemName, Vector2 screenPos)
    {
        if (currentPhase != ScenePhase.LibraryFreeLook || StairwellUnlocked)
        {
            SetDoorDragHover(false);
            return;
        }
        bool overDoor = isDragging && IsScreenPointOverHotspot(stairwellDoorHotspot, screenPos, 18f);
        SetDoorDragHover(overDoor);
    }

    private void SetDoorDragHover(bool active)
    {
        doorDragHovered = active;
        if (stairwellTabHighlight != null)
        {
            stairwellTabHighlight.color = active ? new Color(1f, 0.92f, 0.55f, 0.35f) : new Color(1f, 0.92f, 0.55f, 0f);
        }
    }

    private bool HandleBagItemDroppedOnScreen(string itemName, Vector2 screenPos, out string feedbackMessage)
    {
        if (!StairwellUnlocked &&
            currentPhase == ScenePhase.LibraryFreeLook &&
            IsScreenPointOverHotspot(stairwellDoorHotspot, screenPos, 18f))
        {
            if (itemName == "Rooftop Key")
            {
                currentInspectTarget = InspectTarget.StairwellDoor;
                UnlockStairwellAndAdvance();
                feedbackMessage = "";
                return true;
            }
            feedbackMessage = "That doesn't fit the stairwell lock.";
            return false;
        }
        feedbackMessage = "";
        return false;
    }

    private void UnlockStairwellAndAdvance()
    {
        StairwellUnlocked = true;
        GameInventory.RemoveItem("Rooftop Key");
        if (bagMenu != null) bagMenu.RefreshBagUI();
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();

        if (doorUnlockClip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(doorUnlockClip, SettingsMenu.GlobalSoundVolume);
        }

        if (objectiveCounterText != null)
        {
            objectiveCounterText.text = "1/1";
            objectiveCounterText.color = new Color(0.75f, 1f, 0.85f, 1f);
        }
        if (objectiveBodyText != null)
        {
            objectiveBodyText.text = "Stairwell unlocked! Heading up to the rooftop.";
        }
        if (checkAnimCoroutine != null) StopCoroutine(checkAnimCoroutine);
        checkAnimCoroutine = StartCoroutine(PlayCheckAnimationRoutine());
        FadeOutObjectivePromptToRight(1.6f);

        isInspectOpen = false;
        if (inspectActionBar != null) inspectActionBar.SetActive(false);
        if (inspectModal != null) inspectModal.SetActive(false);
        SetDoorDragHover(false);

        StartCoroutine(TransitionToRooftopRoutine());
    }

    private IEnumerator TransitionToRooftopRoutine()
    {
        isTransitioning = true;
        SetLibraryHotspotsActive(false);
        HideAllPortraits();
        if (dialogueBox != null) dialogueBox.SetActive(false);

        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.transform.SetAsLastSibling();
            fadeOverlay.blocksRaycasts = true;
        }

        float startVol = bgmSource != null ? bgmSource.volume : 0f;
        float dur = 0.85f;
        float e = 0f;
        while (e < dur)
        {
            e += Time.unscaledDeltaTime;
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(e / dur));
            if (fadeOverlay != null) fadeOverlay.alpha = s;
            if (bgmSource != null) bgmSource.volume = Mathf.Lerp(startVol, 0f, s);
            yield return null;
        }

        // Swap world layers from Library -> Rooftop
        if (backgroundImage != null) backgroundImage.sprite = LoadSprite("bg_rooftop_afternoon");
        if (libraryHookEmptyPatch != null) libraryHookEmptyPatch.SetActive(false);
        if (libraryDeskEmptyPatch != null) libraryDeskEmptyPatch.SetActive(false);
        if (lilyShadowObject != null) lilyShadowObject.SetActive(false);
        if (lilyInWorldImage != null) lilyInWorldImage.gameObject.SetActive(false);
        if (libraryShelfFrontOverlay != null) libraryShelfFrontOverlay.SetActive(false);

        if (bgmSource != null && rooftopBgmClip != null)
        {
            bgmSource.clip = rooftopBgmClip;
            bgmSource.volume = 0f;
            bgmSource.Play();
        }

        float targetVol = PlayerPrefs.GetFloat("BGM_Volume", targetBgmVolume);
        e = 0f;
        while (e < dur)
        {
            e += Time.unscaledDeltaTime;
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(e / dur));
            if (fadeOverlay != null) fadeOverlay.alpha = 1f - s;
            if (bgmSource != null) bgmSource.volume = Mathf.Lerp(0f, targetVol, s);
            yield return null;
        }

        if (fadeOverlay != null)
        {
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
            fadeOverlay.gameObject.SetActive(false);
        }

        isTransitioning = false;
        EnqueueRooftopConversation();
        ShowNextLine();
    }

    private void PresentChoice4()
    {
        waitingForChoice = true;
        HideAllPortraits();
        if (dialogueBox != null) dialogueBox.SetActive(false);

        string[] options = new string[]
        {
            "Notice: Ren knew her seat",
            "Notice: Lily hiding with tea, and Oliver's missing ledger",
            "Press Adrian: \"You stopped right as she said 'one more thing.'\""
        };

        choiceUI.ShowChoices("CHOICE 4: WHAT DO YOU DO?", options, OnChoice4Selected);
    }

    private void OnChoice4Selected(int index)
    {
        waitingForChoice = false;
        currentPhase = ScenePhase.Choice4Reply;
        lineQueue.Clear();

        if (index == 0)
        {
            PlayerPrefs.SetInt(CLUE_REN_SLIP, 1);
            PlayerPrefs.Save();
            lineQueue.Enqueue(new DialogueLine("ADRIAN", "\"You always take the window seat. East aisle. Third table.\" Ren knew where she sat without ever supposedly meeting her.", centerSprite: "adrian_neutral"));
        }
        else if (index == 1)
        {
            PlayerPrefs.SetInt(CLUE_LEDGER_LILY, 1);
            PlayerPrefs.Save();
            lineQueue.Enqueue(new DialogueLine("ADRIAN", "Oliver is still missing the school ledger Elara borrowed—and Lily waited behind the shelf with two cups of tea, saying nothing.", centerSprite: "adrian_tense"));
        }
        else
        {
            int at = PlayerPrefs.GetInt(GreenhouseInteriorController.PREF_ADRIAN_TRUST, 2);
            lineQueue.Enqueue(new DialogueLine("YOU", "You stopped right as she said 'one more thing.'", centerSprite: "adrian_awkward"));
            if (at >= 3)
            {
                PlayerPrefs.SetInt(FLAG_ADRIAN_CRACK, 1);
                PlayerPrefs.SetInt(GreenhouseInteriorController.PREF_ADRIAN_TRUST, Mathf.Clamp(at - 1, 0, 5));
                PlayerPrefs.Save();
                lineQueue.Enqueue(new DialogueLine("ADRIAN", "...She asked me not to tell anyone. I'm not ready to say it yet.", centerSprite: "adrian_tense"));
            }
            else
            {
                PlayerPrefs.SetInt(FLAG_ADRIAN_LIE, 1);
                PlayerPrefs.Save();
                lineQueue.Enqueue(new DialogueLine("ADRIAN", "That's all she said.", centerSprite: "adrian_awkward"));
            }
        }

        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
        ShowNextLine();
    }

    private IEnumerator FinishScene4Routine()
    {
        isTransitioning = true;
        HideAllPortraits();
        if (dialogueBox != null) dialogueBox.SetActive(false);

        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.transform.SetAsLastSibling();
            fadeOverlay.blocksRaycasts = true;
        }

        float startA = fadeOverlay != null ? fadeOverlay.alpha : 0f;
        float startVol = bgmSource != null ? bgmSource.volume : 0f;
        float e = 0f;
        float dur = 0.9f;
        while (e < dur)
        {
            e += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(e / dur);
            if (fadeOverlay != null) fadeOverlay.alpha = Mathf.Lerp(startA, 1f, t);
            if (bgmSource != null) bgmSource.volume = Mathf.Lerp(startVol, 0f, t);
            yield return null;
        }

        if (fadeOverlay != null) fadeOverlay.alpha = 1f;
        if (bgmSource != null)
        {
            bgmSource.volume = 0f;
            bgmSource.Stop();
        }

        if (Application.CanStreamedLevelBeLoaded("MenuScreen"))
        {
            SceneManager.LoadScene("MenuScreen");
        }
        else
        {
            isTransitioning = false;
        }
    }

    private void ApplyLinePortraits(DialogueLine line)
    {
        bool useCenter = !string.IsNullOrEmpty(line.centerSprite);
        if (useCenter)
        {
            SetPortraitSlot(leftPortraitImage, leftPortraitCg, "", false);
            SetPortraitSlot(rightPortraitImage, rightPortraitCg, "", false);
            bool adrianIdle = line.speaker == "YOU";
            SetPortraitSlot(centerPortraitImage, centerPortraitCg, line.centerSprite, !adrianIdle);
        }
        else
        {
            SetPortraitSlot(centerPortraitImage, centerPortraitCg, "", false);
            bool leftSpeaking = line.speaker == "OLIVER" || line.speaker == "REN" || (line.speaker == "ELARA" && !string.IsNullOrEmpty(line.leftSprite) && line.leftSprite.StartsWith("elara_"));
            bool rightSpeaking = !leftSpeaking && !string.IsNullOrEmpty(line.speaker);
            SetPortraitSlot(leftPortraitImage, leftPortraitCg, line.leftSprite, leftSpeaking);
            SetPortraitSlot(rightPortraitImage, rightPortraitCg, line.rightSprite, rightSpeaking);
        }
    }

    private void SetPortraitSlot(Image img, CanvasGroup cg, string resourceName, bool isSpeaker)
    {
        if (img == null || cg == null) return;
        bool shouldShow = !string.IsNullOrEmpty(resourceName);

        if (!shouldShow)
        {
            if (img.gameObject.activeSelf && cg.alpha > 0.01f) StartPortraitFade(img, cg, false);
            else { img.gameObject.SetActive(false); cg.alpha = 0f; }
            return;
        }

        Sprite sp = LoadSprite(resourceName);
        if (sp == null) { img.gameObject.SetActive(false); cg.alpha = 0f; return; }

        bool wasHidden = !img.gameObject.activeSelf || cg.alpha < 0.05f;
        img.sprite = sp;
        img.preserveAspect = true;
        img.color = isSpeaker ? Color.white : new Color(0.76f, 0.78f, 0.82f, 1f);
        img.gameObject.SetActive(true);

        if (wasHidden) StartPortraitFade(img, cg, true);
        else if (portraitFadeRoutines.ContainsKey(img) && portraitFadeRoutines[img] != null)
        {
            StopCoroutine(portraitFadeRoutines[img]);
            portraitFadeRoutines[img] = null;
            cg.alpha = 1f;
        }
        else cg.alpha = 1f;

        if (isSpeaker) PlaySpeakPop(img);
    }

    private void StartPortraitFade(Image img, CanvasGroup cg, bool fadeIn)
    {
        if (portraitFadeRoutines.TryGetValue(img, out Coroutine prev) && prev != null) StopCoroutine(prev);
        portraitFadeRoutines[img] = StartCoroutine(FadePortraitRoutine(img, cg, fadeIn));
    }

    private IEnumerator FadePortraitRoutine(Image img, CanvasGroup cg, bool fadeIn)
    {
        float startA = cg.alpha;
        float endA = fadeIn ? 1f : 0f;
        float dur = 0.16f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            cg.alpha = Mathf.Lerp(startA, endA, Mathf.Clamp01(t / dur));
            yield return null;
        }
        cg.alpha = endA;
        if (!fadeIn) img.gameObject.SetActive(false);
        portraitFadeRoutines[img] = null;
    }

    private void PlaySpeakPop(Image img)
    {
        if (!portraitBaseAnchors.TryGetValue(img, out Vector2 basePos))
        {
            basePos = img.rectTransform.anchoredPosition;
            portraitBaseAnchors[img] = basePos;
        }
        if (portraitPopRoutines.TryGetValue(img, out Coroutine prev) && prev != null) StopCoroutine(prev);
        portraitPopRoutines[img] = StartCoroutine(SpeakPopRoutine(img, basePos));
    }

    private IEnumerator SpeakPopRoutine(Image img, Vector2 basePos)
    {
        RectTransform rt = img.rectTransform;
        float dur = 0.14f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / dur);
            float hop = Mathf.Sin(u * Mathf.PI) * 14f;
            float s = 1f + Mathf.Sin(u * Mathf.PI) * 0.03f;
            rt.anchoredPosition = basePos + new Vector2(0f, hop);
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        rt.anchoredPosition = basePos;
        rt.localScale = Vector3.one;
        portraitPopRoutines[img] = null;
    }

    private void HideAllPortraitsImmediate()
    {
        if (leftPortraitImage != null) { leftPortraitImage.gameObject.SetActive(false); if (leftPortraitCg != null) leftPortraitCg.alpha = 0f; }
        if (rightPortraitImage != null) { rightPortraitImage.gameObject.SetActive(false); if (rightPortraitCg != null) rightPortraitCg.alpha = 0f; }
        if (centerPortraitImage != null) { centerPortraitImage.gameObject.SetActive(false); if (centerPortraitCg != null) centerPortraitCg.alpha = 0f; }
    }

    private void HideAllPortraits()
    {
        SetPortraitSlot(leftPortraitImage, leftPortraitCg, "", false);
        SetPortraitSlot(rightPortraitImage, rightPortraitCg, "", false);
        SetPortraitSlot(centerPortraitImage, centerPortraitCg, "", false);
    }

    private void EnsureInspectOverlay()
    {
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        Transform existingModal = transform.Find("InspectModal");
        if (existingModal != null)
        {
            inspectModal = existingModal.gameObject;
            inspectModalCg = existingModal.GetComponent<CanvasGroup>();
            inspectModalCloseButton = existingModal.GetComponent<Button>();
            inspectItemImage = existingModal.Find("InspectItemImage")?.GetComponent<Image>();
        }

        Transform existingBar = transform.Find("InspectActionBar");
        if (existingBar != null)
        {
            inspectActionBar = existingBar.gameObject;
            if (takeActionButton == null) takeActionButton = existingBar.Find("TakeButton")?.GetComponent<Button>();
            if (dismissActionButton == null) dismissActionButton = existingBar.Find("DismissButton")?.GetComponent<Button>();
            if (openBagActionButton == null) openBagActionButton = existingBar.Find("OpenBagButton")?.GetComponent<Button>();
        }
    }

    private void ConfigureInspectBar(bool showTakeDismiss, bool showOpenBag)
    {
        EnsureInspectOverlay();
        if (takeActionButton != null) takeActionButton.gameObject.SetActive(showTakeDismiss);
        if (dismissActionButton != null) dismissActionButton.gameObject.SetActive(showTakeDismiss);
        if (openBagActionButton != null) openBagActionButton.gameObject.SetActive(showOpenBag);
        if (inspectActionBar != null)
        {
            inspectActionBar.SetActive(showTakeDismiss || showOpenBag);
            if (dialogueBox != null) inspectActionBar.transform.SetSiblingIndex(dialogueBox.transform.GetSiblingIndex() + 1);
            else inspectActionBar.transform.SetAsLastSibling();
        }
    }

    private void EnsureObjectivePromptBox()
    {
        if (objectivePanel != null && objectiveRect != null)
        {
            objectiveRect.anchoredPosition = new Vector2(610f, -18f);
        }
    }

    private void SlideInObjectivePrompt()
    {
        if (objectiveRect == null) return;
        objectivePanel.transform.SetAsLastSibling();
        KeepHUDOnTop();
        if (objectiveAnimCoroutine != null) StopCoroutine(objectiveAnimCoroutine);
        objectiveAnimCoroutine = StartCoroutine(SlidePromptRoutine(true, 0f));
    }

    private void FadeOutObjectivePromptToRight(float delay)
    {
        if (objectiveRect == null) return;
        if (objectiveAnimCoroutine != null) StopCoroutine(objectiveAnimCoroutine);
        objectiveAnimCoroutine = StartCoroutine(SlidePromptRoutine(false, delay));
    }

    private IEnumerator SlidePromptRoutine(bool slideIn, float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        if (slideIn) objectiveRect.gameObject.SetActive(true);
        Vector2 startPos = slideIn ? new Vector2(610f, -18f) : objectiveRect.anchoredPosition;
        Vector2 endPos = slideIn ? new Vector2(-24f, -18f) : new Vector2(610f, -18f);
        float startAlpha = slideIn ? 0f : objectiveCg.alpha;
        float endAlpha = slideIn ? 1f : 0f;
        float elapsed = 0f;
        float dur = 0.42f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
            objectiveRect.anchoredPosition = Vector2.Lerp(startPos, endPos, s);
            objectiveCg.alpha = Mathf.Lerp(startAlpha, endAlpha, s);
            yield return null;
        }
        objectiveRect.anchoredPosition = endPos;
        objectiveCg.alpha = endAlpha;
        if (!slideIn) objectiveRect.gameObject.SetActive(false);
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

    private void UpdateTabHighlight()
    {
        bool holdTab = IsTabHeld() && CanHighlightItems();
        if (holdTab == tabHighlightActive) return;
        tabHighlightActive = holdTab;

        ApplyHotspotHighlight(rooftopKeyHotspot, holdTab);
        ApplyHotspotHighlight(overdueSlipHotspot, holdTab);
        ApplyHotspotHighlight(stairwellDoorHotspot, holdTab);
        ApplyHotspotHighlight(lilyBehindShelfHotspot, holdTab);
        if (stairwellTabHighlight != null && !doorDragHovered)
        {
            stairwellTabHighlight.color = holdTab ? new Color(1f, 0.92f, 0.55f, 0.22f) : new Color(1f, 0.92f, 0.55f, 0f);
        }
    }

    private void ApplyHotspotHighlight(Button btn, bool active)
    {
        if (btn == null || !btn.gameObject.activeInHierarchy) return;
        InteractableItemHighlight hl = btn.GetComponent<InteractableItemHighlight>();
        if (hl != null) hl.SetHighlight(active);
    }

    private void WireHotspotHover(Button btn, System.Action<bool> onHoverChanged)
    {
        if (btn == null) return;
        EventTrigger trigger = btn.GetComponent<EventTrigger>();
        if (trigger == null) trigger = btn.gameObject.AddComponent<EventTrigger>();
        trigger.triggers.Clear();

        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            if (CanHighlightItems()) PlayHoverSound();
            onHoverChanged?.Invoke(true);
        });
        trigger.triggers.Add(enter);

        var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => onHoverChanged?.Invoke(false));
        trigger.triggers.Add(exit);
    }

    private void UpdateHaloPulses()
    {
        if (rooftopKeyHalo != null && rooftopKeyHalo.gameObject.activeSelf)
        {
            float basePulse = 0.52f + 0.30f * Mathf.Sin(Time.time * 3.2f);
            float a = CanHighlightItems() ? ((keyHovered || tabHighlightActive) ? 0.96f : basePulse) : 0.22f;
            rooftopKeyHalo.color = new Color(1f, 0.86f, 0.32f, a);
            float s = ((keyHovered || tabHighlightActive) && CanHighlightItems()) ? 1.12f : 0.94f + 0.08f * Mathf.Sin(Time.time * 3.2f);
            rooftopKeyHalo.rectTransform.localScale = new Vector3(s, s, 1f);
        }
        if (overdueSlipHalo != null && overdueSlipHalo.gameObject.activeSelf)
        {
            float basePulse = 0.42f + 0.25f * Mathf.Sin(Time.time * 2.6f);
            float a = CanHighlightItems() ? ((slipHovered || tabHighlightActive) ? 0.92f : basePulse) : 0.18f;
            overdueSlipHalo.color = new Color(0.84f, 0.90f, 1f, a);
            float s = ((slipHovered || tabHighlightActive) && CanHighlightItems()) ? 1.10f : 0.96f + 0.06f * Mathf.Sin(Time.time * 2.6f);
            overdueSlipHalo.rectTransform.localScale = new Vector3(s, s, 1f);
        }
    }

    private IEnumerator FadeCanvasGroupRoutine(CanvasGroup cg, float targetAlpha, float duration, bool deactivateOnZero)
    {
        if (cg == null) yield break;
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
    }

    private Sprite LoadSprite(string resourceName)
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

    private void KeepHUDOnTop()
    {
        if (objectivePanel != null && objectivePanel.activeSelf) objectivePanel.transform.SetAsLastSibling();
        if (settingsIconButton != null) settingsIconButton.transform.SetAsLastSibling();
        Transform bagBtn = transform.Find("BagIconButton");
        if (bagBtn != null) bagBtn.SetAsLastSibling();
        Transform nbBtn = transform.Find("NotebookIconButton");
        if (nbBtn != null) nbBtn.SetAsLastSibling();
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

    private bool IsSettingsOpen()
    {
        if (settingsMenu == null || !settingsMenu.gameObject.activeInHierarchy) return false;
        CanvasGroup cg = settingsMenu.GetComponent<CanvasGroup>();
        return cg == null || cg.alpha > 0.1f;
    }

    private bool IsAnyPopupOpen()
    {
        if (IsSettingsOpen()) return true;
        if (saveArchiveMenu != null && saveArchiveMenu.IsOpen) return true;
        if (bagMenu != null && bagMenu.IsOpen) return true;
        if (notebookMenu != null && notebookMenu.IsOpen) return true;
        if (choiceUI != null && choiceUI.IsOpen) return true;
        return false;
    }

    private bool IsBlockingModalForNotebook()
    {
        if (isTransitioning || isInspectOpen || waitingForChoice) return true;
        if (IsSettingsOpen()) return true;
        if (saveArchiveMenu != null && saveArchiveMenu.IsOpen) return true;
        if (bagMenu != null && bagMenu.IsOpen) return true;
        if (choiceUI != null && choiceUI.IsOpen) return true;
        return false;
    }

    private bool CanProcessSceneInput()
    {
        if (isTransitioning || waitingForChoice) return false;
        if (IsAnyPopupOpen()) return false;
        return true;
    }

    private static bool WasKeyboardAdvancePressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        return UnityEngine.InputSystem.Keyboard.current != null &&
               (UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame ||
                UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#endif
    }

    private static bool WasAdvancePressedThisFrame()
    {
        bool pointerClick = false;
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Mouse.current != null &&
            UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
        {
            pointerClick = !IsPointerOverInteractiveControl();
        }
        return pointerClick || WasKeyboardAdvancePressedThisFrame();
#else
        if (Input.GetMouseButtonDown(0))
        {
            pointerClick = !IsPointerOverInteractiveControl();
        }
        return pointerClick || WasKeyboardAdvancePressedThisFrame();
#endif
    }

    private static bool IsTabHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return UnityEngine.InputSystem.Keyboard.current != null &&
               UnityEngine.InputSystem.Keyboard.current.tabKey.isPressed;
#else
        return Input.GetKey(KeyCode.Tab);
#endif
    }

    private static bool IsPointerOverInteractiveControl()
    {
        if (EventSystem.current == null) return false;
        Vector2 pos;
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Mouse.current == null) return false;
        pos = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
#else
        pos = Input.mousePosition;
#endif
        var ped = new PointerEventData(EventSystem.current) { position = pos };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(ped, results);
        foreach (var r in results)
        {
            if (r.gameObject == null) continue;
            string n = r.gameObject.name;
            if (n.Contains("SettingsIcon") || n.Contains("BagIcon") || n.Contains("NotebookIcon") ||
                n.Contains("TakeButton") || n.Contains("DismissButton") || n.Contains("OpenBagButton"))
            {
                return true;
            }
        }
        return false;
    }
}
