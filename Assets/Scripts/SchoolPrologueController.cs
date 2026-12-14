using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SchoolPrologueController : MonoBehaviour
{
    public static bool VisitedPrologue = false;
    public static bool HasCollectedBlueFlowerStatic = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPrologueStatics()
    {
        VisitedPrologue = false;
        HasCollectedBlueFlowerStatic = false;
    }

    [Header("UI References")]
    [SerializeField] private GameObject speakerPlateObject;
    [SerializeField] private TextMeshProUGUI speakerNameText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private TextMeshProUGUI chapterBadgeText;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button settingsIconButton;
    [SerializeField] private Button backToMenuButton;
    [SerializeField] private GameObject dialoguePanel;

    [Header("Popups & Menus")]
    [SerializeField] private SettingsMenu settingsMenu;
    [SerializeField] private SaveArchiveMenu saveArchiveMenu;

    [Header("Interactive Items")]
    [SerializeField] private Button memorialPosterButton;
    [SerializeField] private Button noticeBoardButton;
    [SerializeField] private Button tarpLanternsButton;
    [SerializeField] private CanvasGroup memorialInspectCanvasGroup;
    [SerializeField] private Button closeInspectButton;

    [Header("Audio")]
    [SerializeField] private AudioSource schoolBgmSource;
    [SerializeField] private AudioClip schoolBgmClip;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip textBeepClip;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip hoverClip;

    [Header("Typewriter Settings")]
    [SerializeField] private float typingSpeed = 0.035f;

    private readonly string[] scriptLines = new string[]
    {
        "A year. Long enough for the rain to peel the posters off the fence.",
        "The file says the case was closed for \"insufficient evidence.\" Nobody who knew her believed that.",
        "Then, last week, one message from Adrian Vale: \"If you want to know what happened, come to the old greenhouse on the 14th. Bring a blue flower. I'll tell you everything.\"",
        "A year of silence. Why now?"
    };

    private readonly string[] speakerNames = new string[]
    {
        "YOU",
        "YOU",
        "YOU",
        "YOU"
    };

    private int currentLineIndex = 0;
    private bool isTyping = false;
    private Coroutine typingCoroutine;
    private bool isInspectingMemorial = false;
    private Coroutine inspectFadeCoroutine;
    private bool isFreeView = false;
    private Coroutine dialogueFadeCoroutine;

    // Blue flower item (inside Memorial Poster inspection) & Item Tutorial 1 prompt
    private Button blueFlowerInspectButton;
    private Image blueFlowerGoldGlow;
    private GameObject flowerChoiceBar;
    private bool isPendingFlowerChoice = false;
    private bool hasCollectedBlueFlower = false;
    private bool hasShownFlowerTutorial = false;
    private bool isInspectingMemorialPoster = false;
    private RectTransform tutorialPromptRect;
    private CanvasGroup tutorialPromptCg;
    private TextMeshProUGUI tutorialTitleText;
    private TextMeshProUGUI tutorialBodyText;
    private TextMeshProUGUI tutorialTrackerText;
    private RectTransform tutorialCheckBadge;
    private RectTransform tutorialTickShort;
    private RectTransform tutorialTickLong;
    private Coroutine tutorialAnimCoroutine;
    private Coroutine checkAnimCoroutine;
    private Coroutine swapImageCoroutine;
    private int activeTutorialStep = 0; // 0 = none, 1 = Take, 2 = Bag
    private bool hasCompletedBagTutorial = false;

    // Bag icon & 8-slot inventory modal
    private Button bagIconButton;
    private TextMeshProUGUI bagBadgeText;
    private GameObject bagPanel;
    private CanvasGroup bagPanelCg;
    private RectTransform bagWindowRect;
    private Coroutine bagAnimCoroutine;
    private Coroutine slotSelectAnimCoroutine;
    private readonly Image[] bagSlotIcons = new Image[8];
    private readonly TextMeshProUGUI[] bagSlotNames = new TextMeshProUGUI[8];
    private readonly Image[] bagSlotSelectedBorders = new Image[8];
    private int selectedBagSlot = -1;
    private TextMeshProUGUI bagExamineTitle;
    private TextMeshProUGUI bagExamineDesc;
    private Button bagExamineButton;
    private bool isExaminingBagItem = false;
    private bool isTransitioningToGrounds = false;
    private readonly System.Collections.Generic.List<string> bagItems = new System.Collections.Generic.List<string>();
    private NotebookMenu notebookMenu;

    private const string BLUE_FLOWER_PICKUP_DIALOGUE = "Adrian said to bring one. It's already here, as if someone expected me";

    public int CurrentLineIndex => currentLineIndex;
    public string CurrentSaveChapterName => "Chapter I — The Long Walk In";

    private void Awake()
    {
        VisitedPrologue = true;
        HasCollectedBlueFlowerStatic = false;
        GameInventory.Clear();
        GreenhouseController.ResetState();
        GreenhouseInteriorController.ResetChapter1Flags();
        ClassroomController.ResetState();
        FestivalCourtyardController.ResetScene2Flags();
        BehindGymController.ResetScene3Flags();
        LibraryRooftopController.ResetScene4Flags();
        CleanupUnwantedElements();
        EnsureSceneSprites();
        EnsureMemorialPosterUI();
        EnsureSchoolBGM();
    }

    private void CleanupUnwantedElements()
    {
        // 1. Remove any legacy "Button" Text objects created by DefaultControls.CreateButton
        Text[] legacyTexts = GetComponentsInChildren<Text>(true);
        foreach (Text t in legacyTexts)
        {
            if (t != null && (t.text == "Button" || t.gameObject.name.Contains("Text (Legacy)") || t.gameObject.name == "Text"))
            {
                Destroy(t.gameObject);
            }
        }

        // 2. Remove HeaderBadge ("PROLOGUE — FIRST DAY OF SCHOOL")
        if (chapterBadgeText != null)
        {
            Destroy(chapterBadgeText.gameObject);
            chapterBadgeText = null;
        }
        Transform badgeTf = transform.Find("HeaderBadge");
        if (badgeTf != null)
        {
            Destroy(badgeTf.gameObject);
        }
    }

    private void EnsureSchoolBGM()
    {
        if (schoolBgmClip == null)
        {
            schoolBgmClip = Resources.Load<AudioClip>("darkmelody");
        }

        if (schoolBgmSource == null)
        {
            GameObject bgmObj = GameObject.Find("BGM");
            if (bgmObj == null)
            {
                bgmObj = new GameObject("BGM", typeof(AudioSource));
            }
            schoolBgmSource = bgmObj.GetComponent<AudioSource>();
            if (schoolBgmSource == null)
            {
                schoolBgmSource = bgmObj.AddComponent<AudioSource>();
            }
        }

        if (schoolBgmSource != null)
        {
            schoolBgmSource.spatialBlend = 0f;
            schoolBgmSource.loop = true;
            schoolBgmSource.playOnAwake = true;
            schoolBgmSource.volume = PlayerPrefs.GetFloat("BGM_Volume", 0.8f);

            if (schoolBgmClip != null && schoolBgmSource.clip != schoolBgmClip)
            {
                schoolBgmSource.Stop();
                schoolBgmSource.clip = schoolBgmClip;
            }

            if (schoolBgmSource.clip != null && !schoolBgmSource.isPlaying)
            {
                schoolBgmSource.Play();
            }
        }
    }

    private static Sprite LoadResourceSprite(string resourceName)
    {
        Sprite s = Resources.Load<Sprite>(resourceName);
        if (s != null) return s;

        Sprite[] all = Resources.LoadAll<Sprite>(resourceName);
        if (all != null && all.Length > 0) return all[0];

        Texture2D tex = Resources.Load<Texture2D>(resourceName);
        if (tex != null)
        {
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
        return null;
    }

    private void EnsureSceneSprites()
    {
        Transform bgTf = transform.Find("CherryBlossomBackground");
        if (bgTf != null)
        {
            Image bgImg = bgTf.GetComponent<Image>();
            if (bgImg != null && bgImg.sprite == null)
            {
                bgImg.sprite = LoadResourceSprite("cherry_blossom_school");
                bgImg.color = Color.white;
            }
        }

        if (dialoguePanel != null)
        {
            Image boxImg = dialoguePanel.GetComponent<Image>();
            if (boxImg != null && boxImg.sprite == null)
            {
                Sprite s = LoadResourceSprite("vn_dialogue_box");
                if (s != null)
                {
                    boxImg.sprite = s;
                    boxImg.color = Color.white;
                }
            }
        }

        if (speakerPlateObject != null)
        {
            Image plateImg = speakerPlateObject.GetComponent<Image>();
            if (plateImg != null && plateImg.sprite == null)
            {
                Sprite s = LoadResourceSprite("vn_speaker_plate");
                if (s != null)
                {
                    plateImg.sprite = s;
                    plateImg.color = Color.white;
                }
            }
        }

        if (settingsIconButton != null)
        {
            Image iconImg = settingsIconButton.GetComponent<Image>();
            if (iconImg != null && iconImg.sprite == null)
            {
                Sprite s = LoadResourceSprite("settings_gear_icon");
                if (s != null)
                {
                    iconImg.sprite = s;
                    iconImg.color = Color.white;
                }
            }
        }

        // Ensure dialogue box text uses the easy-to-read default TMP font and spans the full width of the box
        if (dialogueText != null)
        {
            TMP_FontAsset defaultFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (defaultFont != null && dialogueText.font != defaultFont)
            {
                dialogueText.font = defaultFont;
            }
            dialogueText.textWrappingMode = TextWrappingModes.Normal;
            dialogueText.margin = Vector4.zero;

            RectTransform diaRect = dialogueText.GetComponent<RectTransform>();
            if (diaRect != null)
            {
                diaRect.anchorMin = new Vector2(0.035f, 0.14f);
                diaRect.anchorMax = new Vector2(0.965f, 0.74f);
                diaRect.offsetMin = Vector2.zero;
                diaRect.offsetMax = Vector2.zero;
            }
        }
    }

    private const string MEMORIAL_INSPECT_DIALOGUE =
        "\"Elara Veyne. 18. Forever the brightest person in every room.\" Someone has drawn a small blue flower in the corner, in pen.";

    private const string NOTICE_BOARD_INSPECT_DIALOGUE =
        "A rain-stained flyer for last year's winter festival is still pinned there. Most of the program has run in the weather, and only the words \"Lantern Walk\" can still be read.";

    private const string TARP_LANTERNS_INSPECT_DIALOGUE =
        "Festival lanterns still sit under a tarp, a year later. Nobody had the heart to throw them out.";

    private string currentInspectionLine = "";
    private float inspectDialogueFinishedTime = -1f;

    private static readonly Color INSPECT_BACKDROP_COLOR = new Color(0.02f, 0.04f, 0.08f, 0.60f);

    public void PlayHoverSound()
    {
        if (hoverClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(hoverClip, SettingsMenu.GlobalSoundVolume * 0.7f);
        }
    }

    public bool IsInspectOrPopupOpen()
    {
        if (isInspectingMemorial) return true;
        if (bagPanel != null && bagPanel.activeSelf) return true;
        if (notebookMenu != null && notebookMenu.IsOpen) return true;
        if (saveArchiveMenu != null && saveArchiveMenu.IsOpen) return true;
        if (settingsMenu != null && settingsMenu.gameObject.activeInHierarchy)
        {
            CanvasGroup cg = settingsMenu.GetComponent<CanvasGroup>();
            if (cg == null || cg.alpha > 0.05f) return true;
        }
        return false;
    }

    public bool CanHighlightItems()
    {
        if (!isFreeView) return false;
        if (isInspectingMemorial) return false;
        if (isTyping) return false;
        if (dialoguePanel != null && dialoguePanel.activeSelf) return false;
        if (IsPopupOpen()) return false;
        return true;
    }

    public bool CanInteractWithWorldItems()
    {
        if (!isFreeView) return false;
        if (isInspectingMemorial) return false;
        if (isTyping) return false;
        if (dialoguePanel != null && dialoguePanel.activeSelf) return false;
        if (IsPopupOpen()) return false;
        return true;
    }

    private void EnsureMemorialPosterUI()
    {
        Sprite memorialSprite = LoadResourceSprite("memorial_poster");
        Sprite noticeBoardSprite = LoadResourceSprite("notice_board");
        Sprite noticeBoardWorldSprite = LoadResourceSprite("notice_board_world");
        if (noticeBoardWorldSprite == null) noticeBoardWorldSprite = noticeBoardSprite;
        Sprite tarpLanternsSprite = LoadResourceSprite("tarp_lanterns");
        Sprite haloSprite = LoadResourceSprite("inspect_halo_glow");

        // 1. World-space clickable Memorial Poster beside the right side of the gate
        if (memorialPosterButton == null)
        {
            Transform existingPosterTf = transform.Find("MemorialPosterObject");
            if (existingPosterTf != null)
            {
                memorialPosterButton = existingPosterTf.GetComponent<Button>();
            }
        }

        if (memorialPosterButton == null)
        {
            GameObject posterObj = new GameObject("MemorialPosterObject", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(InteractableItemHighlight));
            posterObj.transform.SetParent(transform, false);

            // Place above AdvanceTrigger but behind DialogueBox & popups
            Transform advTf = transform.Find("AdvanceTrigger");
            if (advTf != null)
            {
                posterObj.transform.SetSiblingIndex(advTf.GetSiblingIndex() + 1);
            }

            RectTransform posterRect = posterObj.GetComponent<RectTransform>();
            posterRect.anchorMin = new Vector2(0.708f, 0.242f);
            posterRect.anchorMax = new Vector2(0.837f, 0.471f);
            posterRect.offsetMin = Vector2.zero;
            posterRect.offsetMax = Vector2.zero;

            Image posterImg = posterObj.GetComponent<Image>();
            posterImg.sprite = memorialSprite;
            posterImg.type = Image.Type.Simple;
            posterImg.preserveAspect = true;
            posterImg.color = Color.white;
            posterImg.raycastTarget = true;

            memorialPosterButton = posterObj.GetComponent<Button>();
            memorialPosterButton.targetGraphic = posterImg;
            ColorBlock cb = memorialPosterButton.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = Color.white;
            cb.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = Color.white;
            memorialPosterButton.colors = cb;

            InteractableItemHighlight hl = posterObj.GetComponent<InteractableItemHighlight>();
            if (hl != null) hl.EnsureOverlay();
        }
        else
        {
            Image posterImg = memorialPosterButton.GetComponent<Image>();
            if (posterImg != null)
            {
                if (memorialSprite != null) posterImg.sprite = memorialSprite;
                posterImg.preserveAspect = true;
                posterImg.color = Color.white;
                posterImg.raycastTarget = true;
            }

            InteractableItemHighlight hl = memorialPosterButton.GetComponent<InteractableItemHighlight>();
            if (hl == null) hl = memorialPosterButton.gameObject.AddComponent<InteractableItemHighlight>();
            hl.EnsureOverlay();
        }

        if (memorialPosterButton != null)
        {
            memorialPosterButton.onClick.RemoveAllListeners();
            memorialPosterButton.onClick.AddListener(OnMemorialPosterClicked);
        }

        // 1b. World-space clickable Notice Board on the left side of the gate
        if (noticeBoardButton == null)
        {
            Transform existingBoardTf = transform.Find("NoticeBoardObject");
            if (existingBoardTf != null)
            {
                noticeBoardButton = existingBoardTf.GetComponent<Button>();
            }
        }

        if (noticeBoardButton == null)
        {
            GameObject boardObj = new GameObject("NoticeBoardObject", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(InteractableItemHighlight));
            boardObj.transform.SetParent(transform, false);

            // Place right next to MemorialPosterObject (above AdvanceTrigger, behind MemorialInspectModal & DialogueBox)
            if (memorialPosterButton != null)
            {
                boardObj.transform.SetSiblingIndex(memorialPosterButton.transform.GetSiblingIndex() + 1);
            }
            else
            {
                Transform advTf = transform.Find("AdvanceTrigger");
                if (advTf != null)
                {
                    boardObj.transform.SetSiblingIndex(advTf.GetSiblingIndex() + 1);
                }
            }

            RectTransform boardRect = boardObj.GetComponent<RectTransform>();
            boardRect.anchorMin = new Vector2(0.5342f, 0.3503f);
            boardRect.anchorMax = new Vector2(0.5908f, 0.4635f);
            boardRect.offsetMin = Vector2.zero;
            boardRect.offsetMax = Vector2.zero;

            Image boardImg = boardObj.GetComponent<Image>();
            boardImg.sprite = noticeBoardWorldSprite;
            boardImg.type = Image.Type.Simple;
            boardImg.preserveAspect = false;
            boardImg.color = Color.white;
            boardImg.raycastTarget = true;

            noticeBoardButton = boardObj.GetComponent<Button>();
            noticeBoardButton.targetGraphic = boardImg;
            ColorBlock ncb = noticeBoardButton.colors;
            ncb.normalColor = Color.white;
            ncb.highlightedColor = Color.white;
            ncb.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            ncb.selectedColor = Color.white;
            ncb.disabledColor = Color.white;
            noticeBoardButton.colors = ncb;

            InteractableItemHighlight hl = boardObj.GetComponent<InteractableItemHighlight>();
            if (hl != null) hl.EnsureOverlay();
        }
        else
        {
            RectTransform boardRect = noticeBoardButton.GetComponent<RectTransform>();
            if (boardRect != null)
            {
                boardRect.anchorMin = new Vector2(0.5342f, 0.3503f);
                boardRect.anchorMax = new Vector2(0.5908f, 0.4635f);
                boardRect.offsetMin = Vector2.zero;
                boardRect.offsetMax = Vector2.zero;
            }

            Image boardImg = noticeBoardButton.GetComponent<Image>();
            if (boardImg != null && noticeBoardWorldSprite != null)
            {
                boardImg.sprite = noticeBoardWorldSprite;
                boardImg.preserveAspect = false;
                boardImg.color = Color.white;
            }

            InteractableItemHighlight hl = noticeBoardButton.GetComponent<InteractableItemHighlight>();
            if (hl == null) hl = noticeBoardButton.gameObject.AddComponent<InteractableItemHighlight>();
            hl.EnsureOverlay();
        }

        if (noticeBoardButton != null)
        {
            noticeBoardButton.onClick.RemoveAllListeners();
            noticeBoardButton.onClick.AddListener(OnNoticeBoardClicked);
        }

        // 1c. World-space clickable Tarp Lanterns on the roadside in front of the retaining wall on the left
        if (tarpLanternsButton == null)
        {
            Transform existingTarpTf = transform.Find("TarpLanternsObject");
            if (existingTarpTf != null)
            {
                tarpLanternsButton = existingTarpTf.GetComponent<Button>();
            }
        }

        if (tarpLanternsButton == null)
        {
            GameObject tarpObj = new GameObject("TarpLanternsObject", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(InteractableItemHighlight));
            tarpObj.transform.SetParent(transform, false);

            if (noticeBoardButton != null)
            {
                tarpObj.transform.SetSiblingIndex(noticeBoardButton.transform.GetSiblingIndex() + 1);
            }
            else if (memorialPosterButton != null)
            {
                tarpObj.transform.SetSiblingIndex(memorialPosterButton.transform.GetSiblingIndex() + 1);
            }
            else
            {
                Transform advTf = transform.Find("AdvanceTrigger");
                if (advTf != null)
                {
                    tarpObj.transform.SetSiblingIndex(advTf.GetSiblingIndex() + 1);
                }
            }

            RectTransform tarpRect = tarpObj.GetComponent<RectTransform>();
            tarpRect.anchorMin = new Vector2(0.451f, 0.237f);
            tarpRect.anchorMax = new Vector2(0.573f, 0.405f);
            tarpRect.offsetMin = new Vector2(-27f, -44.7f);
            tarpRect.offsetMax = new Vector2(-27f, -44.7f);

            Image tarpImg = tarpObj.GetComponent<Image>();
            tarpImg.sprite = tarpLanternsSprite;
            tarpImg.type = Image.Type.Simple;
            tarpImg.preserveAspect = true;
            tarpImg.color = Color.white;
            tarpImg.raycastTarget = true;

            tarpLanternsButton = tarpObj.GetComponent<Button>();
            tarpLanternsButton.targetGraphic = tarpImg;
            ColorBlock tcb = tarpLanternsButton.colors;
            tcb.normalColor = Color.white;
            tcb.highlightedColor = Color.white;
            tcb.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            tcb.selectedColor = Color.white;
            tcb.disabledColor = Color.white;
            tarpLanternsButton.colors = tcb;

            InteractableItemHighlight hl = tarpObj.GetComponent<InteractableItemHighlight>();
            if (hl != null) hl.EnsureOverlay();
        }
        else
        {
            RectTransform tarpRect = tarpLanternsButton.GetComponent<RectTransform>();
            if (tarpRect != null)
            {
                tarpRect.anchorMin = new Vector2(0.451f, 0.237f);
                tarpRect.anchorMax = new Vector2(0.573f, 0.405f);
                tarpRect.offsetMin = new Vector2(-27f, -44.7f);
            tarpRect.offsetMax = new Vector2(-27f, -44.7f);
            }

            Image tarpImg = tarpLanternsButton.GetComponent<Image>();
            if (tarpImg != null)
            {
                if (tarpLanternsSprite != null) tarpImg.sprite = tarpLanternsSprite;
                tarpImg.preserveAspect = true;
                tarpImg.color = Color.white;
                tarpImg.raycastTarget = true;
            }

            InteractableItemHighlight hl = tarpLanternsButton.GetComponent<InteractableItemHighlight>();
            if (hl == null) hl = tarpLanternsButton.gameObject.AddComponent<InteractableItemHighlight>();
            hl.EnsureOverlay();
        }

        if (tarpLanternsButton != null)
        {
            tarpLanternsButton.onClick.RemoveAllListeners();
            tarpLanternsButton.onClick.AddListener(OnTarpLanternsClicked);
        }

        // 2. Center Inspection Modal when the player interacts with an item
        if (memorialInspectCanvasGroup == null)
        {
            Transform existingModalTf = transform.Find("MemorialInspectModal");
            if (existingModalTf != null)
            {
                memorialInspectCanvasGroup = existingModalTf.GetComponent<CanvasGroup>();
                closeInspectButton = existingModalTf.GetComponent<Button>();
            }
        }

        if (memorialInspectCanvasGroup == null)
        {
            GameObject modalObj = new GameObject("MemorialInspectModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(CanvasGroup));
            modalObj.transform.SetParent(transform, false);

            // Place BEFORE DialogueBox so the background fades while DialogueBox remains unblocked on top
            if (dialoguePanel != null)
            {
                modalObj.transform.SetSiblingIndex(dialoguePanel.transform.GetSiblingIndex());
            }

            RectTransform modalRect = modalObj.GetComponent<RectTransform>();
            modalRect.anchorMin = Vector2.zero;
            modalRect.anchorMax = Vector2.one;
            modalRect.offsetMin = Vector2.zero;
            modalRect.offsetMax = Vector2.zero;

            // Faded backdrop so the background dims slightly and the player can focus on the inspected item
            Image backdropImg = modalObj.GetComponent<Image>();
            backdropImg.color = INSPECT_BACKDROP_COLOR;
            backdropImg.raycastTarget = true;

            closeInspectButton = modalObj.GetComponent<Button>();
            closeInspectButton.transition = Selectable.Transition.None;

            memorialInspectCanvasGroup = modalObj.GetComponent<CanvasGroup>();
            memorialInspectCanvasGroup.alpha = 0f;
            memorialInspectCanvasGroup.interactable = false;
            memorialInspectCanvasGroup.blocksRaycasts = false;

            // Soft radial light glow behind the centered item (matching reference image)
            if (haloSprite != null)
            {
                GameObject haloObj = new GameObject("InspectHaloGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                haloObj.transform.SetParent(modalObj.transform, false);
                RectTransform haloRect = haloObj.GetComponent<RectTransform>();
                haloRect.anchorMin = new Vector2(0.24f, 0.25f);
                haloRect.anchorMax = new Vector2(0.76f, 0.99f);
                haloRect.offsetMin = Vector2.zero;
                haloRect.offsetMax = Vector2.zero;

                Image haloImg = haloObj.GetComponent<Image>();
                haloImg.sprite = haloSprite;
                haloImg.preserveAspect = true;
                haloImg.color = new Color(1f, 0.98f, 0.96f, 0.88f);
                haloImg.raycastTarget = false;
            }

            // Centered enlarged Item Preview in the middle above DialogueBox (y: 0.305 to 0.965)
            GameObject centerImgObj = new GameObject("MemorialInspectImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            centerImgObj.transform.SetParent(modalObj.transform, false);
            RectTransform centerRect = centerImgObj.GetComponent<RectTransform>();
            centerRect.anchorMin = new Vector2(0.31f, 0.305f);
            centerRect.anchorMax = new Vector2(0.69f, 0.965f);
            centerRect.offsetMin = Vector2.zero;
            centerRect.offsetMax = Vector2.zero;

            Image centerImg = centerImgObj.GetComponent<Image>();
            centerImg.sprite = memorialSprite;
            centerImg.type = Image.Type.Simple;
            centerImg.preserveAspect = true;
            centerImg.color = Color.white;
            centerImg.raycastTarget = false;

            modalObj.SetActive(false);
        }
        else
        {
            // Ensure existing modal stays behind DialogueBox and uses the updated faded backdrop & layout
            if (dialoguePanel != null && memorialInspectCanvasGroup.transform.GetSiblingIndex() > dialoguePanel.transform.GetSiblingIndex())
            {
                memorialInspectCanvasGroup.transform.SetSiblingIndex(dialoguePanel.transform.GetSiblingIndex());
            }

            Image backdropImg = memorialInspectCanvasGroup.GetComponent<Image>();
            if (backdropImg != null)
            {
                backdropImg.color = INSPECT_BACKDROP_COLOR;
            }

            Transform oldHintTf = memorialInspectCanvasGroup.transform.Find("InspectHintText");
            if (oldHintTf != null)
            {
                Destroy(oldHintTf.gameObject);
            }

            Transform centerImgTf = memorialInspectCanvasGroup.transform.Find("MemorialInspectImage");
            if (centerImgTf != null)
            {
                RectTransform centerRect = centerImgTf.GetComponent<RectTransform>();
                if (centerRect != null)
                {
                    centerRect.anchorMin = new Vector2(0.31f, 0.305f);
                    centerRect.anchorMax = new Vector2(0.69f, 0.965f);
                    centerRect.offsetMin = Vector2.zero;
                    centerRect.offsetMax = Vector2.zero;
                }
            }
        }

        if (closeInspectButton != null)
        {
            closeInspectButton.onClick.RemoveAllListeners();
            closeInspectButton.onClick.AddListener(CloseMemorialInspect);
        }

        EnsureBlueFlowerInspectSpot();
        EnsureTutorialPromptBox();
        EnsureBagUI();
    }

    private void EnsureBlueFlowerInspectSpot()
    {
        if (memorialInspectCanvasGroup == null) return;

        Transform existing = memorialInspectCanvasGroup.transform.Find("BlueFlowerInspectSpot");
        if (existing != null)
        {
            RectTransform er = existing.GetComponent<RectTransform>();
            if (er != null)
            {
                er.anchorMin = new Vector2(0.362f, 0.312f);
                er.anchorMax = new Vector2(0.412f, 0.372f);
                er.offsetMin = new Vector2(148f, 40f);
                er.offsetMax = new Vector2(148f, 40f);
            }
            blueFlowerInspectButton = existing.GetComponent<Button>();
            Transform glowTf = existing.Find("GoldGlow");
            if (glowTf != null) blueFlowerGoldGlow = glowTf.GetComponent<Image>();
            if (blueFlowerInspectButton != null)
            {
                blueFlowerInspectButton.onClick.RemoveAllListeners();
                blueFlowerInspectButton.onClick.AddListener(OnBlueFlowerClicked);
            }
            return;
        }

        Sprite flowerSprite = LoadResourceSprite("blue_flower_item");
        Sprite haloSprite = LoadResourceSprite("inspect_halo_glow");

        GameObject flowerObj = new GameObject("BlueFlowerInspectSpot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        flowerObj.transform.SetParent(memorialInspectCanvasGroup.transform, false);
        flowerObj.transform.SetAsLastSibling();

        // Positioned to match Inspector offsets (Left 148, Top -40, Right -148, Bottom 40)
        RectTransform fr = flowerObj.GetComponent<RectTransform>();
        fr.anchorMin = new Vector2(0.362f, 0.312f);
        fr.anchorMax = new Vector2(0.412f, 0.372f);
        fr.offsetMin = new Vector2(148f, 40f);
        fr.offsetMax = new Vector2(148f, 40f);

        // Gold glow behind the blue flower
        GameObject glowObj = new GameObject("GoldGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        glowObj.transform.SetParent(flowerObj.transform, false);
        RectTransform gr = glowObj.GetComponent<RectTransform>();
        gr.anchorMin = new Vector2(-0.35f, -0.35f);
        gr.anchorMax = new Vector2(1.35f, 1.35f);
        gr.offsetMin = Vector2.zero;
        gr.offsetMax = Vector2.zero;

        blueFlowerGoldGlow = glowObj.GetComponent<Image>();
        blueFlowerGoldGlow.sprite = haloSprite;
        blueFlowerGoldGlow.preserveAspect = true;
        blueFlowerGoldGlow.color = new Color(1f, 0.85f, 0.30f, 0.85f);
        blueFlowerGoldGlow.raycastTarget = false;

        Image fImg = flowerObj.GetComponent<Image>();
        fImg.sprite = flowerSprite;
        fImg.type = Image.Type.Simple;
        fImg.preserveAspect = true;
        fImg.color = Color.white;
        fImg.raycastTarget = true;

        blueFlowerInspectButton = flowerObj.GetComponent<Button>();
        blueFlowerInspectButton.targetGraphic = fImg;
        ColorBlock cb = blueFlowerInspectButton.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.18f, 1.18f, 1.25f, 1f);
        cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        blueFlowerInspectButton.colors = cb;
        blueFlowerInspectButton.onClick.AddListener(OnBlueFlowerClicked);

        flowerObj.SetActive(false);

        EnsureFlowerChoiceBar();
    }

    private void EnsureFlowerChoiceBar()
    {
        if (memorialInspectCanvasGroup == null) return;
        Transform existing = memorialInspectCanvasGroup.transform.Find("FlowerChoiceBar");
        if (existing != null)
        {
            flowerChoiceBar = existing.gameObject;
            return;
        }

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        flowerChoiceBar = new GameObject("FlowerChoiceBar", typeof(RectTransform));
        flowerChoiceBar.transform.SetParent(memorialInspectCanvasGroup.transform, false);
        flowerChoiceBar.transform.SetAsLastSibling();

        RectTransform barRect = flowerChoiceBar.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0.36f, 0.308f);
        barRect.anchorMax = new Vector2(0.64f, 0.368f);
        barRect.offsetMin = Vector2.zero;
        barRect.offsetMax = Vector2.zero;

        Button MakeChoiceBtn(string name, string label, Vector2 aMin, Vector2 aMax, Color bgCol, Color outlineCol)
        {
            GameObject bObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
            bObj.transform.SetParent(flowerChoiceBar.transform, false);
            RectTransform br = bObj.GetComponent<RectTransform>();
            br.anchorMin = aMin;
            br.anchorMax = aMax;
            br.offsetMin = Vector2.zero;
            br.offsetMax = Vector2.zero;

            bObj.GetComponent<Image>().color = bgCol;
            Outline ol = bObj.GetComponent<Outline>();
            ol.effectColor = outlineCol;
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
            cb.highlightedColor = new Color(1.18f, 1.18f, 1.22f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.85f, 1f);
            btn.colors = cb;
            return btn;
        }

        Button takeBtn = MakeChoiceBtn(
            "TakeButton",
            "Take",
            new Vector2(0.02f, 0f),
            new Vector2(0.47f, 1f),
            new Color(0.76f, 0.34f, 0.44f, 0.96f),
            new Color(0.96f, 0.84f, 0.54f, 0.95f));
        takeBtn.onClick.AddListener(OnTakeFlowerClicked);

        Button dismissBtn = MakeChoiceBtn(
            "DismissButton",
            "Dismiss",
            new Vector2(0.53f, 0f),
            new Vector2(0.98f, 1f),
            new Color(0.26f, 0.16f, 0.22f, 0.94f),
            new Color(0.82f, 0.68f, 0.46f, 0.85f));
        dismissBtn.onClick.AddListener(OnDismissFlowerClicked);

        flowerChoiceBar.SetActive(false);
    }

    private void EnsureTutorialPromptBox()
    {
        Transform existing = transform.Find("ItemTutorialPrompt");
        if (existing != null)
        {
            tutorialPromptRect = existing.GetComponent<RectTransform>();
            tutorialPromptCg = existing.GetComponent<CanvasGroup>();
            Transform titleTf = existing.Find("TitleText");
            if (titleTf != null) tutorialTitleText = titleTf.GetComponent<TextMeshProUGUI>();
            Transform bodyTf = existing.Find("BodyText");
            if (bodyTf != null) tutorialBodyText = bodyTf.GetComponent<TextMeshProUGUI>();
            Transform countPillTf = existing.Find("CountPill");
            if (countPillTf != null)
            {
                Transform trackerTf = countPillTf.Find("TrackerText");
                if (trackerTf != null) tutorialTrackerText = trackerTf.GetComponent<TextMeshProUGUI>();
            }
            return;
        }

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        Sprite frameSprite = LoadResourceSprite("tutorial_prompt_frame");

        GameObject boxObj = new GameObject("ItemTutorialPrompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        boxObj.transform.SetParent(transform, false);
        if (memorialInspectCanvasGroup != null)
        {
            boxObj.transform.SetSiblingIndex(memorialInspectCanvasGroup.transform.GetSiblingIndex() + 1);
        }

        tutorialPromptRect = boxObj.GetComponent<RectTransform>();
        tutorialPromptRect.anchorMin = new Vector2(1f, 1f);
        tutorialPromptRect.anchorMax = new Vector2(1f, 1f);
        tutorialPromptRect.pivot = new Vector2(1f, 1f);
        tutorialPromptRect.anchoredPosition = new Vector2(610f, -18f);
        tutorialPromptRect.sizeDelta = new Vector2(570f, 250f);

        Image bgImg = boxObj.GetComponent<Image>();
        if (frameSprite != null)
        {
            bgImg.sprite = frameSprite;
            bgImg.type = Image.Type.Simple;
            bgImg.preserveAspect = true;
            bgImg.color = Color.white;
        }
        else
        {
            bgImg.color = new Color(0.58f, 0.34f, 0.40f, 0.96f);
        }
        bgImg.raycastTarget = false;

        tutorialPromptCg = boxObj.GetComponent<CanvasGroup>();
        tutorialPromptCg.alpha = 0f;
        tutorialPromptCg.interactable = false;
        tutorialPromptCg.blocksRaycasts = false;

        // Title inside top-left pink ribbon: ITEM TUTORIAL 1: Take
        GameObject titleObj = new GameObject("TitleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        titleObj.transform.SetParent(boxObj.transform, false);
        RectTransform tr = titleObj.GetComponent<RectTransform>();
        tr.anchorMin = new Vector2(0.158f, 0.650f);
        tr.anchorMax = new Vector2(0.600f, 0.760f);
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;

        tutorialTitleText = titleObj.GetComponent<TextMeshProUGUI>();
        tutorialTitleText.text = "ITEM TUTORIAL 1: Take";
        if (font != null) tutorialTitleText.font = font;
        tutorialTitleText.fontSize = 18;
        tutorialTitleText.fontStyle = FontStyles.Bold;
        tutorialTitleText.alignment = TextAlignmentOptions.MidlineLeft;
        tutorialTitleText.color = new Color(1f, 0.94f, 0.76f, 1f);
        tutorialTitleText.raycastTarget = false;

        Outline titleShadow = titleObj.AddComponent<Outline>();
        titleShadow.effectColor = new Color(0.32f, 0.12f, 0.16f, 0.92f);
        titleShadow.effectDistance = new Vector2(1.2f, -1.2f);

        // Body text
        GameObject bodyObj = new GameObject("BodyText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        bodyObj.transform.SetParent(boxObj.transform, false);
        RectTransform br = bodyObj.GetComponent<RectTransform>();
        br.anchorMin = new Vector2(0.075f, 0.365f);
        br.anchorMax = new Vector2(0.895f, 0.605f);
        br.offsetMin = Vector2.zero;
        br.offsetMax = Vector2.zero;

        tutorialBodyText = bodyObj.GetComponent<TextMeshProUGUI>();
        tutorialBodyText.text = "A gold glow appears beneath the poster. Click the blue flower to take it.";
        if (font != null) tutorialBodyText.font = font;
        tutorialBodyText.fontSize = 18;
        tutorialBodyText.fontStyle = FontStyles.Bold;
        tutorialBodyText.textWrappingMode = TextWrappingModes.Normal;
        tutorialBodyText.alignment = TextAlignmentOptions.TopLeft;
        tutorialBodyText.color = Color.white;
        tutorialBodyText.raycastTarget = false;

        Outline bodyShadow = bodyObj.AddComponent<Outline>();
        bodyShadow.effectColor = new Color(0.28f, 0.12f, 0.16f, 0.95f);
        bodyShadow.effectDistance = new Vector2(1.2f, -1.2f);

        // "Required" label inside left half of bottom-right cream pill
        GameObject reqLabelObj = new GameObject("RequiredLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        reqLabelObj.transform.SetParent(boxObj.transform, false);
        RectTransform rlr = reqLabelObj.GetComponent<RectTransform>();
        rlr.anchorMin = new Vector2(0.610f, 0.242f);
        rlr.anchorMax = new Vector2(0.762f, 0.352f);
        rlr.offsetMin = Vector2.zero;
        rlr.offsetMax = Vector2.zero;

        TextMeshProUGUI reqLabelTmp = reqLabelObj.GetComponent<TextMeshProUGUI>();
        reqLabelTmp.text = "Required";
        if (font != null) reqLabelTmp.font = font;
        reqLabelTmp.fontSize = 16;
        reqLabelTmp.fontStyle = FontStyles.Bold;
        reqLabelTmp.alignment = TextAlignmentOptions.Center;
        reqLabelTmp.color = new Color(0.38f, 0.16f, 0.20f, 1f);
        reqLabelTmp.raycastTarget = false;

        // "0/1" -> "1/1" aligned directly inside the frame's baked-in inset rose pill
        GameObject countPillObj = new GameObject("CountPill", typeof(RectTransform));
        countPillObj.transform.SetParent(boxObj.transform, false);
        RectTransform cpr = countPillObj.GetComponent<RectTransform>();
        cpr.anchorMin = new Vector2(0.768f, 0.252f);
        cpr.anchorMax = new Vector2(0.855f, 0.332f);
        cpr.offsetMin = Vector2.zero;
        cpr.offsetMax = Vector2.zero;

        GameObject trackerObj = new GameObject("TrackerText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        trackerObj.transform.SetParent(countPillObj.transform, false);
        RectTransform tkr = trackerObj.GetComponent<RectTransform>();
        tkr.anchorMin = Vector2.zero;
        tkr.anchorMax = Vector2.one;
        tkr.offsetMin = Vector2.zero;
        tkr.offsetMax = Vector2.zero;

        tutorialTrackerText = trackerObj.GetComponent<TextMeshProUGUI>();
        tutorialTrackerText.text = "0/1";
        if (font != null) tutorialTrackerText.font = font;
        tutorialTrackerText.fontSize = 15;
        tutorialTrackerText.fontStyle = FontStyles.Bold;
        tutorialTrackerText.alignment = TextAlignmentOptions.Center;
        tutorialTrackerText.color = Color.white;
        tutorialTrackerText.raycastTarget = false;

        // Animated Checkmark Badge beside the Required pill
        GameObject checkObj = new GameObject("CheckBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        checkObj.transform.SetParent(boxObj.transform, false);
        tutorialCheckBadge = checkObj.GetComponent<RectTransform>();
        tutorialCheckBadge.anchorMin = new Vector2(0.900f, 0.292f);
        tutorialCheckBadge.anchorMax = new Vector2(0.900f, 0.292f);
        tutorialCheckBadge.pivot = new Vector2(0.5f, 0.5f);
        tutorialCheckBadge.anchoredPosition = Vector2.zero;
        tutorialCheckBadge.sizeDelta = new Vector2(24f, 24f);
        tutorialCheckBadge.localScale = Vector3.zero;

        checkObj.GetComponent<Image>().color = new Color(0.18f, 0.66f, 0.46f, 1f);
        Outline cOl = checkObj.GetComponent<Outline>();
        cOl.effectColor = new Color(0.96f, 0.86f, 0.56f, 0.95f);
        cOl.effectDistance = new Vector2(1.2f, -1.2f);

        GameObject tick1 = new GameObject("TickShort", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        tick1.transform.SetParent(checkObj.transform, false);
        tutorialTickShort = tick1.GetComponent<RectTransform>();
        tutorialTickShort.anchorMin = new Vector2(0.5f, 0.5f);
        tutorialTickShort.anchorMax = new Vector2(0.5f, 0.5f);
        tutorialTickShort.pivot = new Vector2(0f, 0.5f);
        tutorialTickShort.anchoredPosition = new Vector2(-6f, -1f);
        tutorialTickShort.sizeDelta = new Vector2(7f, 2.6f);
        tutorialTickShort.localRotation = Quaternion.Euler(0f, 0f, -45f);
        tutorialTickShort.localScale = new Vector3(0f, 1f, 1f);
        tick1.GetComponent<Image>().color = Color.white;

        GameObject tick2 = new GameObject("TickLong", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        tick2.transform.SetParent(checkObj.transform, false);
        tutorialTickLong = tick2.GetComponent<RectTransform>();
        tutorialTickLong.anchorMin = new Vector2(0.5f, 0.5f);
        tutorialTickLong.anchorMax = new Vector2(0.5f, 0.5f);
        tutorialTickLong.pivot = new Vector2(0f, 0.5f);
        tutorialTickLong.anchoredPosition = new Vector2(-2f, -4.5f);
        tutorialTickLong.sizeDelta = new Vector2(12f, 2.6f);
        tutorialTickLong.localRotation = Quaternion.Euler(0f, 0f, 45f);
        tutorialTickLong.localScale = new Vector3(0f, 1f, 1f);
        tick2.GetComponent<Image>().color = Color.white;

        checkObj.SetActive(false);

        boxObj.SetActive(false);
    }

    private void SlideInTutorialPrompt()
    {
        EnsureTutorialPromptBox();
        if (tutorialPromptRect == null || tutorialPromptCg == null) return;

        tutorialPromptRect.gameObject.SetActive(true);
        if (tutorialAnimCoroutine != null) StopCoroutine(tutorialAnimCoroutine);
        tutorialAnimCoroutine = StartCoroutine(AnimateTutorialPromptRoutine(600f, -24f, 0f, 1f, 0.38f, false, null));
    }

    private void FadeOutTutorialPromptToRight(float delaySeconds = 0f, System.Action onClosed = null)
    {
        if (tutorialPromptRect == null || tutorialPromptCg == null || !tutorialPromptRect.gameObject.activeSelf)
        {
            onClosed?.Invoke();
            return;
        }

        if (tutorialAnimCoroutine != null) StopCoroutine(tutorialAnimCoroutine);
        tutorialAnimCoroutine = StartCoroutine(DelayedCloseTutorialRoutine(delaySeconds, onClosed));
    }

    private IEnumerator DelayedCloseTutorialRoutine(float delay, System.Action onClosed)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        yield return AnimateTutorialPromptRoutine(tutorialPromptRect.anchoredPosition.x, 600f, tutorialPromptCg.alpha, 0f, 0.35f, true, onClosed);
    }

    private IEnumerator AnimateTutorialPromptRoutine(float fromX, float toX, float fromAlpha, float toAlpha, float duration, bool deactivateOnComplete, System.Action onComplete)
    {
        float y = -18f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = Mathf.SmoothStep(0f, 1f, t);

            if (tutorialPromptRect != null)
            {
                tutorialPromptRect.anchoredPosition = new Vector2(Mathf.Lerp(fromX, toX, smooth), y);
            }
            if (tutorialPromptCg != null)
            {
                tutorialPromptCg.alpha = Mathf.Lerp(fromAlpha, toAlpha, smooth);
            }
            yield return null;
        }

        if (tutorialPromptRect != null)
        {
            tutorialPromptRect.anchoredPosition = new Vector2(toX, y);
            if (deactivateOnComplete) tutorialPromptRect.gameObject.SetActive(false);
        }
        if (tutorialPromptCg != null)
        {
            tutorialPromptCg.alpha = toAlpha;
        }
        tutorialAnimCoroutine = null;
        onComplete?.Invoke();
    }

    private void ShowBagTutorial2()
    {
        if (hasCompletedBagTutorial) return;
        EnsureTutorialPromptBox();

        activeTutorialStep = 2;
        if (tutorialTitleText != null) tutorialTitleText.text = "ITEM TUTORIAL 2: Bag";
        if (tutorialBodyText != null) tutorialBodyText.text = "Press I or click the bag icon to open up your bag";
        if (tutorialTrackerText != null)
        {
            tutorialTrackerText.text = "0/1";
            tutorialTrackerText.color = Color.white;
        }
        if (tutorialCheckBadge != null)
        {
            tutorialCheckBadge.gameObject.SetActive(false);
            tutorialCheckBadge.localScale = Vector3.zero;
        }

        SlideInTutorialPrompt();
    }

    private void EnsureBagUI()
    {
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        Sprite bagSprite = LoadResourceSprite("bag_icon");

        // 1. Bag Icon Button beside SettingsIconButton
        if (bagIconButton == null)
        {
            Transform existingBagBtn = transform.Find("BagIconButton");
            if (existingBagBtn != null)
            {
                bagIconButton = existingBagBtn.GetComponent<Button>();
                Transform bdg = existingBagBtn.Find("BagCountBadge/CountText");
                if (bdg != null) bagBadgeText = bdg.GetComponent<TextMeshProUGUI>();
            }
        }

        if (bagIconButton == null)
        {
            GameObject btnObj = new GameObject("BagIconButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(transform, false);
            if (settingsIconButton != null)
            {
                btnObj.transform.SetSiblingIndex(settingsIconButton.transform.GetSiblingIndex() + 1);
            }

            RectTransform br = btnObj.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(0.03f, 0.92f);
            br.anchorMax = new Vector2(0.03f, 0.92f);
            br.pivot = new Vector2(0f, 0.5f);
            br.anchoredPosition = new Vector2(94f, -2f);
            br.sizeDelta = new Vector2(96f, 96f);

            Image img = btnObj.GetComponent<Image>();
            img.sprite = bagSprite;
            img.preserveAspect = true;
            img.color = Color.white;

            bagIconButton = btnObj.GetComponent<Button>();
            ColorBlock cb = bagIconButton.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.18f, 1.18f, 1.25f, 1f);
            cb.pressedColor = new Color(0.82f, 0.85f, 0.92f, 1f);
            bagIconButton.colors = cb;

            // Count badge at bottom-right of bag icon
            GameObject badgeObj = new GameObject("BagCountBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            badgeObj.transform.SetParent(btnObj.transform, false);
            RectTransform bdr = badgeObj.GetComponent<RectTransform>();
            bdr.anchorMin = new Vector2(1f, 0f);
            bdr.anchorMax = new Vector2(1f, 0f);
            bdr.pivot = new Vector2(1f, 0f);
            bdr.anchoredPosition = new Vector2(4f, -2f);
            bdr.sizeDelta = new Vector2(24f, 24f);
            badgeObj.GetComponent<Image>().color = new Color(0.05f, 0.14f, 0.24f, 0.95f);
            Outline bOl = badgeObj.GetComponent<Outline>();
            bOl.effectColor = new Color(0.35f, 0.85f, 1f, 0.9f);
            bOl.effectDistance = new Vector2(1.2f, -1.2f);

            GameObject cntObj = new GameObject("CountText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            cntObj.transform.SetParent(badgeObj.transform, false);
            RectTransform cr = cntObj.GetComponent<RectTransform>();
            cr.anchorMin = Vector2.zero;
            cr.anchorMax = Vector2.one;
            cr.offsetMin = Vector2.zero;
            cr.offsetMax = Vector2.zero;

            bagBadgeText = cntObj.GetComponent<TextMeshProUGUI>();
            bagBadgeText.text = "0";
            if (font != null) bagBadgeText.font = font;
            bagBadgeText.fontSize = 14;
            bagBadgeText.fontStyle = FontStyles.Bold;
            bagBadgeText.alignment = TextAlignmentOptions.Center;
            bagBadgeText.color = Color.white;
            bagBadgeText.raycastTarget = false;
        }

        if (bagIconButton != null)
        {
            bagIconButton.onClick.RemoveAllListeners();
            bagIconButton.onClick.AddListener(ToggleBag);
        }

        // 2. Bag Panel Modal
        if (bagPanel == null)
        {
            Transform existingPanel = transform.Find("BagPanelModal");
            if (existingPanel != null) bagPanel = existingPanel.gameObject;
        }

        if (bagPanel == null)
        {
            bagPanel = new GameObject("BagPanelModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            bagPanel.transform.SetParent(transform, false);
            if (settingsMenu != null)
            {
                bagPanel.transform.SetSiblingIndex(settingsMenu.transform.GetSiblingIndex());
            }

            bagPanelCg = bagPanel.GetComponent<CanvasGroup>();
            bagPanelCg.alpha = 0f;

            RectTransform full = bagPanel.GetComponent<RectTransform>();
            full.anchorMin = Vector2.zero;
            full.anchorMax = Vector2.one;
            full.offsetMin = Vector2.zero;
            full.offsetMax = Vector2.zero;
            bagPanel.GetComponent<Image>().color = new Color(0.01f, 0.03f, 0.06f, 0.68f);

            Sprite bagFrameSprite = LoadResourceSprite("bag_ui_frame");

            GameObject win = new GameObject("Window", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            win.transform.SetParent(bagPanel.transform, false);
            bagWindowRect = win.GetComponent<RectTransform>();
            RectTransform wr = bagWindowRect;
            wr.anchorMin = new Vector2(0.5f, 0.5f);
            wr.anchorMax = new Vector2(0.5f, 0.5f);
            wr.pivot = new Vector2(0.5f, 0.5f);
            wr.sizeDelta = new Vector2(880f, 651f);
            Image winImg = win.GetComponent<Image>();
            if (bagFrameSprite != null)
            {
                winImg.sprite = bagFrameSprite;
                winImg.type = Image.Type.Simple;
                winImg.preserveAspect = true;
                winImg.color = Color.white;
            }
            else
            {
                winImg.color = new Color(0.36f, 0.18f, 0.24f, 0.96f);
            }

            // Invisible hit target over baked-in red X close button
            GameObject closeObj = new GameObject("CloseButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            closeObj.transform.SetParent(win.transform, false);
            RectTransform cr = closeObj.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(0.875f, 0.815f);
            cr.anchorMax = new Vector2(0.935f, 0.892f);
            cr.offsetMin = Vector2.zero;
            cr.offsetMax = Vector2.zero;
            closeObj.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
            closeObj.GetComponent<Button>().onClick.AddListener(CloseBag);

            // 8 Slots placed over the 4x2 sakura boxes by exact normalized anchors
            Sprite selectedBorderSprite = LoadResourceSprite("bag_slot_selected");
            float[] colMinX = { 0.0835f, 0.2983f, 0.5122f, 0.7261f };
            float[] colMaxX = { 0.2803f, 0.4951f, 0.7090f, 0.9229f };
            float[] rowMinY = { 0.5646f, 0.3166f };
            float[] rowMaxY = { 0.7916f, 0.5422f };

            for (int i = 0; i < 8; i++)
            {
                int row = i / 4;
                int col = i % 4;
                int slotIdx = i;
                GameObject sObj = new GameObject($"Slot_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                sObj.transform.SetParent(win.transform, false);
                RectTransform sRect = sObj.GetComponent<RectTransform>();
                sRect.anchorMin = new Vector2(colMinX[col], rowMinY[row]);
                sRect.anchorMax = new Vector2(colMaxX[col], rowMaxY[row]);
                sRect.offsetMin = Vector2.zero;
                sRect.offsetMax = Vector2.zero;
                sObj.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);

                // Ornate gold selection border (hidden until this item is selected)
                GameObject selObj = new GameObject("SelectedBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                selObj.transform.SetParent(sObj.transform, false);
                RectTransform sr = selObj.GetComponent<RectTransform>();
                sr.anchorMin = new Vector2(-0.0847f, -0.0848f);
                sr.anchorMax = new Vector2(1.0641f, 1.0614f);
                sr.offsetMin = Vector2.zero;
                sr.offsetMax = Vector2.zero;
                Image selImg = selObj.GetComponent<Image>();
                selImg.sprite = selectedBorderSprite;
                selImg.preserveAspect = false;
                selImg.color = Color.white;
                selImg.raycastTarget = false;
                selObj.SetActive(false);
                bagSlotSelectedBorders[i] = selImg;

                GameObject icObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                icObj.transform.SetParent(sObj.transform, false);
                RectTransform ir = icObj.GetComponent<RectTransform>();
                ir.anchorMin = new Vector2(0.16f, 0.26f);
                ir.anchorMax = new Vector2(0.84f, 0.88f);
                ir.offsetMin = Vector2.zero;
                ir.offsetMax = Vector2.zero;
                Image icImg = icObj.GetComponent<Image>();
                icImg.preserveAspect = true;
                icImg.raycastTarget = false;
                icObj.SetActive(false);
                bagSlotIcons[i] = icImg;

                GameObject nmObj = new GameObject("Name", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                nmObj.transform.SetParent(sObj.transform, false);
                RectTransform nr = nmObj.GetComponent<RectTransform>();
                nr.anchorMin = new Vector2(0.05f, 0.05f);
                nr.anchorMax = new Vector2(0.95f, 0.25f);
                nr.offsetMin = Vector2.zero;
                nr.offsetMax = Vector2.zero;
                TextMeshProUGUI nTmp = nmObj.GetComponent<TextMeshProUGUI>();
                nTmp.text = "";
                if (font != null) nTmp.font = font;
                nTmp.fontSize = 14;
                nTmp.fontStyle = FontStyles.Bold;
                nTmp.alignment = TextAlignmentOptions.Center;
                nTmp.color = Color.white;
                nTmp.raycastTarget = false;
                Outline nmShadow = nmObj.AddComponent<Outline>();
                nmShadow.effectColor = new Color(0.28f, 0.10f, 0.14f, 0.92f);
                nmShadow.effectDistance = new Vector2(1f, -1f);
                bagSlotNames[i] = nTmp;

                sObj.GetComponent<Button>().onClick.AddListener(() => OnBagSlotClicked(slotIdx));
            }

            // Examine box aligned inside the bottom filigree rectangle
            GameObject exBox = new GameObject("ExamineBar", typeof(RectTransform));
            exBox.transform.SetParent(win.transform, false);
            RectTransform ebr = exBox.GetComponent<RectTransform>();
            ebr.anchorMin = new Vector2(0.085f, 0.132f);
            ebr.anchorMax = new Vector2(0.915f, 0.272f);
            ebr.offsetMin = Vector2.zero;
            ebr.offsetMax = Vector2.zero;

            GameObject exTitleObj = new GameObject("ExamineTitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            exTitleObj.transform.SetParent(exBox.transform, false);
            RectTransform etr = exTitleObj.GetComponent<RectTransform>();
            etr.anchorMin = new Vector2(0.02f, 0.56f);
            etr.anchorMax = new Vector2(0.77f, 0.92f);
            etr.offsetMin = Vector2.zero;
            etr.offsetMax = Vector2.zero;
            bagExamineTitle = exTitleObj.GetComponent<TextMeshProUGUI>();
            bagExamineTitle.text = "Bag";
            if (font != null) bagExamineTitle.font = font;
            bagExamineTitle.fontSize = 18;
            bagExamineTitle.fontStyle = FontStyles.Bold;
            bagExamineTitle.color = new Color(1f, 0.92f, 0.70f, 1f);
            Outline etShadow = exTitleObj.AddComponent<Outline>();
            etShadow.effectColor = new Color(0.28f, 0.10f, 0.14f, 0.92f);
            etShadow.effectDistance = new Vector2(1f, -1f);

            GameObject exDescObj = new GameObject("ExamineDesc", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            exDescObj.transform.SetParent(exBox.transform, false);
            RectTransform edr = exDescObj.GetComponent<RectTransform>();
            edr.anchorMin = new Vector2(0.02f, 0.08f);
            edr.anchorMax = new Vector2(0.77f, 0.56f);
            edr.offsetMin = Vector2.zero;
            edr.offsetMax = Vector2.zero;
            bagExamineDesc = exDescObj.GetComponent<TextMeshProUGUI>();
            bagExamineDesc.text = "Click an item to inspect it.";
            if (font != null) bagExamineDesc.font = font;
            bagExamineDesc.fontSize = 16;
            bagExamineDesc.fontStyle = FontStyles.Bold;
            bagExamineDesc.textWrappingMode = TextWrappingModes.Normal;
            bagExamineDesc.color = Color.white;
            Outline edShadow = exDescObj.AddComponent<Outline>();
            edShadow.effectColor = new Color(0.28f, 0.10f, 0.14f, 0.92f);
            edShadow.effectDistance = new Vector2(1f, -1f);

            // Examine button on the right of ExamineBar
            GameObject exBtnObj = new GameObject("ExamineButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
            exBtnObj.transform.SetParent(exBox.transform, false);
            RectTransform exBtnRect = exBtnObj.GetComponent<RectTransform>();
            exBtnRect.anchorMin = new Vector2(0.79f, 0.16f);
            exBtnRect.anchorMax = new Vector2(0.98f, 0.84f);
            exBtnRect.offsetMin = Vector2.zero;
            exBtnRect.offsetMax = Vector2.zero;
            exBtnObj.GetComponent<Image>().color = new Color(0.76f, 0.34f, 0.44f, 0.96f);
            Outline exBtnOl = exBtnObj.GetComponent<Outline>();
            exBtnOl.effectColor = new Color(0.96f, 0.84f, 0.54f, 0.95f);
            exBtnOl.effectDistance = new Vector2(1.5f, -1.5f);

            GameObject exBtnTxtObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            exBtnTxtObj.transform.SetParent(exBtnObj.transform, false);
            RectTransform exBtnTxtRect = exBtnTxtObj.GetComponent<RectTransform>();
            exBtnTxtRect.anchorMin = Vector2.zero;
            exBtnTxtRect.anchorMax = Vector2.one;
            exBtnTxtRect.offsetMin = Vector2.zero;
            exBtnTxtRect.offsetMax = Vector2.zero;
            TextMeshProUGUI exBtnTmp = exBtnTxtObj.GetComponent<TextMeshProUGUI>();
            exBtnTmp.text = "Examine";
            if (font != null) exBtnTmp.font = font;
            exBtnTmp.fontSize = 17;
            exBtnTmp.fontStyle = FontStyles.Bold;
            exBtnTmp.alignment = TextAlignmentOptions.Center;
            exBtnTmp.color = Color.white;
            exBtnTmp.raycastTarget = false;

            bagExamineButton = exBtnObj.GetComponent<Button>();
            bagExamineButton.navigation = new Navigation { mode = Navigation.Mode.None };
            bagExamineButton.onClick.AddListener(OnBagExamineClicked);
            exBtnObj.SetActive(false);

            bagPanel.SetActive(false);
        }
    }

    public void ToggleBag()
    {
        if (IsSettingsOpen()) return;
        if (saveArchiveMenu != null && saveArchiveMenu.IsOpen) return;
        if (notebookMenu != null && notebookMenu.IsOpen) return;

        EnsureBagUI();
        if (bagPanel == null) return;

        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        bool opening = !bagPanel.activeSelf;
        if (opening)
        {
            bagPanel.SetActive(true);
            bagPanel.transform.SetAsLastSibling();
            RefreshBagUI();

            if (bagAnimCoroutine != null) StopCoroutine(bagAnimCoroutine);
            bagAnimCoroutine = StartCoroutine(AnimateBagPopupRoutine(true));

            if (activeTutorialStep == 2 && !hasCompletedBagTutorial)
            {
                hasCompletedBagTutorial = true;
                activeTutorialStep = 0;
                if (tutorialTrackerText != null)
                {
                    tutorialTrackerText.text = "1/1";
                    tutorialTrackerText.color = new Color(0.75f, 1f, 0.85f, 1f);
                }
                if (tutorialBodyText != null)
                {
                    tutorialBodyText.text = "Bag opened.";
                }
                if (checkAnimCoroutine != null) StopCoroutine(checkAnimCoroutine);
                checkAnimCoroutine = StartCoroutine(PlayCheckAnimationRoutine());
                FadeOutTutorialPromptToRight(1.25f);
            }
        }
        else
        {
            CloseBag();
        }
    }

    public void CloseBag()
    {
        if (bagPanel == null || !bagPanel.activeSelf) return;
        if (bagAnimCoroutine != null) StopCoroutine(bagAnimCoroutine);
        bagAnimCoroutine = StartCoroutine(AnimateBagPopupRoutine(false));
    }

    private IEnumerator AnimateBagPopupRoutine(bool opening)
    {
        if (bagPanelCg == null) bagPanelCg = bagPanel.GetComponent<CanvasGroup>();
        if (bagWindowRect == null)
        {
            Transform wt = bagPanel.transform.Find("Window");
            if (wt != null) bagWindowRect = wt.GetComponent<RectTransform>();
        }

        if (opening)
        {
            if (bagPanelCg != null)
            {
                bagPanelCg.alpha = 0f;
                bagPanelCg.interactable = true;
                bagPanelCg.blocksRaycasts = true;
            }
            if (bagWindowRect != null) bagWindowRect.localScale = new Vector3(0.86f, 0.86f, 1f);

            float elapsed = 0f;
            float dur = 0.24f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float s = t < 0.7f
                    ? Mathf.Lerp(0.86f, 1.03f, Mathf.SmoothStep(0f, 1f, t / 0.7f))
                    : Mathf.Lerp(1.03f, 1.0f, Mathf.SmoothStep(0f, 1f, (t - 0.7f) / 0.3f));
                if (bagWindowRect != null) bagWindowRect.localScale = new Vector3(s, s, 1f);
                if (bagPanelCg != null) bagPanelCg.alpha = Mathf.SmoothStep(0f, 1f, t);
                yield return null;
            }
            if (bagWindowRect != null) bagWindowRect.localScale = Vector3.one;
            if (bagPanelCg != null) bagPanelCg.alpha = 1f;
        }
        else
        {
            if (bagPanelCg != null)
            {
                bagPanelCg.interactable = false;
                bagPanelCg.blocksRaycasts = false;
            }
            float startAlpha = bagPanelCg != null ? bagPanelCg.alpha : 1f;
            float elapsed = 0f;
            float dur = 0.16f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float smooth = Mathf.SmoothStep(0f, 1f, t);
                if (bagWindowRect != null)
                {
                    float s = Mathf.Lerp(1f, 0.90f, smooth);
                    bagWindowRect.localScale = new Vector3(s, s, 1f);
                }
                if (bagPanelCg != null) bagPanelCg.alpha = Mathf.Lerp(startAlpha, 0f, smooth);
                yield return null;
            }
            if (bagPanelCg != null) bagPanelCg.alpha = 0f;
            bagPanel.SetActive(false);
        }

        bagAnimCoroutine = null;
    }

    private void RefreshBagUI()
    {
        if (bagBadgeText != null) bagBadgeText.text = bagItems.Count.ToString();
        selectedBagSlot = -1;

        for (int i = 0; i < 8; i++)
        {
            if (bagSlotSelectedBorders[i] != null)
            {
                bagSlotSelectedBorders[i].gameObject.SetActive(false);
            }

            if (i < bagItems.Count)
            {
                string itemName = bagItems[i];
                if (bagSlotIcons[i] != null)
                {
                    bagSlotIcons[i].sprite = LoadResourceSprite("blue_flower_item");
                    bagSlotIcons[i].gameObject.SetActive(true);
                }
                if (bagSlotNames[i] != null)
                {
                    bagSlotNames[i].text = itemName;
                    bagSlotNames[i].color = Color.white;
                }
            }
            else
            {
                if (bagSlotIcons[i] != null) bagSlotIcons[i].gameObject.SetActive(false);
                if (bagSlotNames[i] != null)
                {
                    bagSlotNames[i].text = "";
                }
            }
        }

        if (bagExamineTitle != null) bagExamineTitle.text = "Bag";
        if (bagExamineDesc != null) bagExamineDesc.text = "Click an item to select and inspect it.";
        if (bagExamineButton != null) bagExamineButton.gameObject.SetActive(false);
    }

    private void OnBagSlotClicked(int slotIdx)
    {
        if (slotIdx < 0 || slotIdx >= bagItems.Count) return;

        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        selectedBagSlot = slotIdx;
        for (int i = 0; i < 8; i++)
        {
            if (bagSlotSelectedBorders[i] != null)
            {
                bagSlotSelectedBorders[i].gameObject.SetActive(i == selectedBagSlot);
            }
        }

        if (slotSelectAnimCoroutine != null) StopCoroutine(slotSelectAnimCoroutine);
        slotSelectAnimCoroutine = StartCoroutine(AnimateSlotSelectionRoutine(slotIdx));

        string itemName = bagItems[slotIdx];
        if (bagExamineTitle != null) bagExamineTitle.text = itemName;
        if (bagExamineDesc != null)
        {
            bagExamineDesc.text = itemName == "Dried Blue Flower"
                ? "the petals are paper-thin and the stem is tied with blue thread"
                : "Item collected.";
        }
        if (bagExamineButton != null) bagExamineButton.gameObject.SetActive(true);
    }

    public void OnBagExamineClicked()
    {
        if (selectedBagSlot < 0 || selectedBagSlot >= bagItems.Count) return;

        string itemName = bagItems[selectedBagSlot];
        string desc = itemName == "Dried Blue Flower"
            ? "the petals are paper-thin and the stem is tied with blue thread"
            : "Item collected.";

        if (bagPanel != null)
        {
            if (bagAnimCoroutine != null)
            {
                StopCoroutine(bagAnimCoroutine);
                bagAnimCoroutine = null;
            }
            bagPanel.SetActive(false);
        }

        isExaminingBagItem = true;
        Sprite flowerSprite = LoadResourceSprite("blue_flower_item");
        InspectItem(flowerSprite, desc, isMemorialPoster: false);
    }

    private IEnumerator AnimateSlotSelectionRoutine(int slotIdx)
    {
        Image borderImg = bagSlotSelectedBorders[slotIdx];
        RectTransform borderRt = borderImg != null ? borderImg.GetComponent<RectTransform>() : null;
        RectTransform iconRt = bagSlotIcons[slotIdx] != null ? bagSlotIcons[slotIdx].GetComponent<RectTransform>() : null;

        float elapsed = 0f;
        float dur = 0.20f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float smooth = Mathf.SmoothStep(0f, 1f, t);

            if (borderImg != null)
            {
                borderImg.color = new Color(1f, 1f, 1f, smooth);
            }
            if (borderRt != null)
            {
                float bs = Mathf.Lerp(1.12f, 1.0f, smooth);
                borderRt.localScale = new Vector3(bs, bs, 1f);
            }
            if (iconRt != null)
            {
                float isc = t < 0.5f
                    ? Mathf.Lerp(1f, 1.14f, Mathf.SmoothStep(0f, 1f, t / 0.5f))
                    : Mathf.Lerp(1.14f, 1.0f, Mathf.SmoothStep(0f, 1f, (t - 0.5f) / 0.5f));
                iconRt.localScale = new Vector3(isc, isc, 1f);
            }
            yield return null;
        }

        if (borderImg != null) borderImg.color = Color.white;
        if (borderRt != null) borderRt.localScale = Vector3.one;
        if (iconRt != null) iconRt.localScale = Vector3.one;
        slotSelectAnimCoroutine = null;
    }

    public void OnBlueFlowerClicked()
    {
        if (!isInspectingMemorial || !isInspectingMemorialPoster || hasCollectedBlueFlower || isPendingFlowerChoice) return;
        ShowFlowerTakeOrDismissModal();
    }

    private void ShowFlowerTakeOrDismissModal()
    {
        if (hasCollectedBlueFlower || isPendingFlowerChoice) return;

        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        isPendingFlowerChoice = true;
        isInspectingMemorialPoster = false;

        if (blueFlowerInspectButton != null)
        {
            blueFlowerInspectButton.gameObject.SetActive(false);
        }

        // Swap the poster modal to the flower modal
        Sprite flowerSprite = LoadResourceSprite("blue_flower_item");
        if (isInspectingMemorial && memorialInspectCanvasGroup != null)
        {
            Transform centerImgTf = memorialInspectCanvasGroup.transform.Find("MemorialInspectImage");
            if (centerImgTf != null)
            {
                Image centerImg = centerImgTf.GetComponent<Image>();
                if (centerImg != null && flowerSprite != null)
                {
                    if (swapImageCoroutine != null) StopCoroutine(swapImageCoroutine);
                    swapImageCoroutine = StartCoroutine(SwapInspectImageRoutine(centerImg, flowerSprite));
                }
            }
            currentInspectionLine = BLUE_FLOWER_PICKUP_DIALOGUE;
            ShowInspectionDialogue(BLUE_FLOWER_PICKUP_DIALOGUE);
        }
        else
        {
            InspectItem(flowerSprite, BLUE_FLOWER_PICKUP_DIALOGUE, isMemorialPoster: false);
        }

        EnsureFlowerChoiceBar();
        if (flowerChoiceBar != null)
        {
            flowerChoiceBar.SetActive(true);
            flowerChoiceBar.transform.SetAsLastSibling();
        }
    }

    public void OnTakeFlowerClicked()
    {
        if (!isPendingFlowerChoice || hasCollectedBlueFlower) return;

        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        isPendingFlowerChoice = false;
        hasCollectedBlueFlower = true;
        HasCollectedBlueFlowerStatic = true;

        if (flowerChoiceBar != null)
        {
            flowerChoiceBar.SetActive(false);
        }

        if (!bagItems.Contains("Dried Blue Flower"))
        {
            bagItems.Add("Dried Blue Flower");
            GameInventory.AddItem("Dried Blue Flower");
        }
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
        if (bagBadgeText != null)
        {
            bagBadgeText.text = bagItems.Count.ToString();
        }

        if (!hasShownFlowerTutorial)
        {
            hasShownFlowerTutorial = true;
            activeTutorialStep = 1;
            SlideInTutorialPrompt();
        }

        if (tutorialTrackerText != null)
        {
            tutorialTrackerText.text = "1/1";
            tutorialTrackerText.color = new Color(0.75f, 1f, 0.85f, 1f);
        }
        if (tutorialBodyText != null)
        {
            tutorialBodyText.text = "Blue flower collected.";
        }

        if (checkAnimCoroutine != null) StopCoroutine(checkAnimCoroutine);
        checkAnimCoroutine = StartCoroutine(PlayCheckAnimationRoutine());

        FadeOutTutorialPromptToRight(1.35f, ShowBagTutorial2);
        ForceCloseInspectModal();
    }

    public void OnDismissFlowerClicked()
    {
        if (!isPendingFlowerChoice) return;

        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        isPendingFlowerChoice = false;
        if (flowerChoiceBar != null)
        {
            flowerChoiceBar.SetActive(false);
        }

        ForceCloseInspectModal();
    }

    private void ForceCloseInspectModal()
    {
        isInspectingMemorial = false;
        isInspectingMemorialPoster = false;
        isFreeView = true;

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }
        isTyping = false;

        if (blueFlowerInspectButton != null)
        {
            blueFlowerInspectButton.gameObject.SetActive(false);
        }
        if (flowerChoiceBar != null)
        {
            flowerChoiceBar.SetActive(false);
        }

        if (nextButton != null)
        {
            nextButton.gameObject.SetActive(false);
        }

        if (memorialInspectCanvasGroup != null)
        {
            memorialInspectCanvasGroup.interactable = false;
            memorialInspectCanvasGroup.blocksRaycasts = false;

            if (inspectFadeCoroutine != null) StopCoroutine(inspectFadeCoroutine);
            inspectFadeCoroutine = StartCoroutine(FadeInspectModalRoutine(memorialInspectCanvasGroup.alpha, 0f, 0.18f, true));
        }

        if (dialoguePanel != null && dialoguePanel.activeSelf)
        {
            if (dialogueFadeCoroutine != null) StopCoroutine(dialogueFadeCoroutine);
            dialogueFadeCoroutine = StartCoroutine(FadeOutDialoguePanelRoutine(0.20f));
        }
    }

    private IEnumerator SwapInspectImageRoutine(Image targetImg, Sprite nextSprite)
    {
        RectTransform rt = targetImg.GetComponent<RectTransform>();
        float elapsed = 0f;
        float halfDur = 0.12f;
        while (elapsed < halfDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / halfDur);
            if (rt != null) rt.localScale = Vector3.Lerp(Vector3.one, new Vector3(0.82f, 0.82f, 1f), t);
            targetImg.color = new Color(1f, 1f, 1f, 1f - t * 0.65f);
            yield return null;
        }

        targetImg.sprite = nextSprite;
        targetImg.preserveAspect = true;

        elapsed = 0f;
        float popDur = 0.22f;
        while (elapsed < popDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / popDur);
            float scale = t < 0.65f
                ? Mathf.Lerp(0.82f, 1.07f, Mathf.SmoothStep(0f, 1f, t / 0.65f))
                : Mathf.Lerp(1.07f, 1.0f, Mathf.SmoothStep(0f, 1f, (t - 0.65f) / 0.35f));
            if (rt != null) rt.localScale = new Vector3(scale, scale, 1f);
            targetImg.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.35f, 1f, t));
            yield return null;
        }

        if (rt != null) rt.localScale = Vector3.one;
        targetImg.color = Color.white;
        swapImageCoroutine = null;
    }

    private IEnumerator PlayCheckAnimationRoutine()
    {
        if (tutorialCheckBadge == null) yield break;

        tutorialCheckBadge.gameObject.SetActive(true);
        tutorialCheckBadge.localScale = Vector3.zero;
        if (tutorialTickShort != null) tutorialTickShort.localScale = new Vector3(0f, 1f, 1f);
        if (tutorialTickLong != null) tutorialTickLong.localScale = new Vector3(0f, 1f, 1f);

        float elapsed = 0f;
        float badgeDur = 0.28f;
        while (elapsed < badgeDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / badgeDur);
            float s = t < 0.65f
                ? Mathf.Lerp(0f, 1.32f, Mathf.SmoothStep(0f, 1f, t / 0.65f))
                : Mathf.Lerp(1.32f, 1f, Mathf.SmoothStep(0f, 1f, (t - 0.65f) / 0.35f));
            tutorialCheckBadge.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        tutorialCheckBadge.localScale = Vector3.one;

        // Draw tick short stroke then long stroke
        elapsed = 0f;
        float tickDur = 0.14f;
        while (elapsed < tickDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / tickDur);
            if (tutorialTickShort != null) tutorialTickShort.localScale = new Vector3(t, 1f, 1f);
            yield return null;
        }
        if (tutorialTickShort != null) tutorialTickShort.localScale = Vector3.one;

        elapsed = 0f;
        while (elapsed < tickDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / tickDur);
            if (tutorialTickLong != null) tutorialTickLong.localScale = new Vector3(t, 1f, 1f);
            yield return null;
        }
        if (tutorialTickLong != null) tutorialTickLong.localScale = Vector3.one;
        checkAnimCoroutine = null;
    }

    public void OnMemorialPosterClicked()
    {
        if (!CanInteractWithWorldItems())
        {
            if (!isInspectingMemorial && !IsPopupOpen() && !isFreeView)
            {
                OnNextClicked();
            }
            return;
        }
        Sprite memorialSprite = LoadResourceSprite("memorial_poster");
        InspectItem(memorialSprite, MEMORIAL_INSPECT_DIALOGUE, isMemorialPoster: true);
    }

    public void OnNoticeBoardClicked()
    {
        if (!CanInteractWithWorldItems())
        {
            if (!isInspectingMemorial && !IsPopupOpen() && !isFreeView)
            {
                OnNextClicked();
            }
            return;
        }
        Sprite noticeBoardSprite = LoadResourceSprite("notice_board");
        InspectItem(noticeBoardSprite, NOTICE_BOARD_INSPECT_DIALOGUE, isMemorialPoster: false);
    }

    public void OnTarpLanternsClicked()
    {
        if (!CanInteractWithWorldItems())
        {
            if (!isInspectingMemorial && !IsPopupOpen() && !isFreeView)
            {
                OnNextClicked();
            }
            return;
        }
        Sprite tarpLanternsSprite = LoadResourceSprite("tarp_lanterns");
        InspectItem(tarpLanternsSprite, TARP_LANTERNS_INSPECT_DIALOGUE, isMemorialPoster: false);
    }

    private void InspectItem(Sprite itemSprite, string dialogueLine, bool isMemorialPoster = false)
    {
        if (IsPopupOpen() || !isFreeView) return;

        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        EnsureMemorialPosterUI();
        if (memorialInspectCanvasGroup == null) return;

        isInspectingMemorialPoster = isMemorialPoster;
        isPendingFlowerChoice = false;
        currentInspectionLine = dialogueLine;

        if (flowerChoiceBar != null)
        {
            flowerChoiceBar.SetActive(false);
        }

        if (blueFlowerInspectButton != null)
        {
            blueFlowerInspectButton.gameObject.SetActive(isMemorialPoster && !hasCollectedBlueFlower);
        }

        if (isMemorialPoster && !hasCollectedBlueFlower && !hasShownFlowerTutorial)
        {
            hasShownFlowerTutorial = true;
            activeTutorialStep = 1;
            SlideInTutorialPrompt();
        }

        Transform centerImgTf = memorialInspectCanvasGroup.transform.Find("MemorialInspectImage");
        if (centerImgTf != null)
        {
            Image centerImg = centerImgTf.GetComponent<Image>();
            if (centerImg != null && itemSprite != null)
            {
                centerImg.sprite = itemSprite;
                centerImg.preserveAspect = true;
                centerImg.color = Color.white;
            }
        }

        isInspectingMemorial = true;
        memorialInspectCanvasGroup.gameObject.SetActive(true);
        memorialInspectCanvasGroup.interactable = true;
        memorialInspectCanvasGroup.blocksRaycasts = true;

        if (inspectFadeCoroutine != null) StopCoroutine(inspectFadeCoroutine);
        inspectFadeCoroutine = StartCoroutine(FadeInspectModalRoutine(memorialInspectCanvasGroup.alpha, 1f, 0.22f, false));

        // Pop up DialogueBox with the player's inspection line
        ShowInspectionDialogue(dialogueLine);
    }

    private void ShowInspectionDialogue(string dialogueLine)
    {
        inspectDialogueFinishedTime = -1f;

        if (dialogueFadeCoroutine != null)
        {
            StopCoroutine(dialogueFadeCoroutine);
            dialogueFadeCoroutine = null;
        }

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(true);
            CanvasGroup cg = dialoguePanel.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.alpha = 1f;
            }
        }

        string playerName = GetPlayerName();
        if (speakerPlateObject != null)
        {
            speakerPlateObject.SetActive(true);
        }
        if (speakerNameText != null)
        {
            speakerNameText.text = $"<b>{playerName}</b>";
            speakerNameText.gameObject.SetActive(true);
        }

        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypeLineRoutine(dialogueLine));
    }

    public void CloseMemorialInspect()
    {
        if (!isInspectingMemorial) return;

        // Gotta finish the dialogue first before closing: reveal full text on first click
        if (isTyping)
        {
            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }
            isTyping = false;
            if (dialogueText != null && !string.IsNullOrEmpty(currentInspectionLine))
            {
                dialogueText.text = currentInspectionLine;
            }
            inspectDialogueFinishedTime = Time.unscaledTime;
            return;
        }

        // Prevent accidental closing within a brief grace period (0.35s) after text completes,
        // guaranteeing the dialogue must be finished first before the player can close it
        if (inspectDialogueFinishedTime > 0f && Time.unscaledTime - inspectDialogueFinishedTime < 0.35f)
        {
            return;
        }

        // While Take / Dismiss choice is active on the flower modal, require clicking Take or Dismiss
        if (isPendingFlowerChoice)
        {
            return;
        }

        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        isInspectingMemorial = false;
        isInspectingMemorialPoster = false;
        isPendingFlowerChoice = false;
        isFreeView = true;

        if (blueFlowerInspectButton != null)
        {
            blueFlowerInspectButton.gameObject.SetActive(false);
        }
        if (flowerChoiceBar != null)
        {
            flowerChoiceBar.SetActive(false);
        }

        if (hasCollectedBlueFlower && activeTutorialStep == 1)
        {
            FadeOutTutorialPromptToRight(0f, ShowBagTutorial2);
        }

        if (nextButton != null)
        {
            nextButton.gameObject.SetActive(false);
        }

        if (memorialInspectCanvasGroup != null)
        {
            memorialInspectCanvasGroup.interactable = false;
            memorialInspectCanvasGroup.blocksRaycasts = false;

            if (inspectFadeCoroutine != null) StopCoroutine(inspectFadeCoroutine);
            inspectFadeCoroutine = StartCoroutine(FadeInspectModalRoutine(memorialInspectCanvasGroup.alpha, 0f, 0.18f, true));
        }

        // Also close the dialogue box along with the item preview
        if (dialoguePanel != null && dialoguePanel.activeSelf)
        {
            if (dialogueFadeCoroutine != null) StopCoroutine(dialogueFadeCoroutine);
            dialogueFadeCoroutine = StartCoroutine(FadeOutDialoguePanelRoutine(0.20f));
        }

        if (isExaminingBagItem)
        {
            isExaminingBagItem = false;
            if (!isTransitioningToGrounds)
            {
                StartCoroutine(TransitionToSchoolGroundsRoutine());
            }
        }
    }

    private IEnumerator TransitionToSchoolGroundsRoutine()
    {
        isTransitioningToGrounds = true;
        isFreeView = false;

        // 1. Hold on the scene for a beat while ambient sound (BGM) fades out
        float startBgmVol = schoolBgmSource != null ? schoolBgmSource.volume : 0f;
        float holdDur = 0.90f;
        float elapsed = 0f;
        while (elapsed < holdDur)
        {
            elapsed += Time.unscaledDeltaTime;
            if (schoolBgmSource != null)
            {
                schoolBgmSource.volume = Mathf.Lerp(startBgmVol, 0f, Mathf.Clamp01(elapsed / holdDur));
            }
            yield return null;
        }
        if (schoolBgmSource != null)
        {
            schoolBgmSource.Stop();
            schoolBgmSource.volume = startBgmVol;
        }

        // 2. SFX: a single bicycle bell, while the old scene is still visible
        AudioClip bellClip = Resources.Load<AudioClip>("bicycle_bell");
        if (bellClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(bellClip, SettingsMenu.GlobalSoundVolume * 0.9f);
        }
        yield return new WaitForSecondsRealtime(0.75f);

        // Create full-screen black fade overlay
        GameObject fadeObj = new GameObject("TransitionBlackOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        fadeObj.transform.SetParent(transform, false);
        fadeObj.transform.SetAsLastSibling();
        RectTransform fr = fadeObj.GetComponent<RectTransform>();
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = Vector2.one;
        fr.offsetMin = Vector2.zero;
        fr.offsetMax = Vector2.zero;
        fadeObj.GetComponent<Image>().color = Color.black;
        CanvasGroup fadeCg = fadeObj.GetComponent<CanvasGroup>();
        fadeCg.alpha = 0f;
        fadeCg.blocksRaycasts = true;

        // 3. Slow fade to black, about 1.5 seconds
        float fadeOutDur = 1.5f;
        elapsed = 0f;
        while (elapsed < fadeOutDur)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeCg.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeOutDur));
            yield return null;
        }
        fadeCg.alpha = 1f;

        // 4. Hold on black, 1 second. Footsteps on gravel.
        AudioClip stepsClip = Resources.Load<AudioClip>("gravel_footsteps");
        if (stepsClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(stepsClip, SettingsMenu.GlobalSoundVolume * 0.85f);
        }
        yield return new WaitForSecondsRealtime(1.0f);

        SchoolGroundsController.ReturningFromGreenhouse = false;
        // 5. Load SchoolGroundsScene (or fallback in-place fade-in if scene not in BuildSettings yet)
        if (Application.CanStreamedLevelBeLoaded("SchoolGroundsScene"))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("SchoolGroundsScene");
        }
        else
        {
            Transform bgTf = transform.Find("CherryBlossomBackground");
            if (bgTf != null)
            {
                Image bgImg = bgTf.GetComponent<Image>();
                Sprite duskBg = LoadResourceSprite("bg_school_grounds_dusk");
                if (bgImg != null && duskBg != null)
                {
                    bgImg.sprite = duskBg;
                    bgImg.color = Color.white;
                }
            }
            if (memorialPosterButton != null) memorialPosterButton.gameObject.SetActive(false);
            if (noticeBoardButton != null) noticeBoardButton.gameObject.SetActive(false);
            if (tarpLanternsButton != null) tarpLanternsButton.gameObject.SetActive(false);

            float fadeInDur = 1.25f;
            elapsed = 0f;
            while (elapsed < fadeInDur)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeCg.alpha = Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeInDur)));
                yield return null;
            }
            Destroy(fadeObj);
            ShowInspectionDialogue("It's strange how quiet it is. Last year, this whole path would have been full of voices.");
        }
    }

    private IEnumerator FadeInspectModalRoutine(float fromAlpha, float toAlpha, float duration, bool deactivateOnComplete)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (memorialInspectCanvasGroup != null)
            {
                memorialInspectCanvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, Mathf.SmoothStep(0f, 1f, t));
            }
            yield return null;
        }

        if (memorialInspectCanvasGroup != null)
        {
            memorialInspectCanvasGroup.alpha = toAlpha;
            if (deactivateOnComplete)
            {
                memorialInspectCanvasGroup.gameObject.SetActive(false);
            }
        }
        inspectFadeCoroutine = null;
    }

    private void Start()
    {
        CleanupUnwantedElements();
        EnsureSceneSprites();
        EnsureMemorialPosterUI();
        EnsureSchoolBGM();

        if (nextButton != null)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(OnNextClicked);
        }

        if (settingsIconButton != null)
        {
            settingsIconButton.onClick.RemoveAllListeners();
            settingsIconButton.onClick.AddListener(OnSettingsButtonClicked);
        }

        if (backToMenuButton != null && backToMenuButton != settingsIconButton)
        {
            backToMenuButton.onClick.RemoveAllListeners();
            backToMenuButton.onClick.AddListener(OnSettingsButtonClicked);
        }

        if (settingsMenu == null)
        {
            settingsMenu = Object.FindAnyObjectByType<SettingsMenu>(FindObjectsInactive.Include);
        }

        if (saveArchiveMenu == null)
        {
            saveArchiveMenu = Object.FindAnyObjectByType<SaveArchiveMenu>(FindObjectsInactive.Include);
        }

        notebookMenu = GetComponent<NotebookMenu>();
        if (notebookMenu == null) notebookMenu = gameObject.AddComponent<NotebookMenu>();
        notebookMenu.Initialize(audioSource, clickClip, () =>
            !isTransitioningToGrounds && !isInspectingMemorial && !isPendingFlowerChoice &&
            (bagPanel == null || !bagPanel.activeSelf) &&
            (saveArchiveMenu == null || !saveArchiveMenu.IsOpen) &&
            !IsSettingsOpen());

        if (PlayerPrefs.GetInt("IsLoadingFromSave", 0) == 1)
        {
            PlayerPrefs.SetInt("IsLoadingFromSave", 0);
            PlayerPrefs.Save();
            currentLineIndex = Mathf.Clamp(PlayerPrefs.GetInt("LoadSavedLineIndex", 0), 0, scriptLines.Length - 1);
        }
        else
        {
            currentLineIndex = 0;
        }

        ShowLine(currentLineIndex);
    }

    private bool IsSettingsOpen()
    {
        if (settingsMenu == null || !settingsMenu.gameObject.activeInHierarchy) return false;
        CanvasGroup cg = settingsMenu.GetComponent<CanvasGroup>();
        return cg == null || cg.alpha > 0.05f;
    }

    private bool IsPopupOpen()
    {
        if (isInspectingMemorial)
        {
            return true;
        }

        if (bagPanel != null && bagPanel.activeSelf)
        {
            return true;
        }

        if (notebookMenu != null && notebookMenu.IsOpen)
        {
            return true;
        }

        if (saveArchiveMenu != null && saveArchiveMenu.IsOpen)
        {
            return true;
        }

        if (IsSettingsOpen())
        {
            return true;
        }

        return false;
    }

    private void Update()
    {
        if (blueFlowerGoldGlow != null && blueFlowerInspectButton != null && blueFlowerInspectButton.gameObject.activeInHierarchy)
        {
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.8f);
            blueFlowerGoldGlow.color = new Color(1f, 0.85f, 0.30f, pulse);
        }

