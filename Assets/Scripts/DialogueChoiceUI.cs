using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class DialogueChoiceUI : MonoBehaviour
{
    public bool IsOpen { get; private set; }

    private class ChoiceRowHoverHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public DialogueChoiceUI owner;
        public int index;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (owner != null) owner.SetHoveredIndex(index, true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (owner != null) owner.ClearHoveredIndex(index);
        }
    }

    private class ChoiceRowView
    {
        public GameObject root;
        public RectTransform rect;
        public Button button;
        public Image bgImage;
        public TextMeshProUGUI indexText;
        public TextMeshProUGUI labelText;
        public Image diamondImage;
        public Outline labelOutline;
    }

    private GameObject overlayRoot;
    private CanvasGroup overlayCg;
    private TextMeshProUGUI headerText;
    private RectTransform listContainer;
    private readonly List<ChoiceRowView> rows = new List<ChoiceRowView>();

    private Sprite barIdleSprite;
    private Sprite barSelectedSprite;
    private Sprite diamondIdleSprite;
    private Sprite diamondSelectedSprite;
    private Sprite headerRuleSprite;
    private TMP_FontAsset fontAsset;

    private AudioSource audioSource;
    private AudioClip clickClip;
    private AudioClip hoverClip;

    private Action<int> onOptionChosen;
    private int activeCount = 0;
    private int highlightedIndex = -1;
    private bool isTransitioning = false;
    private Coroutine animCoroutine;

    public void Initialize(AudioSource sfxSource, AudioClip click, AudioClip hover)
    {
        audioSource = sfxSource;
        clickClip = click;
        hoverClip = hover;
        EnsureUI();
    }

    public void ShowChoices(string headerTitle, string[] options, Action<int> onSelected)
    {
        if (options == null || options.Length == 0)
        {
            onSelected?.Invoke(0);
            return;
        }

        EnsureUI();
        onOptionChosen = onSelected;
        activeCount = Mathf.Min(options.Length, 4);
        highlightedIndex = -1;
        isTransitioning = false;
        IsOpen = true;

        if (headerText != null)
        {
            headerText.text = string.IsNullOrWhiteSpace(headerTitle)
                ? "CHOOSE YOUR PATH"
                : headerTitle.Trim().ToUpperInvariant();
        }

        EnsureRowCount(activeCount);
        float rowHeight = 148f;
        float rowPitch = 104f;
        float totalHeight = (activeCount - 1) * rowPitch + rowHeight;
        if (listContainer != null)
        {
            listContainer.sizeDelta = new Vector2(960f, totalHeight);
        }

        float topOffset = totalHeight * 0.5f - rowHeight * 0.5f;
        for (int i = 0; i < rows.Count; i++)
        {
            bool active = i < activeCount;
            ChoiceRowView row = rows[i];
            row.root.SetActive(active);
            if (!active) continue;

            row.rect.anchoredPosition = new Vector2(0f, topOffset - i * rowPitch);
            row.rect.localScale = Vector3.one;
            row.indexText.text = (i + 1).ToString("00");
            row.labelText.text = options[i];
            row.button.interactable = true;
            ApplyRowVisual(row, false);
        }

        if (overlayRoot != null)
        {
            overlayRoot.SetActive(true);
            Transform fadeTf = transform.Find("BlackFadeOverlay");
            if (fadeTf != null)
            {
                overlayRoot.transform.SetSiblingIndex(fadeTf.GetSiblingIndex());
            }
        }

        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(FadeOverlayRoutine(0f, 1f, 0.22f, false));
    }

    public void HideImmediate()
    {
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        IsOpen = false;
        isTransitioning = false;
        highlightedIndex = -1;
        if (overlayCg != null)
        {
            overlayCg.alpha = 0f;
            overlayCg.interactable = false;
            overlayCg.blocksRaycasts = false;
        }
        if (overlayRoot != null) overlayRoot.SetActive(false);
    }

    private void Update()
    {
        if (!IsOpen || isTransitioning) return;

        SceneBagMenu bag = GetComponent<SceneBagMenu>();
        if (bag != null && bag.IsOpen) return;
        SettingsMenu settings = FindAnyObjectByType<SettingsMenu>(FindObjectsInactive.Include);
        if (settings != null && settings.gameObject.activeInHierarchy)
        {
            CanvasGroup scg = settings.GetComponent<CanvasGroup>();
            if (scg == null || scg.alpha > 0.05f) return;
        }

        int numberPressed = -1;
        bool moveUp = false;
        bool moveDown = false;
        bool confirm = false;

#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) numberPressed = 0;
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) numberPressed = 1;
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) numberPressed = 2;
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) numberPressed = 3;
            moveUp = kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
            moveDown = kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
            confirm = kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) numberPressed = 0;
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) numberPressed = 1;
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) numberPressed = 2;
        else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) numberPressed = 3;
        moveUp = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
        moveDown = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
        confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
