using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SchoolGroundsController : MonoBehaviour
{
    public static bool ReturningFromGreenhouse = false;

    [SerializeField] private Image backgroundImage;
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private GameObject speakerPlateObject;
    [SerializeField] private TextMeshProUGUI speakerNameText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button greenhouseHotspotButton;
    [SerializeField] private Button settingsIconButton;
    [SerializeField] private SettingsMenu settingsMenu;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private float typingSpeed = 0.032f;

    private readonly string[] lines = new string[]
    {
        "It's strange how quiet it is. Last year, this whole path would have been full of voices.",
        "(The path bends past the east wall. The old greenhouse comes into view, glass clouded, vines pressed against the panes.)"
    };

    private readonly string[] speakers = new string[]
    {
        "YOU",
        ""
    };

    private int currentIndex = 0;
    private bool isTyping = false;
    private bool isFadingIn = true;
    private bool isFreeView = false;
    private bool isTransitioning = false;
    private Coroutine typingCoroutine;
    private SceneBagMenu bagMenu;
    private NotebookMenu notebookMenu;

    private void Start()
    {
        if (backgroundImage != null && backgroundImage.sprite == null)
        {
            Sprite bg = Resources.Load<Sprite>("bg_school_grounds_dusk");
            if (bg == null)
            {
                Texture2D tex = Resources.Load<Texture2D>("bg_school_grounds_dusk");
                if (tex != null) bg = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            if (bg != null) backgroundImage.sprite = bg;
        }

        if (nextButton != null)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(OnAdvanceClicked);
        }

        if (greenhouseHotspotButton != null)
        {
            greenhouseHotspotButton.onClick.RemoveAllListeners();
            greenhouseHotspotButton.onClick.AddListener(OnGreenhouseClicked);
            greenhouseHotspotButton.gameObject.SetActive(false);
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

        notebookMenu = GetComponent<NotebookMenu>();
        if (notebookMenu == null) notebookMenu = gameObject.AddComponent<NotebookMenu>();
        notebookMenu.Initialize(audioSource, clickClip, () =>
            !isFadingIn && !isTransitioning && !IsSettingsOpen() && (bagMenu == null || !bagMenu.IsOpen));

        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        StartCoroutine(FadeInSceneRoutine());
    }

    private IEnumerator FadeInSceneRoutine()
    {
        isFadingIn = true;
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.alpha = 1f;
            float elapsed = 0f;
            float dur = 1.25f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeOverlay.alpha = Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur)));
                yield return null;
            }
            fadeOverlay.alpha = 0f;
            fadeOverlay.gameObject.SetActive(false);
        }

        isFadingIn = false;
        if (ReturningFromGreenhouse)
        {
            ReturningFromGreenhouse = false;
            EnterFreeView();
        }
        else
        {
            currentIndex = 0;
            ShowLine(0);
        }
    }

    private void Update()
    {
        if (isFadingIn || isTransitioning || isFreeView) return;
        if (bagMenu != null && bagMenu.IsOpen) return;
        if (notebookMenu != null && notebookMenu.IsOpen) return;
        if (IsSettingsOpen()) return;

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
        if (isFadingIn || isTransitioning || isFreeView) return;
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
            dialogueText.text = lines[currentIndex];
            isTyping = false;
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
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (nextButton != null) nextButton.gameObject.SetActive(false);
        if (greenhouseHotspotButton != null) greenhouseHotspotButton.gameObject.SetActive(true);
    }

    public void OnGreenhouseClicked()
    {
        if (isFadingIn || isTransitioning || !isFreeView) return;
        if (bagMenu != null && bagMenu.IsOpen) return;
        if (notebookMenu != null && notebookMenu.IsOpen) return;
        if (IsSettingsOpen()) return;
        StartCoroutine(TransitionToGreenhouseRoutine());
    }

    private IEnumerator TransitionToGreenhouseRoutine()
    {
        isTransitioning = true;
        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.blocksRaycasts = true;
            float elapsed = 0f;
            float dur = 0.65f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeOverlay.alpha = Mathf.Lerp(0f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur)));
                yield return null;
            }
            fadeOverlay.alpha = 1f;
        }

        if (Application.CanStreamedLevelBeLoaded(GreenhouseController.SCENE_NAME))
        {
            SceneManager.LoadScene(GreenhouseController.SCENE_NAME);
        }
    }

    private void ShowLine(int idx)
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(true);

        string sp = speakers[idx];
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
        typingCoroutine = StartCoroutine(TypeRoutine(lines[idx]));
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