#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null)
        {
            if (notebookMenu != null && notebookMenu.IsOpen) return;
            if (UnityEngine.InputSystem.Keyboard.current.iKey.wasPressedThisFrame && !isInspectingMemorial)
            {
                ToggleBag();
                return;
            }
            if (bagPanel != null && bagPanel.activeSelf)
            {
                if (UnityEngine.InputSystem.Keyboard.current.qKey.wasPressedThisFrame && selectedBagSlot >= 0)
                {
                    OnBagExamineClicked();
                    return;
                }
                if (UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    CloseBag();
                    return;
                }
            }
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (notebookMenu != null && notebookMenu.IsOpen) return;
        if (Input.GetKeyDown(KeyCode.I) && !isInspectingMemorial)
        {
            ToggleBag();
            return;
        }
        if (bagPanel != null && bagPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseBag();
            return;
        }
#endif

        if (isInspectingMemorial)
        {
            bool closeKey = false;
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                (UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame ||
                 UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame ||
                 UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame))
            {
                closeKey = true;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                closeKey = true;
            }
#endif
            if (closeKey)
            {
                CloseMemorialInspect();
            }
            return;
        }

        if (isFreeView || IsPopupOpen())
        {
            return;
        }

        bool advance = false;
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null)
        {
            if (UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame ||
                UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame)
            {
                advance = true;
            }
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            advance = true;
        }