#endif

        if (numberPressed >= 0 && numberPressed < activeCount)
        {
            SelectChoice(numberPressed);
            return;
        }

        if (moveUp)
        {
            int next = highlightedIndex <= 0 ? activeCount - 1 : highlightedIndex - 1;
            SetHoveredIndex(next, true);
        }
        else if (moveDown)
        {
            int next = (highlightedIndex + 1) % activeCount;
            SetHoveredIndex(next, true);
        }
        else if (confirm && highlightedIndex >= 0 && highlightedIndex < activeCount)
        {
            SelectChoice(highlightedIndex);
        }
    }

    private void SetHoveredIndex(int index, bool playSfx)
    {
        if (!IsOpen || isTransitioning || index < 0 || index >= activeCount) return;
        if (highlightedIndex == index) return;

        highlightedIndex = index;
        for (int i = 0; i < activeCount; i++)
        {
            ApplyRowVisual(rows[i], i == highlightedIndex);
        }

        if (playSfx && hoverClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(hoverClip, SettingsMenu.GlobalSoundVolume * 0.45f);
        }
    }

    private void ClearHoveredIndex(int index)
    {
        if (!IsOpen || isTransitioning) return;
        if (highlightedIndex != index) return;
        highlightedIndex = -1;
        ApplyRowVisual(rows[index], false);
    }

    private void SelectChoice(int index)
    {
        if (!IsOpen || isTransitioning || index < 0 || index >= activeCount) return;
        StartCoroutine(ConfirmChoiceRoutine(index));
    }

    private IEnumerator ConfirmChoiceRoutine(int index)
    {
        isTransitioning = true;
        highlightedIndex = index;
        for (int i = 0; i < activeCount; i++)
        {
            rows[i].button.interactable = false;
            ApplyRowVisual(rows[i], i == index);
        }

        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        yield return new WaitForSecondsRealtime(0.14f);
        yield return FadeOverlayRoutine(1f, 0f, 0.16f, true);

        IsOpen = false;
        isTransitioning = false;
        Action<int> callback = onOptionChosen;
        onOptionChosen = null;
        callback?.Invoke(index);
    }

    private void ApplyRowVisual(ChoiceRowView row, bool selected)
    {
        if (row == null) return;
        if (row.bgImage != null)
        {
            row.bgImage.sprite = selected ? barSelectedSprite : barIdleSprite;
            row.bgImage.color = Color.white;
        }
        if (row.indexText != null)
        {
            row.indexText.color = selected
                ? new Color(0.92f, 0.99f, 1f, 1f)
                : new Color(0.58f, 0.74f, 0.79f, 0.85f);
        }
        if (row.labelText != null)
        {
            row.labelText.color = selected
                ? Color.white
                : new Color(0.93f, 0.97f, 0.99f, 0.95f);
        }
        if (row.labelOutline != null)
        {
            row.labelOutline.effectColor = selected
                ? new Color(0.28f, 0.92f, 1f, 0.65f)
                : new Color(0.02f, 0.08f, 0.11f, 0.75f);
        }
        if (row.diamondImage != null)
        {
            row.diamondImage.sprite = selected ? diamondSelectedSprite : diamondIdleSprite;
            row.diamondImage.color = Color.white;
            row.diamondImage.rectTransform.localScale = selected ? new Vector3(1.18f, 1.18f, 1f) : Vector3.one;
        }
        if (row.rect != null)
        {
            row.rect.localScale = selected ? new Vector3(1.018f, 1.018f, 1f) : Vector3.one;
        }
    }

    private IEnumerator FadeOverlayRoutine(float fromAlpha, float toAlpha, float duration, bool deactivateOnComplete)
    {
        if (overlayCg == null) yield break;
        overlayCg.blocksRaycasts = true;
        overlayCg.interactable = toAlpha > fromAlpha;
        overlayCg.alpha = fromAlpha;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            overlayCg.alpha = Mathf.Lerp(fromAlpha, toAlpha, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        overlayCg.alpha = toAlpha;
        overlayCg.blocksRaycasts = toAlpha > 0.05f;
        overlayCg.interactable = toAlpha > 0.05f;
        if (deactivateOnComplete && overlayRoot != null)
        {
            overlayRoot.SetActive(false);
        }
        animCoroutine = null;
    }

    private void EnsureUI()
    {
        if (overlayRoot != null) return;

        barIdleSprite = LoadSprite("ui_choice_bar_idle");
        barSelectedSprite = LoadSprite("ui_choice_bar_selected");
        diamondIdleSprite = LoadSprite("ui_choice_diamond_idle");
        diamondSelectedSprite = LoadSprite("ui_choice_diamond_selected");
        headerRuleSprite = LoadSprite("ui_choice_header_rule");
        fontAsset = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        overlayRoot = new GameObject("DialogueChoiceOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        overlayRoot.transform.SetParent(transform, false);
        RectTransform ort = overlayRoot.GetComponent<RectTransform>();
        ort.anchorMin = Vector2.zero;
        ort.anchorMax = Vector2.one;
        ort.offsetMin = Vector2.zero;
        ort.offsetMax = Vector2.zero;
        overlayRoot.GetComponent<Image>().color = new Color(0.01f, 0.04f, 0.06f, 0.42f);
        overlayCg = overlayRoot.GetComponent<CanvasGroup>();
        overlayCg.alpha = 0f;
        overlayCg.interactable = false;
        overlayCg.blocksRaycasts = false;

        GameObject panelObj = new GameObject("ChoiceStackCenter", typeof(RectTransform));
        panelObj.transform.SetParent(overlayRoot.transform, false);
        RectTransform prt = panelObj.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 0.56f);
        prt.anchorMax = new Vector2(0.5f, 0.56f);
        prt.pivot = new Vector2(0.5f, 0.5f);
        prt.anchoredPosition = Vector2.zero;
        prt.sizeDelta = new Vector2(1060f, 540f);

        // Header Row: ----◆ CHOOSE YOUR PATH ◆----
        GameObject headerRow = new GameObject("HeaderRow", typeof(RectTransform));
        headerRow.transform.SetParent(panelObj.transform, false);
        RectTransform hrt = headerRow.GetComponent<RectTransform>();
        hrt.anchorMin = new Vector2(0.5f, 1f);
        hrt.anchorMax = new Vector2(0.5f, 1f);
        hrt.pivot = new Vector2(0.5f, 1f);
        hrt.anchoredPosition = new Vector2(0f, -12f);
        hrt.sizeDelta = new Vector2(920f, 44f);

        GameObject titleObj = new GameObject("HeaderText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(Outline));
        titleObj.transform.SetParent(headerRow.transform, false);
        RectTransform trt = titleObj.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.5f, 0.5f);
        trt.anchorMax = new Vector2(0.5f, 0.5f);
        trt.pivot = new Vector2(0.5f, 0.5f);
        trt.anchoredPosition = Vector2.zero;
        trt.sizeDelta = new Vector2(460f, 42f);

        headerText = titleObj.GetComponent<TextMeshProUGUI>();
        if (fontAsset != null) headerText.font = fontAsset;
        headerText.fontSize = 21;
        headerText.fontStyle = FontStyles.Bold;
        headerText.characterSpacing = 14f;
        headerText.alignment = TextAlignmentOptions.Center;
        headerText.color = new Color(0.70f, 0.96f, 0.99f, 0.96f);
        headerText.raycastTarget = false;
        Outline hOl = titleObj.GetComponent<Outline>();
        hOl.effectColor = new Color(0.16f, 0.86f, 0.96f, 0.45f);
        hOl.effectDistance = new Vector2(1.4f, -1.4f);

        CreateHeaderRule(headerRow.transform, "LeftRule", -280f, false);
        CreateHeaderRule(headerRow.transform, "RightRule", 280f, true);

        // Options List Container
        GameObject listObj = new GameObject("OptionList", typeof(RectTransform));
        listObj.transform.SetParent(panelObj.transform, false);
        listContainer = listObj.GetComponent<RectTransform>();
        listContainer.anchorMin = new Vector2(0.5f, 0.5f);
        listContainer.anchorMax = new Vector2(0.5f, 0.5f);
        listContainer.pivot = new Vector2(0.5f, 0.5f);
        listContainer.anchoredPosition = new Vector2(0f, -18f);
        listContainer.sizeDelta = new Vector2(960f, 320f);

        overlayRoot.SetActive(false);
    }

    private void CreateHeaderRule(Transform parent, string name, float offsetX, bool flipX)
    {
        GameObject ruleObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        ruleObj.transform.SetParent(parent, false);
        RectTransform rr = ruleObj.GetComponent<RectTransform>();
        rr.anchorMin = new Vector2(0.5f, 0.5f);
        rr.anchorMax = new Vector2(0.5f, 0.5f);
        rr.pivot = new Vector2(0.5f, 0.5f);
        rr.anchoredPosition = new Vector2(offsetX, 0f);
        rr.sizeDelta = new Vector2(170f, 14f);
        if (flipX) rr.localScale = new Vector3(-1f, 1f, 1f);
        Image img = ruleObj.GetComponent<Image>();
        if (headerRuleSprite != null)
        {
            img.sprite = headerRuleSprite;
            img.preserveAspect = true;
            img.color = Color.white;
        }
        else
        {
            img.color = new Color(0.65f, 0.95f, 1f, 0.85f);
        }
        img.raycastTarget = false;
    }

    private void EnsureRowCount(int needed)
    {
        while (rows.Count < needed)
        {
            int idx = rows.Count;
            GameObject rowObj = new GameObject($"ChoiceOption_{idx + 1}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(ChoiceRowHoverHandler));
            rowObj.transform.SetParent(listContainer, false);
            RectTransform rr = rowObj.GetComponent<RectTransform>();
            rr.anchorMin = new Vector2(0.5f, 0.5f);
            rr.anchorMax = new Vector2(0.5f, 0.5f);
            rr.pivot = new Vector2(0.5f, 0.5f);
            rr.sizeDelta = new Vector2(905f, 148f);

            Image bgImg = rowObj.GetComponent<Image>();
            bgImg.sprite = barIdleSprite;
            bgImg.preserveAspect = false;
            bgImg.color = Color.white;

            Button btn = rowObj.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            int captured = idx;
            btn.onClick.AddListener(() => SelectChoice(captured));

            ChoiceRowHoverHandler hover = rowObj.GetComponent<ChoiceRowHoverHandler>();
            hover.owner = this;
            hover.index = captured;

            // Left index ("01")
            GameObject idxObj = new GameObject("IndexText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            idxObj.transform.SetParent(rowObj.transform, false);
            RectTransform ir = idxObj.GetComponent<RectTransform>();
            ir.anchorMin = new Vector2(0.082f, 0.22f);
            ir.anchorMax = new Vector2(0.145f, 0.78f);
            ir.offsetMin = Vector2.zero;
            ir.offsetMax = Vector2.zero;
            TextMeshProUGUI idxTmp = idxObj.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null) idxTmp.font = fontAsset;
            idxTmp.fontSize = 18;
            idxTmp.alignment = TextAlignmentOptions.Center;
            idxTmp.raycastTarget = false;

            // Center label
            GameObject lblObj = new GameObject("LabelText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(Outline));
            lblObj.transform.SetParent(rowObj.transform, false);
            RectTransform lr = lblObj.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0.145f, 0.22f);
            lr.anchorMax = new Vector2(0.855f, 0.78f);
            lr.offsetMin = Vector2.zero;
            lr.offsetMax = Vector2.zero;
            TextMeshProUGUI lblTmp = lblObj.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null) lblTmp.font = fontAsset;
            lblTmp.fontSize = 25;
            lblTmp.fontStyle = FontStyles.Normal;
            lblTmp.alignment = TextAlignmentOptions.Center;
            lblTmp.textWrappingMode = TextWrappingModes.Normal;
            lblTmp.raycastTarget = false;
            Outline ol = lblObj.GetComponent<Outline>();
            ol.effectDistance = new Vector2(1.1f, -1.1f);

            // Right diamond indicator
            GameObject diaObj = new GameObject("DiamondIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            diaObj.transform.SetParent(rowObj.transform, false);
            RectTransform dr = diaObj.GetComponent<RectTransform>();
            dr.anchorMin = new Vector2(0.885f, 0.5f);
            dr.anchorMax = new Vector2(0.885f, 0.5f);
            dr.pivot = new Vector2(0.5f, 0.5f);
            dr.anchoredPosition = Vector2.zero;
            dr.sizeDelta = new Vector2(22f, 22f);
            Image dImg = diaObj.GetComponent<Image>();
            dImg.sprite = diamondIdleSprite;
            dImg.preserveAspect = true;
            dImg.raycastTarget = false;

            rows.Add(new ChoiceRowView
            {
                root = rowObj,
                rect = rr,
                button = btn,
                bgImage = bgImg,
                indexText = idxTmp,
                labelText = lblTmp,
                diamondImage = dImg,
                labelOutline = ol
            });
        }
    }

    private static Sprite LoadSprite(string resourceName)
    {
        Sprite sp = Resources.Load<Sprite>(resourceName);
        if (sp == null)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourceName);
            if (tex != null) sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
        return sp;
    }
}
