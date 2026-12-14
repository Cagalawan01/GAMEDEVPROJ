using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class NotebookMenu : MonoBehaviour
{
    public bool IsOpen => notebookPanel != null && notebookPanel.activeSelf;

    private Button notebookIconButton;
    private TextMeshProUGUI clueCountBadgeText;
    private GameObject notebookPanel;
    private CanvasGroup notebookPanelCg;
    private RectTransform notebookBookRect;
    private TextMeshProUGUI leftCluesBodyText;
    private TextMeshProUGUI rightHeaderText;
    private Image rightCardImage;
    private GameObject rightCardPlaceholder;
    private TextMeshProUGUI rightCardPlaceholderText;
    private TextMeshProUGUI rightCardStatusText;
    private AudioSource audioSource;
    private AudioClip clickClip;
    private Coroutine animCoroutine;

    private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
    private System.Func<bool> canToggleGuard;

    public void Initialize(AudioSource sfxSource, AudioClip click, System.Func<bool> guard = null)
    {
        audioSource = sfxSource;
        clickClip = click;
        canToggleGuard = guard;
        EnsureNotebookUI();
        RefreshNotebookUI();
    }

    private void Update()
    {
        bool pressedN = false;
        bool pressedEsc = false;
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null)
        {
            pressedN = UnityEngine.InputSystem.Keyboard.current.nKey.wasPressedThisFrame;
            pressedEsc = UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        pressedN = Input.GetKeyDown(KeyCode.N);
        pressedEsc = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (pressedN)
        {
            if (IsOpen || canToggleGuard == null || canToggleGuard())
            {
                ToggleNotebook();
            }
        }
        else if (pressedEsc && IsOpen)
        {
            CloseNotebook();
        }
    }

    public void ToggleNotebook()
    {
        EnsureNotebookUI();
        if (notebookPanel == null) return;

        if (!notebookPanel.activeSelf)
        {
            if (canToggleGuard != null && !canToggleGuard()) return;
            if (clickClip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
            }
            RefreshNotebookUI();
            notebookPanel.transform.SetAsLastSibling();
            notebookPanel.SetActive(true);
            if (animCoroutine != null) StopCoroutine(animCoroutine);
            animCoroutine = StartCoroutine(AnimatePanelRoutine(true));
        }
        else
        {
            CloseNotebook();
        }
    }

    public void CloseNotebook()
    {
        if (notebookPanel == null || !notebookPanel.activeSelf) return;
        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(AnimatePanelRoutine(false));
    }

    public void RefreshNotebookUI()
    {
        int clueCount = 0;
        var notes = new List<string>();

        if (SchoolPrologueController.VisitedPrologue || SceneManager.GetActiveScene().name == "MainSchoolScene")
        {
            clueCount++;
            notes.Add("<b><color=#234B7A>[Adrian's Message]</color></b>\n\"Come to the old greenhouse on the 14th. Bring a blue flower. I'll tell you everything.\"");
        }
        bool hasBlueFlower = GameInventory.Items.Contains("Dried Blue Flower") || SchoolPrologueController.HasCollectedBlueFlowerStatic || GreenhouseController.DoorUnbolted;
        if (hasBlueFlower)
        {
            clueCount++;
            notes.Add(GreenhouseController.DoorUnbolted
                ? "<b><color=#234B7A>[Blue Flower]</color></b>\nLeft beneath Elara's memorial poster. Placing it on the stone ledge unbolted the greenhouse door."
                : "<b><color=#234B7A>[Blue Flower]</color></b>\nFound beneath Elara's memorial poster, tied with blue thread — as if someone expected you.");
        }
        if (GreenhouseController.PadlockNoticed || PlayerPrefs.GetInt(GreenhouseController.PADLOCK_NOTICED_KEY, 0) == 1)
        {
            clueCount++;
            notes.Add("<b><color=#4A4A52>[Greenhouse]</color></b>\nHeavy padlock hung open on the latch — not broken. Caretaker sign by Mr. Reed was crossed out.");
        }
        if (PlayerPrefs.GetInt(GreenhouseInteriorController.FLAG_ELARA_PORTRAIT, 0) == 1)
        {
            clueCount++;
            notes.Add("<b><color=#234B7A>[Forget-Me-Nots]</color></b>\nElara kept pressed blue forget-me-nots in her notebook so nobody had to stand alone.");
        }
        if (PlayerPrefs.GetInt(ClassroomController.CLUE_MIRA_POCKET, 0) == 1)
        {
            clueCount++;
            notes.Add("<b><color=#4A4A52>[Classroom]</color></b>\nMira kept one hand pressed flat against her coat pocket before leaving.");
        }
        if (PlayerPrefs.GetInt(ClassroomController.CLUE_HART_WORD, 0) == 1)
        {
            clueCount++;
            notes.Add("<b><color=#4A4A52>[Classroom]</color></b>\nMs. Hart asked Elara for a word after homeroom.");
        }
        if (ClassroomController.PressedFlowerTaken || GameInventory.Items.Contains("Pressed Blue Flower"))
        {
            clueCount++;
            notes.Add("<b><color=#234B7A>[Pressed Flower]</color></b>\nA pressed blue forget-me-not tucked neatly on Elara's morning desk.");
        }
        if (ClassroomController.SheetSigned)
        {
            clueCount++;
            notes.Add("<b><color=#4A4A52>[Classroom]</color></b>\nSigned the Lantern Committee Sheet and handed it to Hana.");
        }
        if (PlayerPrefs.GetInt(FestivalCourtyardController.CLUE_ORIGINAL_SCHEDULE, 0) == 1)
        {
            clueCount++;
            notes.Add("<b><color=#7A4B12>[ORIGINAL_SCHEDULE]</color></b>\nCourtyard schedule board lists Lantern walk at <b>4:30</b> (Doors 3:00, Speech 5:00).");
        }
        if (PlayerPrefs.GetInt(FestivalCourtyardController.CLUE_TORN_PAPER, 0) == 1)
        {
            clueCount++;
            notes.Add("<b><color=#234B7A>[TORN_PAPER]</color></b>\nBlue-ink scrap Sophie found in the courtyard ends in \"...ember\". Elara pocketed it before anyone could read more.");
        }
        if (PlayerPrefs.GetInt(FestivalCourtyardController.CLUE_ELARA_SPEECH, 0) == 1)
        {
            clueCount++;
            notes.Add("<b><color=#6A2B36>[ELARA_SPEECH]</color></b>\nElara told Felix to record tonight's stage: \"Something that will make people angry first, and honest second.\"");
        }
        if (PlayerPrefs.GetInt(BehindGymController.CLUE_DYLAN_ALIBI, 0) == 1)
        {
            clueCount++;
            notes.Add("<b><color=#1F4E78>[DYLAN_ALIBI]</color></b>\nDylan answered before anyone asked. His timeline will not match later.");
        }
        if (PlayerPrefs.GetInt(BehindGymController.CLUE_DOCUMENT_STAKES, 0) == 1)
        {
            clueCount++;
            notes.Add("<b><color=#6A2B36>[DOCUMENT_STAKES]</color></b>\n\"Who it could hurt.\" The missing document involves more than Noah.");
        }
        if (PlayerPrefs.GetInt(BehindGymController.PREF_NOAH_HEAT, 0) > 0)
        {
            clueCount++;
            notes.Add("<b><color=#7A2A1A>[NOAH_HEAT]</color></b>\nPressed Noah during the argument (\"Stay out of it\"). He stays guarded, yet slips under pressure.");
        }
        if (BehindGymController.DocumentCornerTaken || GameInventory.Items.Contains("Document Corner"))
        {
            clueCount++;
            notes.Add("<b><color=#1D5944>[DOCUMENT CORNER]</color></b>\nTorn corner under the gym bench bearing a signature line and \"...ncil\".");
        }
        if (PlayerPrefs.GetInt(LibraryRooftopController.CLUE_BLUE_417, 0) == 1)
        {
            clueCount++;
            notes.Add("<b><color=#183B73>[BLUE_417]</color></b>\nMessage on Elara's phone: \"4:17. Where it all began. Don't.\" She cut off mid-sentence right after.");
        }
        if (PlayerPrefs.GetInt(LibraryRooftopController.CLUE_REN_SLIP, 0) == 1)
        {
            clueCount++;
            notes.Add("<b><color=#1F4E78>[REN_SLIP]</color></b>\nRen knew Elara's exact window seat (east aisle, third table) while claiming they had never met.");
        }
        if (PlayerPrefs.GetInt(LibraryRooftopController.CLUE_LEDGER_LILY, 0) == 1)
        {
            clueCount++;
            notes.Add("<b><color=#6A2B36>[LEDGER_LILY]</color></b>\nElara still owes Oliver a missing 3-year-old school ledger. Lily stood behind the stacks with two cups of tea and said nothing.");
        }
        if (PlayerPrefs.GetInt(LibraryRooftopController.FLAG_ADRIAN_CRACK, 0) == 1)
        {
            clueCount++;
            notes.Add("<b><color=#7A2A1A>[ADRIAN_CRACK]</color></b>\nPressed Adrian on the omitted line: \"...She asked me not to tell anyone. I'm not ready to say it yet.\"");
        }
        if (PlayerPrefs.GetInt(LibraryRooftopController.FLAG_ADRIAN_LIE, 0) == 1)
        {
            clueCount++;
            notes.Add("<b><color=#7A2A1A>[ADRIAN_LIE]</color></b>\nPressed Adrian on what Elara said next, and he shut down: \"That's all she said.\"");
        }
        if (LibraryRooftopController.OverdueSlipTaken || GameInventory.Items.Contains("Overdue Ledger Slip"))
        {
            clueCount++;
            notes.Add("<b><color=#4A443C>[OVERDUE LEDGER SLIP]</color></b>\nLibrary slip naming a bound school ledger, three years old, never returned.");
        }

        if (clueCountBadgeText != null)
        {
            clueCountBadgeText.text = clueCount.ToString();
        }

        if (leftCluesBodyText != null)
        {
            leftCluesBodyText.text = notes.Count > 0
                ? string.Join("\n\n", notes)
                : "<color=#7D6D5E><i>No clues logged yet.\nObserve scenes and dialogue choices carefully.</i></color>";
        }

        bool inLibraryRooftop = SceneManager.GetActiveScene().name == LibraryRooftopController.SCENE_NAME;
        bool inBehindGym = SceneManager.GetActiveScene().name == BehindGymController.SCENE_NAME;
        bool inCourtyard = !inLibraryRooftop && !inBehindGym &&
                           (SceneManager.GetActiveScene().name == FestivalCourtyardController.SCENE_NAME ||
                            FestivalCourtyardController.CardTaken ||
                            GameInventory.Items.Contains("Festival Schedule Card"));
        bool hasCard = FestivalCourtyardController.CardTaken || GameInventory.Items.Contains("Festival Schedule Card");
        bool highlighted = PlayerPrefs.GetInt(FestivalCourtyardController.CLUE_ORIGINAL_SCHEDULE, 0) == 1;

        if (inCourtyard)
        {
            if (rightHeaderText != null) rightHeaderText.text = "SCHEDULE CARD";
            if (rightCardPlaceholderText != null) rightCardPlaceholderText.text = "No card recorded yet.";
            if (rightCardImage != null)
            {
                rightCardImage.gameObject.SetActive(hasCard);
                if (hasCard)
                {
                    rightCardImage.sprite = LoadResourceSprite(highlighted ? "item_schedule_card_marked" : "item_schedule_card");
                }
            }
            if (rightCardPlaceholder != null) rightCardPlaceholder.SetActive(!hasCard);
            if (rightCardStatusText != null)
            {
                if (!hasCard)
                {
                    rightCardStatusText.text = "Pick up a Festival Schedule Card from the courtyard table.";
                    rightCardStatusText.color = new Color(0.45f, 0.38f, 0.32f, 1f);
                }
                else if (highlighted)
                {
                    rightCardStatusText.text = "<color=#8A5200><b>HIGHLIGHTED (4:30)</b></color> — Matched against original board.";
                    rightCardStatusText.color = new Color(0.32f, 0.24f, 0.16f, 1f);
                }
                else
                {
                    rightCardStatusText.text = "<b>UNMARKED</b> — Copy kept in bag (schedule board not noted).";
                    rightCardStatusText.color = new Color(0.38f, 0.30f, 0.24f, 1f);
                }
            }
        }
        else
        {
            if (rightHeaderText != null) rightHeaderText.text = "KEY EVIDENCE";
            string evSprite = null;
            string evStatus = "Inspect objects and take key items to cross-check details here.";
            Color evColor = new Color(0.45f, 0.38f, 0.32f, 1f);

            if (inLibraryRooftop || LibraryRooftopController.OverdueSlipTaken || LibraryRooftopController.RooftopKeyTaken)
            {
                if (LibraryRooftopController.OverdueSlipTaken || GameInventory.Items.Contains("Overdue Ledger Slip"))
                {
                    evSprite = "item_overdue_ledger_slip";
                    evStatus = "<b>Overdue Ledger Slip</b> — Bound school ledger, three years old, never returned.";
                    evColor = new Color(0.32f, 0.24f, 0.16f, 1f);
                }
                else if (LibraryRooftopController.RooftopKeyTaken || GameInventory.Items.Contains("Rooftop Key"))
                {
                    evSprite = "item_rooftop_key";
                    evStatus = LibraryRooftopController.StairwellUnlocked
                        ? "<b>Rooftop Key</b> — Unlocked the library stairwell door to the roof."
                        : "<b>Rooftop Key</b> — Taken from behind Oliver's desk. Opens the stairwell door.";
                    evColor = new Color(0.32f, 0.24f, 0.16f, 1f);
                }
                else
                {
                    evStatus = "Check the hook behind Oliver's library desk and the overdue slip on his desk.";
                }
            }
            else if (BehindGymController.DocumentCornerTaken || GameInventory.Items.Contains("Document Corner"))
            {
                evSprite = "item_document_corner";
                evStatus = "<b>Document Corner</b> — Signature line and the letters \"...ncil\", dropped under the gym bench.";
                evColor = new Color(0.32f, 0.24f, 0.16f, 1f);
            }
            else if (inBehindGym)
            {
                evStatus = "Inspect behind the gym for whatever dropped during Noah and Elara's argument.";
            }
            else if (ClassroomController.SheetTaken || GameInventory.Items.Contains("Lantern Committee Sheet") || ClassroomController.SheetSigned)
            {
                evSprite = "item_lantern_sheet";
                evStatus = ClassroomController.SheetSigned
                    ? "<b>Lantern Committee Sheet</b> — Signed and submitted to Hana."
                    : "<b>Lantern Committee Sheet</b> — Needs submission to Hana.";
                evColor = new Color(0.32f, 0.24f, 0.16f, 1f);
            }
            else if (ClassroomController.PressedFlowerTaken || GameInventory.Items.Contains("Pressed Blue Flower"))
            {
                evSprite = "item_pressed_flower";
                evStatus = "<b>Pressed Blue Flower</b> — Elara's pressed forget-me-not from homeroom.";
                evColor = new Color(0.32f, 0.24f, 0.16f, 1f);
            }
            else if (hasBlueFlower)
            {
                evSprite = "blue_flower_item";
                evStatus = GreenhouseController.DoorUnbolted
                    ? "<b>Dried Blue Flower</b> — Placed on the greenhouse ledge."
                    : "<b>Dried Blue Flower</b> — Tied with blue thread beneath the memorial poster.";
                evColor = new Color(0.32f, 0.24f, 0.16f, 1f);
            }

            if (rightCardPlaceholderText != null) rightCardPlaceholderText.text = "No item evidence recorded yet.";
            if (rightCardImage != null)
            {
                rightCardImage.gameObject.SetActive(!string.IsNullOrEmpty(evSprite));
                if (!string.IsNullOrEmpty(evSprite)) rightCardImage.sprite = LoadResourceSprite(evSprite);
            }
            if (rightCardPlaceholder != null) rightCardPlaceholder.SetActive(string.IsNullOrEmpty(evSprite));
            if (rightCardStatusText != null)
            {
                rightCardStatusText.text = evStatus;
                rightCardStatusText.color = evColor;
            }
        }
    }

    private void EnsureNotebookUI()
    {
        Transform existingBtn = transform.Find("NotebookIconButton");
        if (existingBtn != null) notebookIconButton = existingBtn.GetComponent<Button>();

        Sprite nbSprite = LoadResourceSprite("notebook_icon");
        TMP_FontAsset bodyFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        if (notebookIconButton == null)
        {
            GameObject btnObj = new GameObject("NotebookIconButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(transform, false);

            Transform bagTf = transform.Find("BagIconButton");
            if (bagTf != null) btnObj.transform.SetSiblingIndex(bagTf.GetSiblingIndex() + 1);

            RectTransform br = btnObj.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(0.03f, 0.92f);
            br.anchorMax = new Vector2(0.03f, 0.92f);
            br.pivot = new Vector2(0f, 0.5f);
            br.anchoredPosition = new Vector2(204f, -2f);
            br.sizeDelta = new Vector2(88f, 88f);

            Image img = btnObj.GetComponent<Image>();
            if (nbSprite != null) img.sprite = nbSprite;
            else img.color = new Color(0.46f, 0.24f, 0.26f, 0.95f);
            img.preserveAspect = true;
            if (nbSprite != null) img.color = Color.white;

            notebookIconButton = btnObj.GetComponent<Button>();
            ColorBlock cb = notebookIconButton.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.16f, 1.16f, 1.22f, 1f);
            cb.pressedColor = new Color(0.84f, 0.85f, 0.90f, 1f);
            notebookIconButton.colors = cb;

            GameObject badgeObj = new GameObject("NotebookCountBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            badgeObj.transform.SetParent(btnObj.transform, false);
            RectTransform bdr = badgeObj.GetComponent<RectTransform>();
            bdr.anchorMin = new Vector2(1f, 0f);
            bdr.anchorMax = new Vector2(1f, 0f);
            bdr.pivot = new Vector2(1f, 0f);
            bdr.anchoredPosition = new Vector2(4f, -2f);
            bdr.sizeDelta = new Vector2(24f, 24f);
            badgeObj.GetComponent<Image>().color = new Color(0.24f, 0.14f, 0.08f, 0.95f);
            Outline ol = badgeObj.GetComponent<Outline>();
            ol.effectColor = new Color(0.96f, 0.82f, 0.45f, 0.9f);
            ol.effectDistance = new Vector2(1.2f, -1.2f);

            GameObject bTxtObj = new GameObject("Count", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            bTxtObj.transform.SetParent(badgeObj.transform, false);
            Stretch(bTxtObj.GetComponent<RectTransform>());
            clueCountBadgeText = bTxtObj.GetComponent<TextMeshProUGUI>();
            if (bodyFont != null) clueCountBadgeText.font = bodyFont;
            clueCountBadgeText.fontSize = 14;
            clueCountBadgeText.fontStyle = FontStyles.Bold;
            clueCountBadgeText.alignment = TextAlignmentOptions.Center;
            clueCountBadgeText.color = Color.white;
            clueCountBadgeText.text = "0";
            clueCountBadgeText.raycastTarget = false;
        }
        else
        {
            Transform bdg = notebookIconButton.transform.Find("NotebookCountBadge/Count");
            if (bdg != null) clueCountBadgeText = bdg.GetComponent<TextMeshProUGUI>();
        }

        notebookIconButton.onClick.RemoveAllListeners();
        notebookIconButton.onClick.AddListener(ToggleNotebook);

        if (notebookPanel != null) return;
        Transform existingPanel = transform.Find("NotebookModal");
        if (existingPanel != null)
        {
            notebookPanel = existingPanel.gameObject;
            notebookPanelCg = notebookPanel.GetComponent<CanvasGroup>();
            return;
        }

        notebookPanel = new GameObject("NotebookModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(CanvasGroup));
        notebookPanel.transform.SetParent(transform, false);
        Stretch(notebookPanel.GetComponent<RectTransform>());
        notebookPanel.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.06f, 0.68f);
        Button bgClose = notebookPanel.GetComponent<Button>();
        bgClose.transition = Selectable.Transition.None;
        bgClose.onClick.AddListener(CloseNotebook);
        notebookPanelCg = notebookPanel.GetComponent<CanvasGroup>();
        notebookPanelCg.alpha = 0f;
        notebookPanelCg.interactable = false;
        notebookPanelCg.blocksRaycasts = false;

        GameObject bookObj = new GameObject("BookFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        bookObj.transform.SetParent(notebookPanel.transform, false);
        notebookBookRect = bookObj.GetComponent<RectTransform>();
        notebookBookRect.anchorMin = new Vector2(0.5f, 0.5f);
        notebookBookRect.anchorMax = new Vector2(0.5f, 0.5f);
        notebookBookRect.pivot = new Vector2(0.5f, 0.5f);
        notebookBookRect.sizeDelta = new Vector2(960f, 620f);
        bookObj.GetComponent<Image>().color = new Color(0.24f, 0.12f, 0.14f, 0.99f);
        Outline bookOl = bookObj.GetComponent<Outline>();
        bookOl.effectColor = new Color(0.84f, 0.68f, 0.40f, 0.92f);
        bookOl.effectDistance = new Vector2(2f, -2f);

        GameObject leftPage = CreatePage(bookObj.transform, "LeftPage", new Vector2(0.028f, 0.045f), new Vector2(0.492f, 0.955f));
        CreateLabel(leftPage.transform, "Header", "NOTEBOOK  —  CLUES", new Vector2(0.07f, 0.87f), new Vector2(0.93f, 0.96f), bodyFont, 21, new Color(0.28f, 0.16f, 0.12f, 1f), FontStyles.Bold, TextAlignmentOptions.Left);
        CreateRule(leftPage.transform, new Vector2(0.07f, 0.855f), new Vector2(0.93f, 0.860f));
        leftCluesBodyText = CreateLabel(leftPage.transform, "CluesBody", "", new Vector2(0.07f, 0.07f), new Vector2(0.93f, 0.83f), bodyFont, 18, new Color(0.18f, 0.14f, 0.11f, 1f), FontStyles.Normal, TextAlignmentOptions.TopLeft);
        leftCluesBodyText.lineSpacing = 8f;

        GameObject spineObj = new GameObject("CenterSpine", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        spineObj.transform.SetParent(bookObj.transform, false);
        RectTransform spRt = spineObj.GetComponent<RectTransform>();
        spRt.anchorMin = new Vector2(0.492f, 0.045f);
        spRt.anchorMax = new Vector2(0.508f, 0.955f);
        spRt.offsetMin = Vector2.zero;
        spRt.offsetMax = Vector2.zero;
        Image spImg = spineObj.GetComponent<Image>();
        spImg.color = new Color(0.14f, 0.08f, 0.07f, 0.72f);
        spImg.raycastTarget = false;

        GameObject rightPage = CreatePage(bookObj.transform, "RightPage", new Vector2(0.508f, 0.045f), new Vector2(0.972f, 0.955f));
        rightHeaderText = CreateLabel(rightPage.transform, "Header", "SCHEDULE CARD", new Vector2(0.07f, 0.87f), new Vector2(0.84f, 0.96f), bodyFont, 21, new Color(0.28f, 0.16f, 0.12f, 1f), FontStyles.Bold, TextAlignmentOptions.Left);
        CreateRule(rightPage.transform, new Vector2(0.07f, 0.855f), new Vector2(0.93f, 0.860f));

        GameObject closeObj = new GameObject("CloseButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        closeObj.transform.SetParent(rightPage.transform, false);
        RectTransform cr = closeObj.GetComponent<RectTransform>();
        cr.anchorMin = new Vector2(0.87f, 0.89f);
        cr.anchorMax = new Vector2(0.96f, 0.97f);
        cr.offsetMin = Vector2.zero;
        cr.offsetMax = Vector2.zero;
        closeObj.GetComponent<Image>().color = new Color(0.42f, 0.16f, 0.18f, 0.95f);
        Button closeBtn = closeObj.GetComponent<Button>();
        closeBtn.onClick.AddListener(CloseNotebook);
        CreateLabel(closeObj.transform, "X", "X", Vector2.zero, Vector2.one, bodyFont, 18, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);

        GameObject cardObj = new GameObject("ScheduleCardPreview", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cardObj.transform.SetParent(rightPage.transform, false);
        RectTransform crt = cardObj.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.14f, 0.21f);
        crt.anchorMax = new Vector2(0.86f, 0.83f);
        crt.offsetMin = Vector2.zero;
        crt.offsetMax = Vector2.zero;
        rightCardImage = cardObj.GetComponent<Image>();
        rightCardImage.preserveAspect = true;
        rightCardImage.color = Color.white;
        rightCardImage.raycastTarget = false;
        cardObj.SetActive(false);

        rightCardPlaceholder = new GameObject("CardPlaceholder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        rightCardPlaceholder.transform.SetParent(rightPage.transform, false);
        RectTransform prt = rightCardPlaceholder.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.18f, 0.26f);
        prt.anchorMax = new Vector2(0.82f, 0.80f);
        prt.offsetMin = Vector2.zero;
        prt.offsetMax = Vector2.zero;
        rightCardPlaceholder.GetComponent<Image>().color = new Color(0.90f, 0.84f, 0.72f, 0.55f);
        Outline pol = rightCardPlaceholder.GetComponent<Outline>();
        pol.effectColor = new Color(0.62f, 0.50f, 0.36f, 0.70f);
        pol.effectDistance = new Vector2(1.5f, -1.5f);
        rightCardPlaceholderText = CreateLabel(rightCardPlaceholder.transform, "PlaceholderText", "No card recorded yet.", new Vector2(0.08f, 0.2f), new Vector2(0.92f, 0.8f), bodyFont, 18, new Color(0.42f, 0.34f, 0.26f, 1f), FontStyles.Italic, TextAlignmentOptions.Center);

        rightCardStatusText = CreateLabel(rightPage.transform, "StatusText", "", new Vector2(0.07f, 0.05f), new Vector2(0.93f, 0.19f), bodyFont, 15.5f, new Color(0.32f, 0.24f, 0.16f, 1f), FontStyles.Normal, TextAlignmentOptions.Center);

        notebookPanel.SetActive(false);
    }

    private GameObject CreatePage(Transform parent, string name, Vector2 min, Vector2 max)
    {
        GameObject page = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        page.transform.SetParent(parent, false);
        RectTransform rt = page.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        page.GetComponent<Image>().color = new Color(0.96f, 0.92f, 0.84f, 1f);
        return page;
    }

    private void CreateRule(Transform parent, Vector2 min, Vector2 max)
    {
        GameObject obj = new GameObject("Rule", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = obj.GetComponent<Image>();
        img.color = new Color(0.64f, 0.50f, 0.36f, 0.80f);
        img.raycastTarget = false;
    }

    private TextMeshProUGUI CreateLabel(Transform parent, string name, string text, Vector2 min, Vector2 max, TMP_FontAsset font, float size, Color color, FontStyles style, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    private IEnumerator AnimatePanelRoutine(bool open)
    {
        if (notebookPanelCg == null) yield break;
        notebookPanelCg.interactable = open;
        notebookPanelCg.blocksRaycasts = open;
        float startA = notebookPanelCg.alpha;
        float endA = open ? 1f : 0f;
        Vector3 startScale = open ? new Vector3(0.93f, 0.93f, 1f) : Vector3.one;
        Vector3 endScale = open ? Vector3.one : new Vector3(0.95f, 0.95f, 1f);
        float elapsed = 0f;
        float dur = 0.20f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
            notebookPanelCg.alpha = Mathf.Lerp(startA, endA, s);
            if (notebookBookRect != null) notebookBookRect.localScale = Vector3.Lerp(startScale, endScale, s);
            yield return null;
        }
        notebookPanelCg.alpha = endA;
        if (notebookBookRect != null) notebookBookRect.localScale = endScale;
        if (!open && notebookPanel != null) notebookPanel.SetActive(false);
        animCoroutine = null;
    }

    private Sprite LoadResourceSprite(string resourceName)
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

    private static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
