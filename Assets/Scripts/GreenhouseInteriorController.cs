using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GreenhouseInteriorController : MonoBehaviour
{
    public const string SCENE_NAME = "GreenhouseInteriorScene";
    public const string FLAG_PLAYER_HESITANT = "PLAYER_HESITANT";
    public const string FLAG_ELARA_PORTRAIT = "ELARA_PORTRAIT";
    public const string PREF_ADRIAN_TRUST = "ADRIAN_TRUST";

    private enum FlowPhase
    {
        Beat4Intro,
        Beat4ChoiceReply,
        Scene0Intro,
        Scene0ChoiceReply,
        Scene0FreeView,
        Scene0Inspecting
    }

    private enum AdrianExpr
    {
        Keep,
        Hidden,
        Neutral,
        Gentle,
        Tense,
        Awkward
    }

    private struct DialogueStep
    {
        public string speaker;
        public string text;
        public AdrianExpr expr;
        public bool adrianTalking;
        public bool flinch;

        public DialogueStep(string speaker, string text, AdrianExpr expr = AdrianExpr.Keep, bool adrianTalking = true, bool flinch = false)
        {
            this.speaker = speaker;
            this.text = text;
            this.expr = expr;
            this.adrianTalking = adrianTalking;
            this.flinch = flinch;
        }
    }

    [Header("Scene Backgrounds")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Sprite backViewBackgroundSprite;
    [SerializeField] private Sprite interiorDuskBackgroundSprite;

    [Header("Adrian Portrait")]
    [SerializeField] private Image adrianSpriteImage;
    [SerializeField] private Sprite adrianNeutralSprite;
    [SerializeField] private Sprite adrianGentleSprite;
    [SerializeField] private Sprite adrianTenseSprite;
    [SerializeField] private Sprite adrianAwkwardSprite;

    [Header("UI & Dialogue")]
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private GameObject speakerPlateObject;
    [SerializeField] private TextMeshProUGUI speakerNameText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private Button nextButton;

    [Header("Free-Look Hotspots (BG04)")]
    [SerializeField] private Button adrianHotspotButton;
    [SerializeField] private Button looseGlassHotspotButton;
    [SerializeField] private Button deadFlowersHotspotButton;
    [SerializeField] private Button backOutsideButton;
    [SerializeField] private Image adrianTabHighlight;
    [SerializeField] private Image looseGlassTabHighlight;
    [SerializeField] private Image deadFlowersTabHighlight;

    [Header("Menus & Audio")]
    [SerializeField] private Button settingsIconButton;
    [SerializeField] private SettingsMenu settingsMenu;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioClip bgmClip;
    [SerializeField] private float typingSpeed = 0.032f;

    public static void ResetChapter1Flags()
    {
        PlayerPrefs.SetInt(FLAG_PLAYER_HESITANT, 0);
        PlayerPrefs.SetInt(FLAG_ELARA_PORTRAIT, 0);
        PlayerPrefs.SetInt(PREF_ADRIAN_TRUST, 2);
        PlayerPrefs.Save();
    }

    private FlowPhase currentPhase = FlowPhase.Beat4Intro;
    private readonly List<DialogueStep> queue = new List<DialogueStep>();
    private int queueIndex = 0;

    private bool isTyping = false;
    private bool isFading = true;
    private bool isTransitioning = false;
    private bool wasTabHeld = false;
    private string activeLine = "";

    private Coroutine typingCoroutine;
    private Coroutine flinchCoroutine;
    private Coroutine uiFadeCoroutine;
    private Coroutine adrianFadeCoroutine;
    private Coroutine adrianPopCoroutine;
    private Vector2 adrianBasePos;
    private SceneBagMenu bagMenu;
    private NotebookMenu notebookMenu;
    private DialogueChoiceUI choiceUI;

    private void Start()
    {
        if (backViewBackgroundSprite == null) backViewBackgroundSprite = LoadResourceSprite("bg_greenhouse_interior_back");
        if (interiorDuskBackgroundSprite == null) interiorDuskBackgroundSprite = LoadResourceSprite("bg_greenhouse_interior");
        if (adrianNeutralSprite == null) adrianNeutralSprite = LoadResourceSprite("adrian_neutral");
        if (adrianGentleSprite == null) adrianGentleSprite = LoadResourceSprite("adrian_gentle");
        if (adrianTenseSprite == null) adrianTenseSprite = LoadResourceSprite("adrian_tense");
        if (adrianAwkwardSprite == null) adrianAwkwardSprite = LoadResourceSprite("adrian_awkward");

        if (backgroundImage != null && backViewBackgroundSprite != null)
        {
            backgroundImage.sprite = backViewBackgroundSprite;
        }

        if (adrianSpriteImage != null)
        {
            adrianBasePos = adrianSpriteImage.rectTransform.anchoredPosition;
            adrianSpriteImage.gameObject.SetActive(false);
        }

        if (!PlayerPrefs.HasKey(PREF_ADRIAN_TRUST))
        {
            PlayerPrefs.SetInt(PREF_ADRIAN_TRUST, 2);
        }

        if (nextButton != null)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(OnAdvanceClicked);
        }

        WireHotspot(adrianHotspotButton, OnAdrianClicked);
        WireHotspot(looseGlassHotspotButton, OnLooseGlassClicked);
        WireHotspot(deadFlowersHotspotButton, OnDeadFlowersClicked);
        WireHotspot(backOutsideButton, OnBackOutsideClicked);
        SetHotspotsActive(false);
        SetTabHighlights(false);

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

        EnsureInteriorBGM();

        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        StartCoroutine(FadeInBeat4Routine());
    }

    private void WireHotspot(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
        btn.gameObject.SetActive(false);
    }

    private void SetHotspotsActive(bool active)
    {
        if (adrianHotspotButton != null) adrianHotspotButton.gameObject.SetActive(active);
        if (looseGlassHotspotButton != null) looseGlassHotspotButton.gameObject.SetActive(active);
        if (deadFlowersHotspotButton != null) deadFlowersHotspotButton.gameObject.SetActive(active);
        if (backOutsideButton != null) backOutsideButton.gameObject.SetActive(active);
        if (!active) SetTabHighlights(false);
    }

    private void SetTabHighlights(bool active)
    {
        Color c = active ? new Color(1f, 0.92f, 0.55f, 0.20f) : new Color(1f, 0.92f, 0.55f, 0f);
        if (adrianTabHighlight != null) adrianTabHighlight.color = c;
        if (looseGlassTabHighlight != null) looseGlassTabHighlight.color = c;
        if (deadFlowersTabHighlight != null) deadFlowersTabHighlight.color = c;
    }

    private void EnsureInteriorBGM()
    {
        if (bgmSource == null)
        {
            GameObject bgmObj = GameObject.Find("BGM");
            if (bgmObj == null)
            {
                bgmObj = new GameObject("BGM", typeof(AudioSource));
            }
            bgmSource = bgmObj.GetComponent<AudioSource>();
            if (bgmSource == null) bgmSource = bgmObj.AddComponent<AudioSource>();
        }

        if (bgmClip == null)
        {
            bgmClip = Resources.Load<AudioClip>("interior_piano_bgm");
        }

        if (bgmSource != null && bgmClip != null)
        {
            bgmSource.spatialBlend = 0f;
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;
            bgmSource.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("BGM_Volume", 0.8f) * 0.72f);
            if (!bgmSource.isPlaying)
            {
                bgmSource.Play();
            }
        }
    }

    private IEnumerator FadeInBeat4Routine()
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
        StartBeat4Queue();
    }

    private void StartBeat4Queue()
    {
        currentPhase = FlowPhase.Beat4Intro;
        queue.Clear();
        queue.Add(new DialogueStep("", "(Inside, rows of dead blue flowers line the benches, brittle and grey-blue in the last light. Adrian sits with his back to you.)", AdrianExpr.Hidden));
        queue.Add(new DialogueStep("ADRIAN", "You came.", AdrianExpr.Hidden));
        queueIndex = 0;
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
        if (nextButton != null) nextButton.gameObject.SetActive(true);
        ShowCurrentStep();
    }

    private void ShowBeat4Choice()
    {
        if (nextButton != null) nextButton.gameObject.SetActive(false);
        choiceUI.ShowChoices(
            "HOW DO YOU ANSWER?",
            new[]
            {
                "Of course I came.",
                "I almost didn't."
            },
            OnBeat4ChoiceSelected
        );
    }

    private void OnBeat4ChoiceSelected(int optionIndex)
    {
        currentPhase = FlowPhase.Beat4ChoiceReply;
        queue.Clear();
        if (optionIndex == 0)
        {
            PlayerPrefs.SetInt(FLAG_PLAYER_HESITANT, 0);
            PlayerPrefs.Save();
            queue.Add(new DialogueStep("YOU", "Of course I came.", AdrianExpr.Hidden));
            queue.Add(new DialogueStep("ADRIAN", "...Thank you.", AdrianExpr.Hidden));
        }
        else
        {
            PlayerPrefs.SetInt(FLAG_PLAYER_HESITANT, 1);
            PlayerPrefs.Save();
            queue.Add(new DialogueStep("YOU", "I almost didn't.", AdrianExpr.Hidden));
            queue.Add(new DialogueStep("ADRIAN", "But you're here.", AdrianExpr.Hidden));
        }
        queue.Add(new DialogueStep("ADRIAN", "Sit down. Watch the glass, though. Half of it's loose.", AdrianExpr.Hidden));

        queueIndex = 0;
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
        if (nextButton != null) nextButton.gameObject.SetActive(true);
        ShowCurrentStep();
    }

    private IEnumerator TransitionBeat4ToScene0Routine()
    {
        isTransitioning = true;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (nextButton != null) nextButton.gameObject.SetActive(false);

        // "(Hold on the greenhouse for three seconds. Slow fade to the next scene.)"
        yield return new WaitForSecondsRealtime(3.0f);

        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.blocksRaycasts = true;
            float elapsed = 0f;
            float dur = 1.45f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeOverlay.alpha = Mathf.Lerp(0f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur)));
                yield return null;
            }
            fadeOverlay.alpha = 1f;
        }

        // Switch to Scene 0: The Greenhouse, One Year Later (3:00) — keep Adrian hidden until Scene 0 DialogueBox opens so both appear together
        if (backgroundImage != null && interiorDuskBackgroundSprite != null)
        {
            backgroundImage.sprite = interiorDuskBackgroundSprite;
        }
        ApplyAdrianExpression(AdrianExpr.Hidden);

        if (fadeOverlay != null)
        {
            float elapsed = 0f;
            float dur = 1.35f;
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

        isTransitioning = false;
        StartScene0Queue();
    }

    private void StartScene0Queue()
    {
        currentPhase = FlowPhase.Scene0Intro;
        queue.Clear();
        queue.Add(new DialogueStep("ADRIAN", "You really want the whole thing? Every hour?", AdrianExpr.Tense));
        queue.Add(new DialogueStep("ADRIAN", "It was October 14th. The winter festival. Cold enough to see your breath, and Elara was already smiling like nothing in the world could touch her.", AdrianExpr.Gentle));
        queue.Add(new DialogueStep("ADRIAN", "Fine. I'll tell it. But you stop me if something doesn't add up.", AdrianExpr.Neutral));
        queueIndex = 0;
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
        if (nextButton != null) nextButton.gameObject.SetActive(true);
        ShowCurrentStep();
    }

    private void ShowScene0Choice()
    {
        if (nextButton != null) nextButton.gameObject.SetActive(false);
        choiceUI.ShowChoices(
            "HOW SHOULD HE TELL IT?",
            new[]
            {
                "Everything. Don't skip anything.",
                "Start with Elara. What was she like?"
            },
            OnScene0ChoiceSelected
        );
    }

    private void OnScene0ChoiceSelected(int optionIndex)
    {
        currentPhase = FlowPhase.Scene0ChoiceReply;
        queue.Clear();
        if (optionIndex == 0)
        {
            int trust = Mathf.Clamp(PlayerPrefs.GetInt(PREF_ADRIAN_TRUST, 2) + 1, 0, 5);
            PlayerPrefs.SetInt(PREF_ADRIAN_TRUST, trust);
            PlayerPrefs.SetInt(FLAG_ELARA_PORTRAIT, 0);
            PlayerPrefs.Save();

            queue.Add(new DialogueStep("YOU", "Everything. Don't skip anything.", AdrianExpr.Keep, adrianTalking: false));
            queue.Add(new DialogueStep("ADRIAN", "...Everything. Right.", AdrianExpr.Tense, adrianTalking: true, flinch: true));
        }
        else
        {
            PlayerPrefs.SetInt(FLAG_ELARA_PORTRAIT, 1);
            PlayerPrefs.Save();

            queue.Add(new DialogueStep("YOU", "Start with Elara. What was she like?", AdrianExpr.Keep, adrianTalking: false));
            queue.Add(new DialogueStep("ADRIAN", "Kind. Too warm for a place as guarded as this school.", AdrianExpr.Gentle, adrianTalking: true));
            queue.Add(new DialogueStep("ADRIAN", "If someone forgot a coat before rehearsal, she'd drop hers over their shoulders and swear she wasn't cold.", AdrianExpr.Gentle, adrianTalking: true));
            queue.Add(new DialogueStep("ADRIAN", "She kept pressed blue forget-me-nots in her notebook. Said if she handed one out, nobody had to stand alone.", AdrianExpr.Awkward, adrianTalking: true));
        }

        queueIndex = 0;
        if (notebookMenu != null) notebookMenu.RefreshNotebookUI();
        if (nextButton != null) nextButton.gameObject.SetActive(true);
        ShowCurrentStep();
    }

    private void EnterFreeView()
    {
        currentPhase = FlowPhase.Scene0FreeView;
        ApplyAdrianExpression(AdrianExpr.Neutral);
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (nextButton != null) nextButton.gameObject.SetActive(false);
        SetHotspotsActive(true);
    }

    private void Update()
    {
        if (isFading || isTransitioning) return;
        bool settingsOpen = IsSettingsOpen();

        bool tabHeld = false;
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null)
        {
            tabHeld = UnityEngine.InputSystem.Keyboard.current.tabKey.isPressed;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        tabHeld = Input.GetKey(KeyCode.Tab);
#endif
        bool canTab = currentPhase == FlowPhase.Scene0FreeView && !settingsOpen &&
                      (bagMenu == null || !bagMenu.IsOpen) &&
                      (notebookMenu == null || !notebookMenu.IsOpen) &&
                      (choiceUI == null || !choiceUI.IsOpen);
        bool activeTab = tabHeld && canTab;
        if (activeTab != wasTabHeld)
        {
            wasTabHeld = activeTab;
            SetTabHighlights(activeTab);
        }

        if (currentPhase == FlowPhase.Scene0FreeView) return;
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
        if (currentPhase == FlowPhase.Scene0FreeView) return;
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

        if (queueIndex < queue.Count - 1)
        {
            queueIndex++;
            ShowCurrentStep();
            return;
        }

        // End of current queue
        switch (currentPhase)
        {
            case FlowPhase.Beat4Intro:
                ShowBeat4Choice();
                break;
            case FlowPhase.Beat4ChoiceReply:
                StartCoroutine(TransitionBeat4ToScene0Routine());
                break;
            case FlowPhase.Scene0Intro:
                ShowScene0Choice();
                break;
            case FlowPhase.Scene0ChoiceReply:
                StartCoroutine(TransitionScene0ToClassroomRoutine());
                break;
            case FlowPhase.Scene0Inspecting:
                EnterFreeView();
                break;
        }
    }

    private IEnumerator TransitionScene0ToClassroomRoutine()
    {
        isTransitioning = true;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (nextButton != null) nextButton.gameObject.SetActive(false);

        float startBgmVol = bgmSource != null ? bgmSource.volume : 0f;
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.blocksRaycasts = true;
        }

        float elapsed = 0f;
        float dur = 1.25f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float s = Mathf.SmoothStep(0f, 1f, t);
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

        if (Application.CanStreamedLevelBeLoaded(ClassroomController.SCENE_NAME))
        {
            SceneManager.LoadScene(ClassroomController.SCENE_NAME);
        }
        else
        {
            Debug.LogWarning("[GreenhouseInteriorController] ClassroomScene is not built or missing from Build Settings.");
            isTransitioning = false;
            if (fadeOverlay != null)
            {
                fadeOverlay.alpha = 0f;
                fadeOverlay.blocksRaycasts = false;
                fadeOverlay.gameObject.SetActive(false);
            }
            EnsureInteriorBGM();
            EnterFreeView();
        }
    }

    public void OnAdrianClicked()
    {
        StartFreeViewInspect(
            "ADRIAN",
            "Classroom, that morning. Elara was already in her seat before the bell.",
            AdrianExpr.Gentle
        );
    }

    public void OnLooseGlassClicked()
    {
        StartFreeViewInspect(
            "",
            "Half the glass panes overhead have worked loose in their putty. One sharp gust feels like enough to rattle them free.",
            AdrianExpr.Keep
        );
    }

    public void OnDeadFlowersClicked()
    {
        StartFreeViewInspect(
            "",
            "Rows of dead forget-me-nots line the benches, brittle and grey-blue in the last light.",
            AdrianExpr.Keep
        );
    }

    private void StartFreeViewInspect(string speaker, string text, AdrianExpr expr)
    {
        if (isFading || isTransitioning || currentPhase != FlowPhase.Scene0FreeView) return;
        if (bagMenu != null && bagMenu.IsOpen) return;
        if (notebookMenu != null && notebookMenu.IsOpen) return;
        if (choiceUI != null && choiceUI.IsOpen) return;
        if (IsSettingsOpen()) return;

        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        currentPhase = FlowPhase.Scene0Inspecting;
        SetHotspotsActive(false);
        if (nextButton != null) nextButton.gameObject.SetActive(true);
        queue.Clear();
        queue.Add(new DialogueStep(speaker, text, expr));
        queueIndex = 0;
        ShowCurrentStep();
    }

    public void OnBackOutsideClicked()
    {
        if (isFading || isTransitioning || currentPhase != FlowPhase.Scene0FreeView) return;
        if (bagMenu != null && bagMenu.IsOpen) return;
        if (notebookMenu != null && notebookMenu.IsOpen) return;
        if (choiceUI != null && choiceUI.IsOpen) return;
        if (IsSettingsOpen()) return;
        StartCoroutine(TransitionBackToExteriorRoutine());
    }

    private IEnumerator TransitionBackToExteriorRoutine()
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
        }

        float elapsed = 0f;
        float dur = 0.65f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float s = Mathf.SmoothStep(0f, 1f, t);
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

        if (Application.CanStreamedLevelBeLoaded(GreenhouseController.SCENE_NAME))
        {
            SceneManager.LoadScene(GreenhouseController.SCENE_NAME);
        }
        else
        {
            isTransitioning = false;
        }
    }

    private void ShowCurrentStep()
    {
        if (queueIndex < 0 || queueIndex >= queue.Count) return;
        DialogueStep step = queue[queueIndex];

        if (step.expr != AdrianExpr.Keep)
        {
            ApplyAdrianExpression(step.expr);
        }
        if (adrianSpriteImage != null && adrianSpriteImage.gameObject.activeSelf)
        {
            if (adrianPopCoroutine != null)
            {
                StopCoroutine(adrianPopCoroutine);
                adrianPopCoroutine = null;
            }
            adrianSpriteImage.color = step.adrianTalking
                ? Color.white
                : new Color(0.64f, 0.66f, 0.72f, 1f);
            if (!step.flinch)
            {
                adrianSpriteImage.rectTransform.anchoredPosition = adrianBasePos;
                if (step.adrianTalking)
                {
                    adrianPopCoroutine = StartCoroutine(PlayAdrianSpeakPopRoutine());
                }
                else
                {
                    adrianSpriteImage.rectTransform.localScale = Vector3.one;
                }
            }
        }
        if (step.flinch && adrianSpriteImage != null && adrianSpriteImage.gameObject.activeInHierarchy)
        {
            if (flinchCoroutine != null) StopCoroutine(flinchCoroutine);
            flinchCoroutine = StartCoroutine(PlayAdrianFlinchRoutine());
        }

        if (dialoguePanel != null)
        {
            bool wasHidden = !dialoguePanel.activeSelf;
            dialoguePanel.SetActive(true);
            if (wasHidden)
            {
                if (uiFadeCoroutine != null) StopCoroutine(uiFadeCoroutine);
                uiFadeCoroutine = StartCoroutine(FadeInBoxRoutine());
            }
            else
            {
                CanvasGroup bcg = dialoguePanel.GetComponent<CanvasGroup>();
                if (bcg != null) bcg.alpha = 1f;
            }
        }

        string sp = step.speaker;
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
        activeLine = step.text;
        typingCoroutine = StartCoroutine(TypeRoutine(step.text));
    }

    private IEnumerator FadeInBoxRoutine()
    {
        CanvasGroup boxCg = dialoguePanel != null ? dialoguePanel.GetComponent<CanvasGroup>() : null;
        if (boxCg == null && dialoguePanel != null) boxCg = dialoguePanel.AddComponent<CanvasGroup>();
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

    private void ApplyAdrianExpression(AdrianExpr expr)
    {
        if (adrianSpriteImage == null || expr == AdrianExpr.Keep) return;

        if (adrianFadeCoroutine != null)
        {
            StopCoroutine(adrianFadeCoroutine);
            adrianFadeCoroutine = null;
        }

        CanvasGroup cg = adrianSpriteImage.GetComponent<CanvasGroup>();
        if (cg == null) cg = adrianSpriteImage.gameObject.AddComponent<CanvasGroup>();

        if (expr == AdrianExpr.Hidden)
        {
            if (!adrianSpriteImage.gameObject.activeInHierarchy || cg.alpha <= 0.01f)
            {
                cg.alpha = 0f;
                adrianSpriteImage.gameObject.SetActive(false);
                return;
            }
            adrianFadeCoroutine = StartCoroutine(FadeAdrianRoutine(cg, 0f, 0.20f, deactivateOnZero: true));
            return;
        }

        bool wasActive = adrianSpriteImage.gameObject.activeSelf;
        Sprite target = adrianNeutralSprite;
        switch (expr)
        {
            case AdrianExpr.Gentle: target = adrianGentleSprite ?? adrianNeutralSprite; break;
            case AdrianExpr.Tense: target = adrianTenseSprite ?? adrianNeutralSprite; break;
            case AdrianExpr.Awkward: target = adrianAwkwardSprite ?? adrianNeutralSprite; break;
            default: target = adrianNeutralSprite; break;
        }

        if (target != null) adrianSpriteImage.sprite = target;
        adrianSpriteImage.preserveAspect = true;
        adrianSpriteImage.color = Color.white;
        adrianSpriteImage.gameObject.SetActive(true);

        if (!wasActive || cg.alpha < 0.05f)
        {
            cg.alpha = 0f;
            adrianFadeCoroutine = StartCoroutine(FadeAdrianRoutine(cg, 1f, 0.22f, deactivateOnZero: false));
        }
        else if (cg.alpha < 0.99f)
        {
            adrianFadeCoroutine = StartCoroutine(FadeAdrianRoutine(cg, 1f, 0.16f, deactivateOnZero: false));
        }
    }

    private IEnumerator FadeAdrianRoutine(CanvasGroup cg, float targetAlpha, float duration, bool deactivateOnZero)
    {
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
        if (deactivateOnZero && targetAlpha <= 0.01f && adrianSpriteImage != null)
        {
            adrianSpriteImage.gameObject.SetActive(false);
        }
        adrianFadeCoroutine = null;
    }

    private IEnumerator PlayAdrianSpeakPopRoutine()
    {
        if (adrianSpriteImage == null) yield break;
        RectTransform rt = adrianSpriteImage.rectTransform;
        float dur = 0.18f;
        float upPhase = 0.40f;
        float elapsed = 0f;
        Vector3 startScale = new Vector3(0.97f, 0.97f, 1f);
        Vector3 peakScale = new Vector3(1.068f, 1.068f, 1f);
        Vector3 endScale = new Vector3(1.025f, 1.025f, 1f);

        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            if (t < upPhase)
            {
                float s = Mathf.SmoothStep(0f, 1f, t / upPhase);
                rt.localScale = Vector3.Lerp(startScale, peakScale, s);
                rt.anchoredPosition = adrianBasePos + new Vector2(0f, Mathf.Lerp(0f, 9f, s));
            }
            else
            {
                float s = Mathf.SmoothStep(0f, 1f, (t - upPhase) / (1f - upPhase));
                rt.localScale = Vector3.Lerp(peakScale, endScale, s);
                rt.anchoredPosition = adrianBasePos + new Vector2(0f, Mathf.Lerp(9f, 0f, s));
            }
            yield return null;
        }

        rt.localScale = endScale;
        rt.anchoredPosition = adrianBasePos;
        adrianPopCoroutine = null;
    }

    private IEnumerator PlayAdrianFlinchRoutine()
    {
        RectTransform rt = adrianSpriteImage.rectTransform;
        float elapsed = 0f;
        float dur = 0.22f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float dip = Mathf.Sin(t * Mathf.PI);
            rt.anchoredPosition = adrianBasePos + new Vector2(0f, -10f * dip);
            yield return null;
        }
        rt.anchoredPosition = adrianBasePos;
        flinchCoroutine = null;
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

    private static Sprite LoadResourceSprite(string resourceName)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourceName);
        Sprite sp = Resources.Load<Sprite>(resourceName);
        if (sp != null && (tex == null || sp.rect.width >= tex.width * 0.65f)) return sp;
        if (tex != null) return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return sp;
    }
}
