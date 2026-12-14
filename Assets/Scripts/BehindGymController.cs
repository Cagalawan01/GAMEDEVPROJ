using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class BehindGymController : MonoBehaviour
{
    public const string SCENE_NAME = "BehindGymScene";
    public const string CLUE_DYLAN_ALIBI = "CLUE_DYLAN_ALIBI";
    public const string CLUE_DOCUMENT_STAKES = "CLUE_DOCUMENT_STAKES";
    public const string PREF_NOAH_HEAT = "NOAH_HEAT";

    public static bool DocumentCornerTaken = false;

    private struct DialogueLine
    {
        public string speaker;
        public string text;
        public string leftSprite;
        public string rightSprite;
        public string centerSprite;
        public bool triggerLockerSlam;

        public DialogueLine(
            string speaker,
            string text,
            string leftSprite = "",
            string rightSprite = "",
            string centerSprite = "",
            bool triggerLockerSlam = false)
        {
            this.speaker = speaker;
            this.text = text;
            this.leftSprite = leftSprite;
            this.rightSprite = rightSprite;
            this.centerSprite = centerSprite;
            this.triggerLockerSlam = triggerLockerSlam;
        }
    }

    [Header("Background & Audio")]
    [SerializeField] private RectTransform backgroundRect;
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip lockerSlamClip;
    [SerializeField] private AudioClip footstepsClip;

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

    [Header("Free-Look Hotspots")]
    [SerializeField] private Button documentCornerButton;
    [SerializeField] private Image documentCornerHalo;
    [SerializeField] private Button gymLockersButton;
    [SerializeField] private Button gymExitLaneButton;

    [Header("Item Inspect Overlay")]
    [SerializeField] private GameObject inspectModal;
    [SerializeField] private CanvasGroup inspectModalCg;
    [SerializeField] private Button inspectModalCloseButton;
    [SerializeField] private Image inspectItemImage;
    [SerializeField] private GameObject inspectActionBar;
    [SerializeField] private Button takeActionButton;
    [SerializeField] private Button dismissActionButton;

    [Header("Fade Overlay")]
    [SerializeField] private CanvasGroup fadeOverlay;

    private DialogueChoiceUI choiceUI;
    private SceneBagMenu bagMenu;
    private NotebookMenu notebookMenu;

    private readonly Queue<DialogueLine> lineQueue = new Queue<DialogueLine>();
    private DialogueLine currentLine;
    private string currentInspectText = "";
    private bool hasCurrentLine = false;
    private bool isTyping = false;
    private bool waitingForChoice = false;
    private bool introCompleted = false;
    private bool isFreeLook = false;
    private bool isTransitioning = false;
    private bool isInspectOpen = false;
    private bool tabHighlightActive = false;
    private bool hasSlidInObjective = false;

    private float targetBgmVolume = 0.55f;
    private bool introStarted = false;
    private Coroutine typingCoroutine;
    private Coroutine objectiveAnimCoroutine;
    private Coroutine checkAnimCoroutine;
    private Coroutine inspectFadeCoroutine;
    private Coroutine screenShakeCoroutine;
    private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
    private readonly Dictionary<Image, Coroutine> portraitFadeRoutines = new Dictionary<Image, Coroutine>();
    private readonly Dictionary<Image, Coroutine> portraitPopRoutines = new Dictionary<Image, Coroutine>();
    private readonly Dictionary<Image, Vector2> portraitBaseAnchors = new Dictionary<Image, Vector2>();

    public static void ResetScene3Flags()
    {
        DocumentCornerTaken = false;
        PlayerPrefs.DeleteKey(CLUE_DYLAN_ALIBI);
        PlayerPrefs.DeleteKey(CLUE_DOCUMENT_STAKES);
        PlayerPrefs.DeleteKey(PREF_NOAH_HEAT);
    }

    private void Awake()
    {
        CachePortraitAnchors();
        EnsureModernUI();
        EnsureRuntimeAudio();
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

        if (documentCornerButton != null) documentCornerButton.gameObject.SetActive(false);
        if (documentCornerHalo != null) documentCornerHalo.gameObject.SetActive(false);
        if (gymLockersButton != null) gymLockersButton.gameObject.SetActive(false);
        if (gymExitLaneButton != null) gymExitLaneButton.gameObject.SetActive(false);
    }

    private void Start()
    {
        EnsureRuntimeAudio();
        StartCoroutine(BeginSceneSequence());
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
        UpdateDocumentHaloPulse();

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
        return isFreeLook &&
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

    private void EnsureModernUI()
    {
        Transform legacyModal = transform.Find("ItemPreviewModal");
        if (legacyModal != null)
        {
            Destroy(legacyModal.gameObject);
        }

        EnsureObjectivePromptBox();
        EnsureInspectOverlay();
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
            bagMenu.RegisterTargetResolver(() => null);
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
        if (documentCornerButton != null)
        {
            documentCornerButton.onClick.RemoveAllListeners();
            documentCornerButton.onClick.AddListener(OnDocumentCornerClicked);
        }
        if (gymLockersButton != null)
        {
            gymLockersButton.onClick.RemoveAllListeners();
            gymLockersButton.onClick.AddListener(OnGymLockersClicked);
        }
        if (gymExitLaneButton != null)
        {
            gymExitLaneButton.onClick.RemoveAllListeners();
            gymExitLaneButton.onClick.AddListener(OnGymExitLaneClicked);
        }
        if (inspectModalCloseButton != null)
        {
            inspectModalCloseButton.onClick.RemoveAllListeners();
            inspectModalCloseButton.onClick.AddListener(OnInspectBackdropClicked);
        }
        if (takeActionButton != null)
        {
            takeActionButton.onClick.RemoveAllListeners();
            takeActionButton.onClick.AddListener(OnTakeDocumentCornerClicked);
        }
        if (dismissActionButton != null)
        {
            dismissActionButton.onClick.RemoveAllListeners();
            dismissActionButton.onClick.AddListener(() => CloseInspectModal(true));
        }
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
        if (lockerSlamClip == null) lockerSlamClip = Resources.Load<AudioClip>("locker_slam");
        if (footstepsClip == null) footstepsClip = Resources.Load<AudioClip>("gravel_footsteps");

        if (bgmSource != null)
        {
            if (bgmSource.clip == null) bgmSource.clip = Resources.Load<AudioClip>("behind_gym_bgm");
            bgmSource.spatialBlend = 0f;
            bgmSource.loop = true;
            bgmSource.volume = 0f;
            if (bgmSource.clip != null && !bgmSource.isPlaying) bgmSource.Play();
        }
    }

    private IEnumerator BeginSceneSequence()
    {
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.alpha = 1f;
            fadeOverlay.blocksRaycasts = true;
        }

        float elapsed = 0f;
        float fadeDur = 0.75f;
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

        EnqueueIntroArgument();
        ShowNextLine();
    }

    private void EnqueueIntroArgument()
    {
        lineQueue.Clear();
        lineQueue.Enqueue(new DialogueLine("ELARA", "Where is it, Noah?", leftSprite: "elara_angry", rightSprite: "noah_neutral"));
        lineQueue.Enqueue(new DialogueLine("NOAH", "I told you, I don't have your document.", leftSprite: "elara_angry", rightSprite: "noah_talking"));
        lineQueue.Enqueue(new DialogueLine("DYLAN", "He's been with me since lunch. Ask anyone.", leftSprite: "elara_worried", rightSprite: "dylan_talking"));
        lineQueue.Enqueue(new DialogueLine("ELARA", "This isn't about me. It's about what's written in it, and who it could hurt.", leftSprite: "elara_angry", rightSprite: "noah_neutral"));
        lineQueue.Enqueue(new DialogueLine("NOAH", "Back off, Elara. Some things don't need to come out.", leftSprite: "elara_angry", rightSprite: "noah_talking"));
        lineQueue.Enqueue(new DialogueLine("", "(Students gather behind the gym. Noah slams a locker hard enough to rattle the whole row, and Adrian steps between them.)", triggerLockerSlam: true));
        lineQueue.Enqueue(new DialogueLine("ELARA", "I'll give you until the festival. After that, I'm not asking.", leftSprite: "elara_angry", rightSprite: "noah_angry"));
    }

    private void ShowNextLine()
    {
        if (lineQueue.Count == 0)
        {
            hasCurrentLine = false;
            if (!introCompleted)
            {
                PresentChoice3();
            }
            else
            {
                EnterFreeLook();
            }
            return;
        }

        currentLine = lineQueue.Dequeue();
        hasCurrentLine = true;

        if (currentLine.triggerLockerSlam)
        {
            if (lockerSlamClip != null && sfxSource != null)
            {
                sfxSource.PlayOneShot(lockerSlamClip, SettingsMenu.GlobalSoundVolume);
            }
            PlayLockerSlamShake();
        }

        ShowDialogueBoxWithText(currentLine.speaker, currentLine.text);
        ApplyLinePortraits(currentLine);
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

    private void PresentChoice3()
    {
        waitingForChoice = true;
        HideAllPortraits();
        if (dialogueBox != null) dialogueBox.SetActive(false);

        string[] options = new string[]
        {
            "Notice: Dylan answered before anyone asked",
            "Notice: \"Who it could hurt\"",
            "Say to Noah: \"Whatever it is, just give it back.\""
        };

        choiceUI.ShowChoices("CHOICE 3: WHAT DO YOU FOCUS ON?", options, OnChoice3Selected);
    }

    private void OnChoice3Selected(int index)
    {
        waitingForChoice = false;
        introCompleted = true;
        lineQueue.Clear();

        if (index == 0)
        {
            PlayerPrefs.SetInt(CLUE_DYLAN_ALIBI, 1);
            PlayerPrefs.Save();
            lineQueue.Enqueue(new DialogueLine("ADRIAN", "Dylan jumped in with an alibi before anyone even asked. His timeline won't match later.", centerSprite: "adrian_neutral"));
        }
        else if (index == 1)
        {
            PlayerPrefs.SetInt(CLUE_DOCUMENT_STAKES, 1);
            PlayerPrefs.Save();
            lineQueue.Enqueue(new DialogueLine("ADRIAN", "\"Who it could hurt.\" Whatever is in that document involves more than Noah.", centerSprite: "adrian_tense"));
        }
        else
        {
            int heat = PlayerPrefs.GetInt(PREF_NOAH_HEAT, 0) + 1;
            PlayerPrefs.SetInt(PREF_NOAH_HEAT, heat);
            PlayerPrefs.Save();
            lineQueue.Enqueue(new DialogueLine("ADRIAN", "Whatever it is, just give it back.", leftSprite: "adrian_tense", rightSprite: "noah_angry"));
            lineQueue.Enqueue(new DialogueLine("NOAH", "Stay out of it.", leftSprite: "adrian_tense", rightSprite: "noah_angry"));
        }

        lineQueue.Enqueue(new DialogueLine("", "(Noah shoves away from the lockers and storms down the lane, Dylan trailing close behind him.)"));

        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
        ShowNextLine();
    }

    private void EnterFreeLook()
    {
        isFreeLook = true;
        hasCurrentLine = false;
        isInspectOpen = false;
        HideAllPortraits();
        if (dialogueBox != null) dialogueBox.SetActive(false);
        if (inspectActionBar != null) inspectActionBar.SetActive(false);

        if (gymLockersButton != null) gymLockersButton.gameObject.SetActive(true);
        if (gymExitLaneButton != null) gymExitLaneButton.gameObject.SetActive(true);

        bool alreadyHasCorner = DocumentCornerTaken || GameInventory.Items.Contains("Document Corner");
        if (documentCornerButton != null) documentCornerButton.gameObject.SetActive(!alreadyHasCorner);
        if (documentCornerHalo != null) documentCornerHalo.gameObject.SetActive(!alreadyHasCorner);

        if (!alreadyHasCorner && !hasSlidInObjective)
        {
            hasSlidInObjective = true;
            SlideInObjectivePrompt();
        }
        KeepHUDOnTop();
    }

    private void OnDocumentCornerClicked()
    {
        if (!CanHighlightItems()) return;
        PlayClickSound();
        OpenDocumentInspect();
    }

    private void OnGymLockersClicked()
    {
        if (!CanHighlightItems()) return;
        PlayClickSound();
        introCompleted = true;
        isFreeLook = false;
        lineQueue.Clear();
        lineQueue.Enqueue(new DialogueLine("ADRIAN", "There's a fresh dent near the middle latch where Noah slammed his fist against the metal.", centerSprite: "adrian_tense"));
        ShowNextLine();
    }

    private void OnGymExitLaneClicked()
    {
        if (!CanHighlightItems()) return;
        PlayClickSound();

        bool hasCorner = DocumentCornerTaken || GameInventory.Items.Contains("Document Corner");
        if (!hasCorner)
        {
            introCompleted = true;
            isFreeLook = false;
            lineQueue.Clear();
            lineQueue.Enqueue(new DialogueLine("ADRIAN", "We can't just walk away. Something fell.", centerSprite: "adrian_tense"));
            ShowNextLine();
            return;
        }

        if (!isTransitioning)
        {
            StartCoroutine(FinishScene3Routine());
        }
    }

    private void OpenDocumentInspect()
    {
        EnsureInspectOverlay();
        if (inspectModal == null) return;

        isFreeLook = false;
        isInspectOpen = true;
        HideAllPortraits();

        if (gymLockersButton != null) gymLockersButton.gameObject.SetActive(false);
        if (gymExitLaneButton != null) gymExitLaneButton.gameObject.SetActive(false);
        if (documentCornerButton != null) documentCornerButton.gameObject.SetActive(false);
        if (documentCornerHalo != null) documentCornerHalo.gameObject.SetActive(false);

        if (inspectItemImage != null)
        {
            inspectItemImage.sprite = LoadSprite("item_document_corner");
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

        currentInspectText = "A torn corner of printed paper with a signature line and the letters \"...ncil\".";
        ShowDialogueBoxWithText("", currentInspectText);

        if (inspectActionBar != null)
        {
            inspectActionBar.SetActive(true);
            if (dialogueBox != null)
            {
                inspectActionBar.transform.SetSiblingIndex(dialogueBox.transform.GetSiblingIndex() + 1);
            }
            else
            {
                inspectActionBar.transform.SetAsLastSibling();
            }
        }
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

        EnterFreeLook();
    }

    private void OnTakeDocumentCornerClicked()
    {
        PlayClickSound();
        DocumentCornerTaken = true;
        GameInventory.AddItem("Document Corner");

        if (documentCornerButton != null) documentCornerButton.gameObject.SetActive(false);
        if (documentCornerHalo != null) documentCornerHalo.gameObject.SetActive(false);

        if (bagMenu != null) bagMenu.RefreshBagUI();
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();

        if (objectiveCounterText != null)
        {
            objectiveCounterText.text = "1/1";
            objectiveCounterText.color = new Color(0.75f, 1f, 0.85f, 1f);
        }
        if (objectiveBodyText != null)
        {
            objectiveBodyText.text = "Document Corner added! Head down the sunlit lane beside the gym to continue.";
        }
        if (checkAnimCoroutine != null) StopCoroutine(checkAnimCoroutine);
        checkAnimCoroutine = StartCoroutine(PlayCheckAnimationRoutine());
        FadeOutObjectivePromptToRight(2.0f);

        isInspectOpen = false;
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = null;
        isTyping = false;
        if (inspectActionBar != null) inspectActionBar.SetActive(false);
        if (inspectModal != null)
        {
            if (inspectModalCg != null)
            {
                inspectModalCg.alpha = 0f;
                inspectModalCg.interactable = false;
                inspectModalCg.blocksRaycasts = false;
            }
            inspectModal.SetActive(false);
        }

        isFreeLook = false;
        introCompleted = true;
        lineQueue.Clear();
        lineQueue.Enqueue(new DialogueLine("ADRIAN", "\"...order of the ...ncil\" and part of a signature line. Noah must have dropped this when he stormed off.", centerSprite: "adrian_neutral"));
        ShowNextLine();
    }

    private void EnsureInspectOverlay()
    {
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        Transform existingModal = transform.Find("InspectModal");
        if (existingModal == null)
        {
            GameObject modalObj = new GameObject("InspectModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(CanvasGroup));
            modalObj.transform.SetParent(transform, false);
            RectTransform mr = modalObj.GetComponent<RectTransform>();
            mr.anchorMin = Vector2.zero;
            mr.anchorMax = Vector2.one;
            mr.offsetMin = Vector2.zero;
            mr.offsetMax = Vector2.zero;
            modalObj.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.60f);

            inspectModalCloseButton = modalObj.GetComponent<Button>();
            inspectModalCloseButton.transition = Selectable.Transition.None;
            inspectModalCg = modalObj.GetComponent<CanvasGroup>();
            inspectModalCg.alpha = 0f;
            inspectModalCg.interactable = false;
            inspectModalCg.blocksRaycasts = false;
            inspectModal = modalObj;

            GameObject haloObj = new GameObject("InspectHaloGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            haloObj.transform.SetParent(modalObj.transform, false);
            RectTransform haloRect = haloObj.GetComponent<RectTransform>();
            haloRect.anchorMin = new Vector2(0.24f, 0.25f);
            haloRect.anchorMax = new Vector2(0.76f, 0.99f);
            haloRect.offsetMin = Vector2.zero;
            haloRect.offsetMax = Vector2.zero;
            Image haloImg = haloObj.GetComponent<Image>();
            haloImg.sprite = LoadSprite("inspect_halo_glow");
            haloImg.preserveAspect = true;
            haloImg.color = new Color(1f, 0.99f, 0.95f, 0.95f);
            haloImg.raycastTarget = false;

            GameObject itemObj = new GameObject("InspectItemImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            itemObj.transform.SetParent(modalObj.transform, false);
            RectTransform iir = itemObj.GetComponent<RectTransform>();
            iir.anchorMin = new Vector2(0.31f, 0.305f);
            iir.anchorMax = new Vector2(0.69f, 0.965f);
            iir.offsetMin = Vector2.zero;
            iir.offsetMax = Vector2.zero;
            inspectItemImage = itemObj.GetComponent<Image>();
            inspectItemImage.preserveAspect = true;
            inspectItemImage.color = Color.white;
            inspectItemImage.raycastTarget = false;
            modalObj.SetActive(false);
        }
        else
        {
            inspectModal = existingModal.gameObject;
            inspectModalCg = existingModal.GetComponent<CanvasGroup>();
            inspectModalCloseButton = existingModal.GetComponent<Button>();
            inspectItemImage = existingModal.Find("InspectItemImage")?.GetComponent<Image>();
        }

        Transform existingBar = transform.Find("InspectActionBar");
        if (existingBar == null)
        {
            inspectActionBar = new GameObject("InspectActionBar", typeof(RectTransform));
            inspectActionBar.transform.SetParent(transform, false);
            RectTransform barRect = inspectActionBar.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0.36f, 0.305f);
            barRect.anchorMax = new Vector2(0.64f, 0.365f);
            barRect.offsetMin = Vector2.zero;
            barRect.offsetMax = Vector2.zero;

            takeActionButton = CreateActionBtn(inspectActionBar.transform, "TakeButton", "Take Item", new Vector2(0.02f, 0f), new Vector2(0.48f, 1f), font);
            dismissActionButton = CreateActionBtn(inspectActionBar.transform, "DismissButton", "Dismiss", new Vector2(0.52f, 0f), new Vector2(0.98f, 1f), font);
            inspectActionBar.SetActive(false);
        }
        else
        {
            inspectActionBar = existingBar.gameObject;
            if (takeActionButton == null) takeActionButton = existingBar.Find("TakeButton")?.GetComponent<Button>();
            if (dismissActionButton == null) dismissActionButton = existingBar.Find("DismissButton")?.GetComponent<Button>();
        }
    }

    private Button CreateActionBtn(Transform parent, string name, string label, Vector2 min, Vector2 max, TMP_FontAsset font)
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
        return btn;
    }

    private void EnsureObjectivePromptBox()
    {
        if (objectiveTickShort != null && objectivePanel != null)
        {
            if (objectiveRect != null) objectiveRect.anchoredPosition = new Vector2(610f, -18f);
            return;
        }

        if (objectivePanel != null)
        {
            Destroy(objectivePanel);
            objectivePanel = null;
        }

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        Sprite frameSprite = LoadSprite("tutorial_prompt_frame");

        GameObject boxObj = new GameObject("ObjectiveTracker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        boxObj.transform.SetParent(transform, false);

        objectivePanel = boxObj;
        objectiveRect = boxObj.GetComponent<RectTransform>();
        objectiveRect.anchorMin = new Vector2(1f, 1f);
        objectiveRect.anchorMax = new Vector2(1f, 1f);
        objectiveRect.pivot = new Vector2(1f, 1f);
        objectiveRect.anchoredPosition = new Vector2(610f, -18f);
        objectiveRect.sizeDelta = new Vector2(570f, 250f);

        Image bgImg = boxObj.GetComponent<Image>();
        if (frameSprite != null)
        {
            bgImg.sprite = frameSprite;
            bgImg.preserveAspect = true;
            bgImg.color = Color.white;
        }
        else bgImg.color = new Color(0.58f, 0.34f, 0.40f, 0.96f);
        bgImg.raycastTarget = false;

        objectiveCg = boxObj.GetComponent<CanvasGroup>();
        objectiveCg.alpha = 0f;
        objectiveCg.interactable = false;
        objectiveCg.blocksRaycasts = false;

        objectiveTitleText = CreatePromptText(boxObj.transform, "TitleText", "ITEM GATE: Document Corner", new Vector2(0.158f, 0.650f), new Vector2(0.600f, 0.760f), font, 17, new Color(1f, 0.94f, 0.76f, 1f));
        objectiveBodyText = CreatePromptText(boxObj.transform, "BodyText", "Find what dropped under the bench by the gym wall. Hold Tab to highlight.", new Vector2(0.075f, 0.365f), new Vector2(0.895f, 0.605f), font, 17, Color.white);
        CreatePromptText(boxObj.transform, "RequiredLabel", "Required", new Vector2(0.610f, 0.242f), new Vector2(0.762f, 0.352f), font, 16, new Color(0.38f, 0.16f, 0.20f, 1f), TextAlignmentOptions.Center);
        objectiveCounterText = CreatePromptText(boxObj.transform, "TrackerText", "0/1", new Vector2(0.768f, 0.252f), new Vector2(0.855f, 0.332f), font, 15, Color.white, TextAlignmentOptions.Center);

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

    private static RectTransform CreateTickBar(Transform parent, string name, Vector2 pos, Vector2 pivot, Vector2 size)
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

    private static TextMeshProUGUI CreatePromptText(Transform parent, string name, string content, Vector2 min, Vector2 max, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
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

    private IEnumerator FinishScene3Routine()
    {
        isTransitioning = true;
        isFreeLook = false;

        if (footstepsClip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(footstepsClip, SettingsMenu.GlobalSoundVolume);
        }

        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.transform.SetAsLastSibling();
            fadeOverlay.blocksRaycasts = true;
        }

        float startVol = bgmSource != null ? bgmSource.volume : 0f;
        float elapsed = 0f;
        float dur = 1.1f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            if (fadeOverlay != null) fadeOverlay.alpha = t;
            if (bgmSource != null) bgmSource.volume = Mathf.Lerp(startVol, 0f, t);
            yield return null;
        }

        if (fadeOverlay != null) fadeOverlay.alpha = 1f;
        if (bgmSource != null)
        {
            bgmSource.volume = 0f;
            bgmSource.Stop();
        }

        if (Application.CanStreamedLevelBeLoaded(LibraryRooftopController.SCENE_NAME))
        {
            SceneManager.LoadScene(LibraryRooftopController.SCENE_NAME);
        }
        else if (Application.CanStreamedLevelBeLoaded("MenuScreen"))
        {
            SceneManager.LoadScene("MenuScreen");
        }
        else
        {
            if (fadeOverlay != null)
            {
                fadeOverlay.alpha = 0f;
                fadeOverlay.blocksRaycasts = false;
                fadeOverlay.gameObject.SetActive(false);
            }
            isTransitioning = false;
            EnterFreeLook();
        }
    }

    private void ApplyLinePortraits(DialogueLine line)
    {
        bool useCenter = !string.IsNullOrEmpty(line.centerSprite);
        if (useCenter)
        {
            SetPortraitSlot(leftPortraitImage, leftPortraitCg, "", false);
            SetPortraitSlot(rightPortraitImage, rightPortraitCg, "", false);
            SetPortraitSlot(centerPortraitImage, centerPortraitCg, line.centerSprite, true);
        }
        else
        {
            SetPortraitSlot(centerPortraitImage, centerPortraitCg, "", false);
            bool leftSpeaking = line.speaker == "ELARA" || (line.speaker == "ADRIAN" && !string.IsNullOrEmpty(line.leftSprite) && line.leftSprite.StartsWith("adrian_"));
            bool rightSpeaking = line.speaker == "NOAH" || line.speaker == "DYLAN";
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
            if (img.gameObject.activeSelf && cg.alpha > 0.01f)
            {
                StartPortraitFade(img, cg, false);
            }
            else
            {
                img.gameObject.SetActive(false);
                cg.alpha = 0f;
            }
            return;
        }

        Sprite sp = LoadSprite(resourceName);
        if (sp == null)
        {
            img.gameObject.SetActive(false);
            cg.alpha = 0f;
            return;
        }

        bool wasHidden = !img.gameObject.activeSelf || cg.alpha < 0.05f;
        img.sprite = sp;
        img.preserveAspect = true;
        img.color = isSpeaker ? Color.white : new Color(0.76f, 0.78f, 0.82f, 1f);
        img.gameObject.SetActive(true);

        if (wasHidden)
        {
            StartPortraitFade(img, cg, true);
        }
        else if (portraitFadeRoutines.ContainsKey(img) && portraitFadeRoutines[img] != null)
        {
            StopCoroutine(portraitFadeRoutines[img]);
            portraitFadeRoutines[img] = null;
            cg.alpha = 1f;
        }
        else
        {
            cg.alpha = 1f;
        }

        if (isSpeaker)
        {
            PlaySpeakPop(img);
        }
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

    private void PlayLockerSlamShake()
    {
        if (backgroundRect == null) return;
        if (screenShakeCoroutine != null) StopCoroutine(screenShakeCoroutine);
        screenShakeCoroutine = StartCoroutine(LockerShakeRoutine());
    }

    private IEnumerator LockerShakeRoutine()
    {
        Vector2 origin = Vector2.zero;
        float dur = 0.32f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float mag = (1f - Mathf.Clamp01(t / dur)) * 11f;
            backgroundRect.anchoredPosition = origin + new Vector2(Mathf.Sin(t * 70f) * mag, Mathf.Cos(t * 54f) * (mag * 0.45f));
            yield return null;
        }
        backgroundRect.anchoredPosition = origin;
        screenShakeCoroutine = null;
    }

    private void UpdateTabHighlight()
    {
        bool holdTab = IsTabHeld() && CanHighlightItems();
        if (holdTab == tabHighlightActive) return;
        tabHighlightActive = holdTab;

        ApplyHotspotHighlight(documentCornerButton, holdTab);
        ApplyHotspotHighlight(gymLockersButton, holdTab);
    }

    private void ApplyHotspotHighlight(Button btn, bool active)
    {
        if (btn == null || !btn.gameObject.activeInHierarchy) return;
        InteractableItemHighlight hl = btn.GetComponent<InteractableItemHighlight>();
        if (hl != null) hl.SetHighlight(active);
    }

    private void UpdateDocumentHaloPulse()
    {
        if (documentCornerHalo == null || !documentCornerHalo.gameObject.activeSelf) return;
        float pulse = 0.55f + 0.35f * Mathf.Sin(Time.time * 3.2f);
        documentCornerHalo.color = new Color(1f, 0.88f, 0.38f, CanHighlightItems() ? pulse : 0.25f);
        float s = 0.94f + 0.10f * Mathf.Sin(Time.time * 3.2f);
        documentCornerHalo.rectTransform.localScale = new Vector3(s, s, 1f);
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
        inspectFadeCoroutine = null;
    }

    private Sprite LoadSprite(string resourceName)
    {
        if (string.IsNullOrEmpty(resourceName)) return null;
        if (spriteCache.TryGetValue(resourceName, out Sprite cached) && cached != null) return cached;
        Texture2D tex = Resources.Load<Texture2D>(resourceName);
        Sprite sp = Resources.Load<Sprite>(resourceName);
        if (sp == null || (tex != null && sp.rect.width < tex.width * 0.65f))
        {
            if (tex != null)
            {
                sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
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
                n.Contains("TakeButton") || n.Contains("DismissButton"))
            {
                return true;
            }
        }
        return false;
    }
}