#endif
        if (advance)
        {
            OnNextClicked();
        }
    }

    public void OnNextClicked()
    {
        if (isInspectingMemorial)
        {
            CloseMemorialInspect();
            return;
        }

        if (isFreeView || IsPopupOpen())
        {
            return;
        }

        if (isTyping)
        {
            // Skip typing and show full text immediately
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            dialogueText.text = FormatWithPlayerName(scriptLines[currentLineIndex]);
            isTyping = false;
            return;
        }

        if (currentLineIndex < scriptLines.Length - 1)
        {
            currentLineIndex++;
            ShowLine(currentLineIndex);
        }
        else
        {
            EnterFreeViewMode();
        }
    }

    private void EnterFreeViewMode()
    {
        if (isFreeView) return;
        isFreeView = true;

        // Disable full-screen advance button so the scene is unobstructed for free view & item interaction
        if (nextButton != null)
        {
            nextButton.gameObject.SetActive(false);
        }

        if (dialoguePanel != null)
        {
            if (dialogueFadeCoroutine != null) StopCoroutine(dialogueFadeCoroutine);
            dialogueFadeCoroutine = StartCoroutine(FadeOutDialoguePanelRoutine(0.25f));
        }
    }

    private IEnumerator FadeOutDialoguePanelRoutine(float duration)
    {
        CanvasGroup cg = dialoguePanel.GetComponent<CanvasGroup>();
        if (cg == null)
        {
            cg = dialoguePanel.AddComponent<CanvasGroup>();
        }

        cg.interactable = false;
        cg.blocksRaycasts = false;

        float startAlpha = cg.alpha;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            cg.alpha = Mathf.Lerp(startAlpha, 0f, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        cg.alpha = 0f;
        dialoguePanel.SetActive(false);
        dialogueFadeCoroutine = null;
    }

    private string GetPlayerName()
    {
        string savedName = PlayerPrefs.GetString(OpeningSceneController.PLAYER_NAME_PREF_KEY, "Player");
        return string.IsNullOrWhiteSpace(savedName) ? "Player" : savedName.Trim();
    }

    private string FormatWithPlayerName(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        string playerName = GetPlayerName();
        return text.Replace("{PlayerName}", playerName).Replace("{player}", playerName);
    }

    private void ShowLine(int index)
    {
        string speaker = (index >= 0 && index < speakerNames.Length) ? speakerNames[index] : "YOU";
        if (speaker == "YOU" || speaker == "You" || speaker == "Player" || speaker == "Protagonist" || speaker == "{PlayerName}")
        {
            speaker = GetPlayerName();
        }
        bool hasSpeaker = !string.IsNullOrEmpty(speaker);

        if (speakerPlateObject != null)
        {
            speakerPlateObject.SetActive(hasSpeaker);
        }

        if (speakerNameText != null)
        {
            speakerNameText.text = hasSpeaker ? $"<b>{speaker}</b>" : "";
            speakerNameText.gameObject.SetActive(hasSpeaker);
        }

        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypeLineRoutine(FormatWithPlayerName(scriptLines[index])));
    }

    private IEnumerator TypeLineRoutine(string line)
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
        if (isInspectingMemorial)
        {
            inspectDialogueFinishedTime = Time.unscaledTime;
        }
    }

    public void OnSettingsButtonClicked()
    {
        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        if (settingsMenu == null)
        {
            settingsMenu = Object.FindAnyObjectByType<SettingsMenu>(FindObjectsInactive.Include);
        }

        if (settingsMenu != null)
        {
            settingsMenu.ToggleSettings();
        }
    }

    public void OnBackToMenuClicked()
    {
        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        if (schoolBgmSource != null)
        {
            schoolBgmSource.Stop();
        }

        SceneTransitionManager.LoadScene("MenuScreen", 0.5f);
    }

    private void OnDestroy()
    {
        if (schoolBgmSource != null)
        {
            schoolBgmSource.Stop();
        }
    }
}
