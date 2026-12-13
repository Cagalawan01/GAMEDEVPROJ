using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GreenhouseController : MonoBehaviour
{
    public const string SCENE_NAME = "GreenhouseScene";
    public const string PADLOCK_NOTICED_KEY = "PADLOCK_NOTICED";
    public static bool PadlockNoticed = false;
    public static bool DoorUnbolted = false;

    public static void ResetState()
    {
        PadlockNoticed = false;
        DoorUnbolted = false;
    }

    private enum InspectTarget { None, CaretakerSign, Padlock, Ledge, Door }

    [SerializeField] private Image backgroundImage;
    [SerializeField] private Sprite openDoorBackgroundSprite;
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private GameObject speakerPlateObject;
    [SerializeField] private TextMeshProUGUI speakerNameText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button caretakerSignHotspotButton;
    [SerializeField] private Button padlockHotspotButton;
    [SerializeField] private Button keyHotspotButton;
    [SerializeField] private Button doorHotspotButton;
    [SerializeField] private Image doorTabHighlightImage;
    [SerializeField] private Image keyGoldGlow;
    [SerializeField] private CanvasGroup inspectModalCanvasGroup;
    [SerializeField] private Image inspectModalImage;
    [SerializeField] private Button inspectModalCloseButton;
    [SerializeField] private Sprite caretakerSignSprite;
    [SerializeField] private Sprite padlockUnlockedSprite;
    [SerializeField] private Sprite blueFlowerSprite;
    [SerializeField] private Button backToGroundsButton;
    [SerializeField] private Button settingsIconButton;
    [SerializeField] private SettingsMenu settingsMenu;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip boltScrapeClip;
    [SerializeField] private AudioClip hingeCreakClip;
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioClip bgmClip;
    [SerializeField] private float typingSpeed = 0.032f;

    private readonly string[] lines = new string[]
    {
        "(Up close, the greenhouse glass is fogged from within. Thick vines curl around the rusted frame, and the heavy door sits shut, bolted from the inside.)",
        "Bring a blue flower, he said."
    };

    private readonly string[] speakers = new string[]
    {
        "",
        "YOU"
    };

    private int currentIndex = 0;
    private bool isTyping = false;
    private bool isFading = true;
    private bool isFreeView = false;
    private bool isInspecting = false;
    private InspectTarget currentInspectTarget = InspectTarget.None;
    private GameObject inspectActionBar;
    private bool wasTabHeld = false;
    private string activeLine = "";
    private bool isTransitioning = false;
    private Coroutine typingCoroutine;
    private Coroutine inspectFadeCoroutine;
    private SceneBagMenu bagMenu;
    private NotebookMenu notebookMenu;

    // Greenhouse Objective Prompt (top-right sakura frame)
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
    private bool hasShownObjectivePrompt = false;

    private void Start()
    {
        if (backgroundImage != null && backgroundImage.sprite == null)
        {
            Sprite bg = Resources.Load<Sprite>("bg_greenhouse_exterior");
            if (bg == null)
            {
                Texture2D tex = Resources.Load<Texture2D>("bg_greenhouse_exterior");
                if (tex != null) bg = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            if (bg != null) backgroundImage.sprite = bg;
        }

        if (nextButton != null)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(OnAdvanceClicked);
        }

        if (caretakerSignHotspotButton != null)
        {
            caretakerSignHotspotButton.onClick.RemoveAllListeners();
            caretakerSignHotspotButton.onClick.AddListener(OnCaretakerSignClicked);
            caretakerSignHotspotButton.gameObject.SetActive(true);
        }

        if (padlockHotspotButton != null)
        {
            padlockHotspotButton.onClick.RemoveAllListeners();
            padlockHotspotButton.onClick.AddListener(OnPadlockClicked);
            padlockHotspotButton.gameObject.SetActive(true);
            ApplyPadlockHotspotSprite();
        }
        if (doorHotspotButton != null)
        {
            doorHotspotButton.onClick.RemoveAllListeners();
            doorHotspotButton.onClick.AddListener(OnDoorClicked);
            doorHotspotButton.gameObject.SetActive(true);
        }
        if (doorTabHighlightImage != null)
        {
            doorTabHighlightImage.color = new Color(1f, 0.92f, 0.55f, 0f);
        }

        // If testing GreenhouseScene directly in Editor without going through Prologue, seed Dried Blue Flower
        if (!SchoolPrologueController.VisitedPrologue && !DoorUnbolted && !GameInventory.Items.Contains("Dried Blue Flower"))
        {
            GameInventory.AddItem("Dried Blue Flower");
        }

        if (keyHotspotButton != null)
        {
            keyHotspotButton.onClick.RemoveAllListeners();
            keyHotspotButton.onClick.AddListener(OnLedgeClicked);
            keyHotspotButton.gameObject.SetActive(true);
        }
        if (keyGoldGlow != null)
        {
            keyGoldGlow.color = new Color(1f, 0.85f, 0.30f, DoorUnbolted ? 0f : 0.85f);
        }
        ApplyDoorVisualState();
        EnsureInspectActionBar();
        EnsureGreenhouseBGM();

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

        if (backToGroundsButton != null)
        {
            backToGroundsButton.onClick.RemoveAllListeners();
            backToGroundsButton.onClick.AddListener(OnBackToGroundsClicked);
            backToGroundsButton.gameObject.SetActive(false);
        }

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
        bagMenu.RegisterTargetResolver(() => isInspecting ? (SceneBagMenu.BagTargetUseHandler)HandleBagItemUseOnTarget : null);
        bagMenu.RegisterScreenDropHandler(HandleBagItemDroppedOnScreen, HandleBagDragHover);

        notebookMenu = GetComponent<NotebookMenu>();
        if (notebookMenu == null) notebookMenu = gameObject.AddComponent<NotebookMenu>();
        notebookMenu.Initialize(audioSource, clickClip, () =>
            !isFading && !isTransitioning && !IsSettingsOpen() && (bagMenu == null || !bagMenu.IsOpen));

        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        StartCoroutine(FadeInSceneRoutine());
    }

    private IEnumerator FadeInSceneRoutine()
    {
        isFading = true;
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.alpha = 1f;
            float elapsed = 0f;
            float dur = 0.85f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeOverlay.alpha = Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur)));
                yield return null;
            }
            fadeOverlay.alpha = 0f;
            fadeOverlay.gameObject.SetActive(false);
        }

        isFading = false;
        if (DoorUnbolted)
        {
            EnterFreeView();
        }
        else
        {
            currentIndex = 0;
            ShowLine(0);
        }
    }

    public bool CanHighlightItems()
    {
        if (isFading || isTransitioning || !isFreeView || isInspecting) return false;
        if (bagMenu != null && bagMenu.IsOpen) return false;
        if (notebookMenu != null && notebookMenu.IsOpen) return false;
        return !IsSettingsOpen();
    }

    private bool IsSettingsOpen()
    {
        if (settingsMenu == null || !settingsMenu.gameObject.activeInHierarchy) return false;
        CanvasGroup cg = settingsMenu.GetComponent<CanvasGroup>();
        return cg == null || cg.alpha > 0.05f;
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
        bool settingsOpen = IsSettingsOpen();

        // Required glowing key icon on the smooth stone ledge while door is still bolted
        if (keyGoldGlow != null && keyHotspotButton != null && keyHotspotButton.gameObject.activeInHierarchy)
        {
            if (!DoorUnbolted)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.8f);
                keyGoldGlow.color = new Color(1f, 0.85f, 0.30f, pulse);
            }
            else
            {
                keyGoldGlow.color = new Color(1f, 0.85f, 0.30f, 0f);
            }
        }

        // Hold Tab to illuminate every interactive spot on screen
        bool tabHeld = false;
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null)
        {
            tabHeld = UnityEngine.InputSystem.Keyboard.current.tabKey.isPressed;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        tabHeld = Input.GetKey(KeyCode.Tab);
#endif
        bool canTabHighlight = !isFading && !isTransitioning && isFreeView && !isInspecting && !settingsOpen &&
                               (bagMenu == null || !bagMenu.IsOpen) && (notebookMenu == null || !notebookMenu.IsOpen);
        bool activeTab = tabHeld && canTabHighlight;
        if (activeTab != wasTabHeld)
        {
            wasTabHeld = activeTab;
            SetTabHighlights(activeTab);
        }

        if (isFading || isTransitioning || (isFreeView && !isInspecting)) return;
        if (bagMenu != null && bagMenu.IsOpen) return;
        if (notebookMenu != null && notebookMenu.IsOpen) return;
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

    public void OnAdvanceClicked()
    {
        if (isFading || isTransitioning || (isFreeView && !isInspecting)) return;
        if (bagMenu != null && bagMenu.IsOpen) return;
        if (notebookMenu != null && notebookMenu.IsOpen) return;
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
            return;
        }

        if (isInspecting)
        {
            CloseInspectModal();
            return;
        }

        if (currentIndex < lines.Length - 1)
        {
            currentIndex++;
            ShowLine(currentIndex);
        }
        else
        {
            EnterFreeView();
        }
    }

    private void EnterFreeView()
    {
        isFreeView = true;
        isInspecting = false;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (nextButton != null) nextButton.gameObject.SetActive(false);
        if (caretakerSignHotspotButton != null) caretakerSignHotspotButton.gameObject.SetActive(true);
        if (padlockHotspotButton != null) padlockHotspotButton.gameObject.SetActive(true);
        if (keyHotspotButton != null) keyHotspotButton.gameObject.SetActive(true);
        if (doorHotspotButton != null) doorHotspotButton.gameObject.SetActive(true);
        if (backToGroundsButton != null) backToGroundsButton.gameObject.SetActive(true);

        if (!hasShownObjectivePrompt && !DoorUnbolted)
        {
            hasShownObjectivePrompt = true;
            SlideInObjectivePrompt();
        }
    }

    public void OnCaretakerSignClicked()
    {
        if (isFading || isTransitioning || !isFreeView || isInspecting) return;
        if ((bagMenu != null && bagMenu.IsOpen) || (notebookMenu != null && notebookMenu.IsOpen) || IsSettingsOpen()) return;
        currentInspectTarget = InspectTarget.CaretakerSign;
        if (inspectActionBar != null) inspectActionBar.SetActive(false);
        Sprite sp = caretakerSignSprite != null ? caretakerSignSprite : (caretakerSignHotspotButton != null ? caretakerSignHotspotButton.GetComponent<Image>()?.sprite : null);
        if (sp == null) sp = LoadResourceSprite("prop_caretaker_sign");
        ShowInspectLine(sp, "\"No entry. Glass unsafe. By order of Mr. Reed.\" It has been crossed out with a marker.");
    }

    public void OnPadlockClicked()
    {
        if (isFading || isTransitioning || !isFreeView || isInspecting) return;
        if ((bagMenu != null && bagMenu.IsOpen) || (notebookMenu != null && notebookMenu.IsOpen) || IsSettingsOpen()) return;
        currentInspectTarget = InspectTarget.Padlock;
        PadlockNoticed = true;
        PlayerPrefs.SetInt(PADLOCK_NOTICED_KEY, 1);
        PlayerPrefs.Save();
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
        if (inspectActionBar != null) inspectActionBar.SetActive(false);
        Sprite sp = GetCurrentPadlockSprite();
        ShowInspectLine(sp, "It hangs open on the latch, not broken. Someone had a key.");
    }

    public void OnDoorClicked()
    {
        if (isFading || isTransitioning || !isFreeView || isInspecting) return;
        if ((bagMenu != null && bagMenu.IsOpen) || (notebookMenu != null && notebookMenu.IsOpen) || IsSettingsOpen()) return;
        if (DoorUnbolted)
        {
            StartCoroutine(TransitionToGreenhouseInteriorRoutine());
            return;
        }
        currentInspectTarget = InspectTarget.Door;
        if (inspectActionBar != null) inspectActionBar.SetActive(false);
        isInspecting = true;
        if (nextButton != null) nextButton.gameObject.SetActive(true);
        ShowTextLine("Locked. Maybe the ledge?");
    }

    private IEnumerator TransitionToGreenhouseInteriorRoutine()
    {
        isTransitioning = true;
        AudioClip creak = hingeCreakClip != null ? hingeCreakClip : Resources.Load<AudioClip>("hinge_creak");
        if (creak != null && audioSource != null)
        {
            audioSource.PlayOneShot(creak, SettingsMenu.GlobalSoundVolume);
        }
        else if (clickClip != null && audioSource != null)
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
        float dur = 1.05f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float smooth = Mathf.SmoothStep(0f, 1f, t);
            if (fadeOverlay != null) fadeOverlay.alpha = Mathf.Lerp(0f, 1f, smooth);
            if (bgmSource != null) bgmSource.volume = Mathf.Lerp(startBgmVol, 0f, smooth);
            yield return null;
        }

        if (fadeOverlay != null) fadeOverlay.alpha = 1f;
        if (bgmSource != null)
        {
            bgmSource.volume = 0f;
            bgmSource.Stop();
        }

        if (Application.CanStreamedLevelBeLoaded(GreenhouseInteriorController.SCENE_NAME))
        {
            SceneManager.LoadScene(GreenhouseInteriorController.SCENE_NAME);
        }
        else
        {
            Debug.LogWarning("[GreenhouseController] GreenhouseInteriorScene is not built or missing from Build Settings. Stop Play Mode or run Tools/Build Greenhouse Interior Scene in Unity.");
            isTransitioning = false;
            if (fadeOverlay != null)
            {
                fadeOverlay.alpha = 0f;
                fadeOverlay.blocksRaycasts = false;
                fadeOverlay.gameObject.SetActive(false);
            }
            EnsureGreenhouseBGM();
            EnterFreeView();
        }
    }

    public void OnLedgeClicked()
    {
        if (isFading || isTransitioning || !isFreeView || isInspecting) return;
        if ((bagMenu != null && bagMenu.IsOpen) || (notebookMenu != null && notebookMenu.IsOpen) || IsSettingsOpen()) return;
        currentInspectTarget = InspectTarget.Ledge;
        EnsureInspectActionBar();
        if (inspectActionBar != null) inspectActionBar.SetActive(!DoorUnbolted);
        Sprite sp = DoorUnbolted
            ? (blueFlowerSprite != null ? blueFlowerSprite : LoadResourceSprite("blue_flower_item"))
            : LoadResourceSprite("inspect_halo_glow");
        string msg = DoorUnbolted
            ? "The dried blue flower rests on the smooth stone ledge beside the open door."
            : "A small stone ledge beside the latch is worn smooth. A warm spot glows on the stone.";
        ShowInspectLine(sp, msg);
    }

    public void OnOpenBagForTargetClicked()
    {
        if (!isInspecting || bagMenu == null) return;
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
        if (currentInspectTarget == InspectTarget.Ledge && !DoorUnbolted && itemName == "Dried Blue Flower")
        {
            CompleteLedgePuzzle();
            feedbackMessage = "";
            return true;
        }

        feedbackMessage = "This item cannot be used on this specific item.";
        return false;
    }

    private void HandleBagDragHover(bool isDragging, string itemName, Vector2 screenPos)
    {
        if (!isDragging)
        {
            SetDragHoverHighlight(false);
            return;
        }
        bool overLedge = IsScreenPointOverHotspot(keyHotspotButton, screenPos, 28f);
        SetDragHoverHighlight(overLedge);
    }

    private bool HandleBagItemDroppedOnScreen(string itemName, Vector2 screenPos, out string feedbackMessage)
    {
        if (IsScreenPointOverHotspot(keyHotspotButton, screenPos, 28f))
        {
            if (!DoorUnbolted && itemName == "Dried Blue Flower")
            {
                CompleteLedgePuzzle();
                feedbackMessage = "";
                return true;
            }
            feedbackMessage = "This item cannot be used on this specific item.";
            return false;
        }

        if (IsScreenPointOverHotspot(caretakerSignHotspotButton, screenPos) ||
            IsScreenPointOverHotspot(padlockHotspotButton, screenPos) ||
            IsScreenPointOverHotspot(doorHotspotButton, screenPos))
        {
            feedbackMessage = "This item cannot be used on this specific item.";
            return false;
        }

        // Dropped on open sky/ground outside any object: return to bag silently
        feedbackMessage = "";
        return false;
    }

    private bool IsScreenPointOverHotspot(Button btn, Vector2 screenPos, float paddingPx = 0f)
    {
        if (btn == null || !btn.gameObject.activeInHierarchy) return false;
        RectTransform rt = btn.GetComponent<RectTransform>();
        if (rt == null) return false;
        if (paddingPx <= 0f)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null);
        }
        Vector3[] corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        return screenPos.x >= corners[0].x - paddingPx && screenPos.x <= corners[2].x + paddingPx &&
               screenPos.y >= corners[0].y - paddingPx && screenPos.y <= corners[2].y + paddingPx;
    }

    private void CompleteLedgePuzzle()
    {
        DoorUnbolted = true;

        AudioClip sfx = boltScrapeClip != null ? boltScrapeClip : Resources.Load<AudioClip>("bolt_scrape");
        if (sfx != null && audioSource != null)
        {
            audioSource.PlayOneShot(sfx, SettingsMenu.GlobalSoundVolume);
        }

        GameInventory.RemoveItem("Dried Blue Flower");
        if (bagMenu != null) bagMenu.RefreshBagUI();
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();

        ApplyDoorVisualState();

        if (inspectActionBar != null) inspectActionBar.SetActive(false);
        if (inspectModalCanvasGroup != null && inspectModalCanvasGroup.gameObject.activeSelf && inspectModalImage != null)
        {
            Sprite flowerSp = blueFlowerSprite != null ? blueFlowerSprite : LoadResourceSprite("blue_flower_item");
            if (flowerSp != null) inspectModalImage.sprite = flowerSp;
        }

        if (objectiveTrackerText != null)
        {
            objectiveTrackerText.text = "1/1";
            objectiveTrackerText.color = new Color(0.75f, 1f, 0.85f, 1f);
        }
        if (objectiveBodyText != null)
        {
            objectiveBodyText.text = "The bolt scrapes back from inside.";
        }
        if (checkAnimCoroutine != null) StopCoroutine(checkAnimCoroutine);
        checkAnimCoroutine = StartCoroutine(PlayCheckAnimationRoutine());
        FadeOutObjectivePromptToRight(1.5f);

        isInspecting = true;
        if (nextButton != null) nextButton.gameObject.SetActive(true);
        ShowTextLine("(The bolt scrapes back from inside. The greenhouse door swings open.)");
    }

    private void SetTabHighlights(bool active)
    {
        InteractableItemHighlight signHl = caretakerSignHotspotButton != null ? caretakerSignHotspotButton.GetComponent<InteractableItemHighlight>() : null;
        if (signHl != null) signHl.SetHighlight(active);

        InteractableItemHighlight lockHl = padlockHotspotButton != null ? padlockHotspotButton.GetComponent<InteractableItemHighlight>() : null;
        if (lockHl != null) lockHl.SetHighlight(active);

        InteractableItemHighlight ledgeHl = keyHotspotButton != null ? keyHotspotButton.GetComponent<InteractableItemHighlight>() : null;
        if (ledgeHl != null) ledgeHl.SetHighlight(active);

        if (doorTabHighlightImage != null)
        {
            doorTabHighlightImage.color = active ? new Color(1f, 0.92f, 0.55f, 0.16f) : new Color(1f, 0.92f, 0.55f, 0f);
        }
    }

    private void SetDragHoverHighlight(bool overLedge)
    {
        InteractableItemHighlight ledgeHl = keyHotspotButton != null ? keyHotspotButton.GetComponent<InteractableItemHighlight>() : null;
        if (ledgeHl != null) ledgeHl.SetHighlight(overLedge);
    }

    private Sprite GetCurrentPadlockSprite()
    {
        if (padlockUnlockedSprite != null) return padlockUnlockedSprite;
        Sprite sp = LoadResourceSprite("prop_open_padlock");
        if (sp != null) return sp;
        return padlockHotspotButton != null ? padlockHotspotButton.GetComponent<Image>()?.sprite : null;
    }

    private void ApplyPadlockHotspotSprite()
    {
        if (padlockHotspotButton == null) return;
        Sprite sp = GetCurrentPadlockSprite();
        Image img = padlockHotspotButton.GetComponent<Image>();
        if (img != null && sp != null) img.sprite = sp;
        InteractableItemHighlight hl = padlockHotspotButton.GetComponent<InteractableItemHighlight>();
        if (hl != null) hl.EnsureOverlay();
    }

    private void ApplyDoorVisualState()
    {
        if (DoorUnbolted)
        {
            Sprite openBg = openDoorBackgroundSprite != null ? openDoorBackgroundSprite : LoadResourceSprite("bg_greenhouse_exterior_open");
            if (backgroundImage != null && openBg != null)
            {
                backgroundImage.sprite = openBg;
            }
            if (doorHotspotButton != null)
            {
                RectTransform drt = doorHotspotButton.GetComponent<RectTransform>();
                if (drt != null)
                {
                    drt.anchorMin = new Vector2(0.642f, 0.170f);
                    drt.anchorMax = new Vector2(0.772f, 0.685f);
                    drt.offsetMin = Vector2.zero;
                    drt.offsetMax = Vector2.zero;
                }
                Image dImg = doorHotspotButton.GetComponent<Image>();
                if (dImg != null) dImg.raycastTarget = true;
                doorHotspotButton.gameObject.SetActive(true);
            }
            if (caretakerSignHotspotButton != null)
            {
                RectTransform rt = caretakerSignHotspotButton.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.656f, 0.526f);
                    rt.anchorMax = new Vector2(0.674f, 0.584f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    rt.localRotation = Quaternion.Euler(0f, 0f, -4f);
                }
                Image img = caretakerSignHotspotButton.GetComponent<Image>();
                if (img != null) img.preserveAspect = false;
                InteractableItemHighlight hl = caretakerSignHotspotButton.GetComponent<InteractableItemHighlight>();
                if (hl != null) hl.EnsureOverlay();
            }
            if (padlockHotspotButton != null)
            {
                RectTransform prt = padlockHotspotButton.GetComponent<RectTransform>();
                if (prt != null)
                {
                    prt.anchorMin = new Vector2(0.671f, 0.365f);
                    prt.anchorMax = new Vector2(0.685f, 0.402f);
                    prt.offsetMin = Vector2.zero;
                    prt.offsetMax = Vector2.zero;
                    prt.localRotation = Quaternion.Euler(0f, 0f, -4f);
                }
                padlockHotspotButton.gameObject.SetActive(true);
                ApplyPadlockHotspotSprite();
            }
            if (keyHotspotButton != null)
            {
                Sprite flowerSp = blueFlowerSprite != null ? blueFlowerSprite : LoadResourceSprite("blue_flower_item");
                Image kImg = keyHotspotButton.GetComponent<Image>();
                if (kImg != null && flowerSp != null)
                {
                    kImg.sprite = flowerSp;
                    kImg.color = new Color(0.76f, 0.78f, 0.80f, 0.96f);
                }
                RectTransform krt = keyHotspotButton.GetComponent<RectTransform>();
                if (krt != null)
                {
                    krt.localRotation = Quaternion.Euler(0f, 0f, 12f);
                }
                InteractableItemHighlight kHl = keyHotspotButton.GetComponent<InteractableItemHighlight>();
                if (kHl != null) kHl.EnsureOverlay();
            }
            if (keyGoldGlow != null)
            {
                keyGoldGlow.color = new Color(1f, 0.85f, 0.30f, 0f);
            }
        }
    }

    private void EnsureInspectActionBar()
    {
        if (inspectModalCanvasGroup == null) return;
        Transform existing = inspectModalCanvasGroup.transform.Find("InspectActionBar");
        if (existing != null)
        {
            inspectActionBar = existing.gameObject;
            return;
        }

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        inspectActionBar = new GameObject("InspectActionBar", typeof(RectTransform));
        inspectActionBar.transform.SetParent(inspectModalCanvasGroup.transform, false);
        inspectActionBar.transform.SetAsLastSibling();

        RectTransform barRect = inspectActionBar.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0.41f, 0.308f);
        barRect.anchorMax = new Vector2(0.59f, 0.368f);
        barRect.offsetMin = Vector2.zero;
        barRect.offsetMax = Vector2.zero;

        GameObject bObj = new GameObject("OpenBagButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
        bObj.transform.SetParent(inspectActionBar.transform, false);
        RectTransform br = bObj.GetComponent<RectTransform>();
        br.anchorMin = Vector2.zero;
        br.anchorMax = Vector2.one;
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
        tmp.text = "Open Bag";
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
        btn.onClick.AddListener(OnOpenBagForTargetClicked);

        inspectActionBar.SetActive(false);
    }

    private void EnsureObjectivePromptBox()
    {
        Transform existing = transform.Find("GreenhouseObjectivePrompt");
        if (existing != null)
        {
            objectivePromptRect = existing.GetComponent<RectTransform>();
            objectivePromptCg = existing.GetComponent<CanvasGroup>();
            return;
        }

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        Sprite frameSprite = LoadResourceSprite("tutorial_prompt_frame");

        GameObject boxObj = new GameObject("GreenhouseObjectivePrompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        boxObj.transform.SetParent(transform, false);
        Transform fadeTf = transform.Find("BlackFadeOverlay");
        if (fadeTf != null)
        {
            boxObj.transform.SetSiblingIndex(fadeTf.GetSiblingIndex());
        }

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
            bgImg.type = Image.Type.Simple;
            bgImg.preserveAspect = true;
            bgImg.color = Color.white;
        }
        else
        {
            bgImg.color = new Color(0.58f, 0.34f, 0.40f, 0.96f);
        }
        bgImg.raycastTarget = false;

        objectivePromptCg = boxObj.GetComponent<CanvasGroup>();
        objectivePromptCg.alpha = 0f;
        objectivePromptCg.interactable = false;
        objectivePromptCg.blocksRaycasts = false;

        GameObject titleObj = new GameObject("TitleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        titleObj.transform.SetParent(boxObj.transform, false);
        RectTransform tr = titleObj.GetComponent<RectTransform>();
        tr.anchorMin = new Vector2(0.158f, 0.650f);
        tr.anchorMax = new Vector2(0.600f, 0.760f);
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;

        objectiveTitleText = titleObj.GetComponent<TextMeshProUGUI>();
        objectiveTitleText.text = "ITEM TUTORIAL 2: Use an item";
        if (font != null) objectiveTitleText.font = font;
        objectiveTitleText.fontSize = 18;
        objectiveTitleText.fontStyle = FontStyles.Bold;
        objectiveTitleText.alignment = TextAlignmentOptions.MidlineLeft;
        objectiveTitleText.color = new Color(1f, 0.94f, 0.76f, 1f);
        objectiveTitleText.raycastTarget = false;
        Outline titleShadow = titleObj.AddComponent<Outline>();
        titleShadow.effectColor = new Color(0.32f, 0.12f, 0.16f, 0.92f);
        titleShadow.effectDistance = new Vector2(1.2f, -1.2f);

        GameObject bodyObj = new GameObject("BodyText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        bodyObj.transform.SetParent(boxObj.transform, false);
        RectTransform br = bodyObj.GetComponent<RectTransform>();
        br.anchorMin = new Vector2(0.075f, 0.365f);
        br.anchorMax = new Vector2(0.895f, 0.605f);
        br.offsetMin = Vector2.zero;
        br.offsetMax = Vector2.zero;

        objectiveBodyText = bodyObj.GetComponent<TextMeshProUGUI>();
        objectiveBodyText.text = "Drag an item from your bag onto a glowing spot to use it. Hold Tab to see every spot on screen.";
        if (font != null) objectiveBodyText.font = font;
        objectiveBodyText.fontSize = 18;
        objectiveBodyText.fontStyle = FontStyles.Bold;
        objectiveBodyText.textWrappingMode = TextWrappingModes.Normal;
        objectiveBodyText.alignment = TextAlignmentOptions.TopLeft;
        objectiveBodyText.color = Color.white;
        objectiveBodyText.raycastTarget = false;
        Outline bodyShadow = bodyObj.AddComponent<Outline>();
        bodyShadow.effectColor = new Color(0.28f, 0.12f, 0.16f, 0.95f);
        bodyShadow.effectDistance = new Vector2(1.2f, -1.2f);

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

        objectiveTrackerText = trackerObj.GetComponent<TextMeshProUGUI>();
        objectiveTrackerText.text = "0/1";
        if (font != null) objectiveTrackerText.font = font;
        objectiveTrackerText.fontSize = 15;
        objectiveTrackerText.fontStyle = FontStyles.Bold;
        objectiveTrackerText.alignment = TextAlignmentOptions.Center;
        objectiveTrackerText.color = Color.white;
        objectiveTrackerText.raycastTarget = false;

        GameObject checkObj = new GameObject("CheckBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        checkObj.transform.SetParent(boxObj.transform, false);
        objectiveCheckBadge = checkObj.GetComponent<RectTransform>();
        objectiveCheckBadge.anchorMin = new Vector2(0.900f, 0.292f);
        objectiveCheckBadge.anchorMax = new Vector2(0.900f, 0.292f);
        objectiveCheckBadge.pivot = new Vector2(0.5f, 0.5f);
        objectiveCheckBadge.anchoredPosition = Vector2.zero;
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
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = Mathf.SmoothStep(0f, 1f, t);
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
        float badgeDur = 0.28f;
        while (elapsed < badgeDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / badgeDur);
            float s = t < 0.65f
                ? Mathf.Lerp(0f, 1.32f, Mathf.SmoothStep(0f, 1f, t / 0.65f))
                : Mathf.Lerp(1.32f, 1f, Mathf.SmoothStep(0f, 1f, (t - 0.65f) / 0.35f));
            objectiveCheckBadge.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        objectiveCheckBadge.localScale = Vector3.one;

        elapsed = 0f;
        float tickDur = 0.14f;
        while (elapsed < tickDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / tickDur);
            if (objectiveTickShort != null) objectiveTickShort.localScale = new Vector3(t, 1f, 1f);
            yield return null;
        }
        if (objectiveTickShort != null) objectiveTickShort.localScale = Vector3.one;

        elapsed = 0f;
        while (elapsed < tickDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / tickDur);
            if (objectiveTickLong != null) objectiveTickLong.localScale = new Vector3(t, 1f, 1f);
            yield return null;
        }
        if (objectiveTickLong != null) objectiveTickLong.localScale = Vector3.one;
        checkAnimCoroutine = null;
    }

    private static Sprite LoadResourceSprite(string resourceName)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourceName);
        Sprite sp = Resources.Load<Sprite>(resourceName);
        if (sp != null && (tex == null || sp.rect.width >= tex.width * 0.65f)) return sp;
        if (tex != null) return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return sp;
    }

    private void ShowInspectLine(Sprite previewSprite, string text)
    {
        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        isInspecting = true;
        if (inspectModalImage != null && previewSprite != null)
        {
            inspectModalImage.sprite = previewSprite;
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
        ShowTextLine(text);
    }

    public void CloseInspectModal()
    {
        if (!isInspecting) return;
        if (bagMenu != null && bagMenu.IsOpen) return;
        if (isTyping)
        {
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            dialogueText.text = activeLine;
            isTyping = false;
            return;
        }
        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }
        isInspecting = false;
        currentInspectTarget = InspectTarget.None;
        if (inspectActionBar != null) inspectActionBar.SetActive(false);
        if (inspectModalCanvasGroup != null)
        {
            inspectModalCanvasGroup.interactable = false;
            inspectModalCanvasGroup.blocksRaycasts = false;
            if (inspectFadeCoroutine != null) StopCoroutine(inspectFadeCoroutine);
            inspectFadeCoroutine = StartCoroutine(FadeCanvasGroupRoutine(inspectModalCanvasGroup, 0f, 0.18f, true));
        }
        EnterFreeView();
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

    public void OnBackToGroundsClicked()
    {
        if (isFading || isTransitioning || !isFreeView || isInspecting) return;
        if ((bagMenu != null && bagMenu.IsOpen) || (notebookMenu != null && notebookMenu.IsOpen) || IsSettingsOpen()) return;
        StartCoroutine(TransitionBackToGroundsRoutine());
    }

    private void EnsureGreenhouseBGM()
    {
        if (bgmClip == null)
        {
            bgmClip = Resources.Load<AudioClip>("greenhouse_bgm");
        }
        if (bgmSource == null)
        {
            GameObject bgmObj = GameObject.Find("BGM");
            if (bgmObj == null)
            {
                bgmObj = new GameObject("BGM", typeof(AudioSource));
            }
            bgmSource = bgmObj.GetComponent<AudioSource>();
            if (bgmSource == null)
            {
                bgmSource = bgmObj.AddComponent<AudioSource>();
            }
        }
        if (bgmSource != null && bgmClip != null)
        {
            bgmSource.spatialBlend = 0f;
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;
            float targetVol = PlayerPrefs.GetFloat("BGM_Volume", 0.8f);
            if (bgmSource.clip != bgmClip || !bgmSource.isPlaying)
            {
                bgmSource.clip = bgmClip;
                bgmSource.volume = 0f;
                bgmSource.Play();
                StartCoroutine(FadeAudioSourceRoutine(bgmSource, 0f, targetVol, 1.1f));
            }
            else
            {
                bgmSource.volume = targetVol;
            }
        }
    }

    private IEnumerator FadeAudioSourceRoutine(AudioSource src, float fromVol, float toVol, float duration)
    {
        if (src == null) yield break;
        float elapsed = 0f;
        while (elapsed < duration && !isTransitioning)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float liveTarget = PlayerPrefs.GetFloat("BGM_Volume", toVol);
            src.volume = Mathf.Lerp(fromVol, liveTarget, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        if (!isTransitioning && src != null)
        {
            src.volume = PlayerPrefs.GetFloat("BGM_Volume", toVol);
        }
    }

    private IEnumerator TransitionBackToGroundsRoutine()
    {
        isTransitioning = true;
        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        float startBgmVol = bgmSource != null ? bgmSource.volume : 0f;
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.blocksRaycasts = true;
            float elapsed = 0f;
            float dur = 0.65f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
                fadeOverlay.alpha = Mathf.Lerp(0f, 1f, t);
                if (bgmSource != null) bgmSource.volume = Mathf.Lerp(startBgmVol, 0f, t);
                yield return null;
            }
            fadeOverlay.alpha = 1f;
        }
        if (bgmSource != null) bgmSource.Stop();

        SchoolGroundsController.ReturningFromGreenhouse = true;
        if (Application.CanStreamedLevelBeLoaded("SchoolGroundsScene"))
        {
            SceneManager.LoadScene("SchoolGroundsScene");
        }
    }

    private void ShowLine(int idx)
    {
        ShowTextLine(lines[idx], speakers[idx]);
    }

    private void ShowTextLine(string text, string sp = "")
    {
        activeLine = text;
        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        if (backToGroundsButton != null) backToGroundsButton.gameObject.SetActive(false);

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
        typingCoroutine = StartCoroutine(TypeRoutine(text));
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
}
