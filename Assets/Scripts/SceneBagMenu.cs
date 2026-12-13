using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class SceneBagMenu : MonoBehaviour
{
    public delegate bool BagTargetUseHandler(string itemName, out string feedbackMessage);
    public delegate bool BagScreenDropHandler(string itemName, Vector2 screenPos, out string feedbackMessage);
    public delegate void BagDragHoverHandler(bool isDragging, string itemName, Vector2 screenPos);

    private class BagSlotDraggable : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public SceneBagMenu menu;
        public int slotIndex;
        public bool isDragging;

        public void OnBeginDrag(PointerEventData eventData)
        {
            isDragging = menu != null && menu.BeginSlotDrag(slotIndex, eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (isDragging && menu != null) menu.UpdateSlotDrag(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (isDragging && menu != null) menu.EndSlotDrag(slotIndex, eventData.position);
            isDragging = false;
        }
    }

    public bool IsOpen => (bagPanel != null && bagPanel.activeSelf) || (previewModal != null && previewModal.activeSelf);

    private Button bagIconButton;
    private TextMeshProUGUI bagBadgeText;
    private GameObject bagPanel;
    private CanvasGroup bagPanelCg;
    private RectTransform bagWindowRect;
    private Image[] bagSlotIcons = new Image[8];
    private Image[] bagSlotSelectedBorders = new Image[8];
    private TextMeshProUGUI[] bagSlotNames = new TextMeshProUGUI[8];
    private TextMeshProUGUI bagExamineTitle;
    private TextMeshProUGUI bagExamineDesc;
    private Button bagUseButton;
    private Button bagExamineButton;
    private GameObject toastBanner;
    private CanvasGroup toastCg;
    private TextMeshProUGUI toastText;
    private GameObject previewModal;
    private CanvasGroup previewModalCg;
    private Image previewItemImage;
    private AudioSource audioSource;
    private AudioClip clickClip;
    private Coroutine bagAnimCoroutine;
    private Coroutine previewAnimCoroutine;
    private Coroutine slotSelectAnimCoroutine;
    private Coroutine toastCoroutine;
    private int selectedBagSlot = -1;
    private BagTargetUseHandler activeTargetHandler;
    private System.Func<BagTargetUseHandler> targetResolver;
    private BagScreenDropHandler screenDropHandler;
    private BagDragHoverHandler dragHoverHandler;
    private GameObject dragGhostObj;
    private Image dragGhostImg;
    private string draggingItemName = "";
    private bool isDraggingSlot = false;

    public void Initialize(AudioSource sfxSource, AudioClip click)
    {
        audioSource = sfxSource;
        clickClip = click;
        EnsureBagUI();
        RefreshBagUI();
    }

    public void RegisterScreenDropHandler(BagScreenDropHandler onDrop, BagDragHoverHandler onDragHover = null)
    {
        screenDropHandler = onDrop;
        dragHoverHandler = onDragHover;
    }

    public void RegisterTargetResolver(System.Func<BagTargetUseHandler> resolver)
    {
        targetResolver = resolver;
    }

    public void OpenForTarget(BagTargetUseHandler handler)
    {
        EnsureBagUI();
        activeTargetHandler = handler;
        if (bagPanel == null) return;
        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }
        bagPanel.transform.SetAsLastSibling();
        RefreshBagUI();
        bagPanel.SetActive(true);
        if (bagAnimCoroutine != null) StopCoroutine(bagAnimCoroutine);
        bagAnimCoroutine = StartCoroutine(AnimateBagRoutine(true));
    }

    private void Start()
    {
        if (bagIconButton == null)
        {
            EnsureBagUI();
            RefreshBagUI();
        }
    }

    private void Update()
    {
        bool pressedI = false;
        bool pressedEsc = false;
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null)
        {
            pressedI = UnityEngine.InputSystem.Keyboard.current.iKey.wasPressedThisFrame;
            pressedEsc = UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        pressedI = Input.GetKeyDown(KeyCode.I);
        pressedEsc = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (pressedI)
        {
            NotebookMenu nb = GetComponent<NotebookMenu>();
            if (nb != null && nb.IsOpen) return;
            if (previewModal != null && previewModal.activeSelf) ClosePreview();
            else ToggleBag();
        }
        else if (pressedEsc)
        {
            if (previewModal != null && previewModal.activeSelf) ClosePreview();
            else if (bagPanel != null && bagPanel.activeSelf) CloseBag();
        }
    }

    private void EnsureBagUI()
    {
        Transform existingBtn = transform.Find("BagIconButton");
        if (existingBtn != null) bagIconButton = existingBtn.GetComponent<Button>();

        Sprite bagSprite = LoadResourceSprite("bag_icon");
        TMP_FontAsset bodyFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        if (bagIconButton == null)
        {
            GameObject btnObj = new GameObject("BagIconButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(transform, false);

            Transform settingsTf = transform.Find("SettingsIconButton");
            if (settingsTf != null)
            {
                btnObj.transform.SetSiblingIndex(settingsTf.GetSiblingIndex() + 1);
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

            GameObject bTxtObj = new GameObject("Count", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            bTxtObj.transform.SetParent(badgeObj.transform, false);
            Stretch(bTxtObj.GetComponent<RectTransform>());
            bagBadgeText = bTxtObj.GetComponent<TextMeshProUGUI>();
            if (bodyFont != null) bagBadgeText.font = bodyFont;
            bagBadgeText.fontSize = 14;
            bagBadgeText.fontStyle = FontStyles.Bold;
            bagBadgeText.alignment = TextAlignmentOptions.Center;
            bagBadgeText.color = Color.white;
            bagBadgeText.text = "0";
            bagBadgeText.raycastTarget = false;
        }
        else
        {
            Transform bdg = bagIconButton.transform.Find("BagCountBadge/Count");
            if (bdg != null) bagBadgeText = bdg.GetComponent<TextMeshProUGUI>();
        }

        bagIconButton.onClick.RemoveAllListeners();
        bagIconButton.onClick.AddListener(ToggleBag);

        if (bagPanel == null)
        {
            Transform existingPanel = transform.Find("BagPanelModal");
            if (existingPanel != null) bagPanel = existingPanel.gameObject;
        }

        if (bagPanel == null)
        {
            bagPanel = new GameObject("BagPanelModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            bagPanel.transform.SetParent(transform, false);
            Stretch(bagPanel.GetComponent<RectTransform>());
            bagPanel.GetComponent<Image>().color = new Color(0.01f, 0.02f, 0.05f, 0.65f);
            bagPanelCg = bagPanel.GetComponent<CanvasGroup>();
            bagPanelCg.alpha = 0f;
            bagPanelCg.interactable = false;
            bagPanelCg.blocksRaycasts = false;

            GameObject win = new GameObject("Window", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            win.transform.SetParent(bagPanel.transform, false);
            RectTransform wr = win.GetComponent<RectTransform>();
            wr.anchorMin = new Vector2(0.5f, 0.5f);
            wr.anchorMax = new Vector2(0.5f, 0.5f);
            wr.pivot = new Vector2(0.5f, 0.5f);
            wr.sizeDelta = new Vector2(880f, 651f);
            bagWindowRect = wr;

            Image wImg = win.GetComponent<Image>();
            Sprite frameSprite = LoadResourceSprite("bag_ui_frame");
            if (frameSprite != null)
            {
                wImg.sprite = frameSprite;
                wImg.type = Image.Type.Simple;
                wImg.preserveAspect = true;
                wImg.color = Color.white;
            }
            else
            {
                wImg.color = new Color(0.45f, 0.25f, 0.30f, 0.97f);
            }

            GameObject closeObj = new GameObject("CloseButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            closeObj.transform.SetParent(win.transform, false);
            RectTransform clr = closeObj.GetComponent<RectTransform>();
            clr.anchorMin = new Vector2(0.875f, 0.815f);
            clr.anchorMax = new Vector2(0.935f, 0.892f);
            clr.offsetMin = Vector2.zero;
            clr.offsetMax = Vector2.zero;
            closeObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            Button closeBtn = closeObj.GetComponent<Button>();
            closeBtn.onClick.AddListener(CloseBag);

            Sprite selectedBorderSprite = LoadResourceSprite("bag_slot_selected");
            float[] colMinX = { 0.0835f, 0.2983f, 0.5122f, 0.7261f };
            float[] colMaxX = { 0.2803f, 0.4951f, 0.7090f, 0.9229f };
            float[] rowMinY = { 0.5646f, 0.3166f };
            float[] rowMaxY = { 0.7916f, 0.5422f };

            for (int i = 0; i < 8; i++)
            {
                int row = i / 4;
                int col = i % 4;
                int idx = i;

                GameObject slotObj = new GameObject($"Slot_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                slotObj.transform.SetParent(win.transform, false);
                RectTransform sr = slotObj.GetComponent<RectTransform>();
                sr.anchorMin = new Vector2(colMinX[col], rowMinY[row]);
                sr.anchorMax = new Vector2(colMaxX[col], rowMaxY[row]);
                sr.offsetMin = Vector2.zero;
                sr.offsetMax = Vector2.zero;
                slotObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

                Button slotBtn = slotObj.GetComponent<Button>();
                slotBtn.onClick.AddListener(() => OnBagSlotClicked(idx));
                BagSlotDraggable drag = slotObj.AddComponent<BagSlotDraggable>();
                drag.menu = this;
                drag.slotIndex = idx;

                GameObject selObj = new GameObject("SelectedBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                selObj.transform.SetParent(slotObj.transform, false);
                RectTransform sbr = selObj.GetComponent<RectTransform>();
                sbr.anchorMin = new Vector2(-0.0847f, -0.0848f);
                sbr.anchorMax = new Vector2(1.0641f, 1.0614f);
                sbr.offsetMin = Vector2.zero;
                sbr.offsetMax = Vector2.zero;
                Image selImg = selObj.GetComponent<Image>();
                if (selectedBorderSprite != null)
                {
                    selImg.sprite = selectedBorderSprite;
                    selImg.type = Image.Type.Simple;
                    selImg.preserveAspect = false;
                    selImg.color = Color.white;
                }
                else
                {
                    selImg.color = new Color(0.95f, 0.82f, 0.45f, 0.85f);
                }
                selImg.raycastTarget = false;
                selObj.SetActive(false);
                bagSlotSelectedBorders[i] = selImg;

                GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iconObj.transform.SetParent(slotObj.transform, false);
                RectTransform ir = iconObj.GetComponent<RectTransform>();
                ir.anchorMin = new Vector2(0.16f, 0.24f);
                ir.anchorMax = new Vector2(0.84f, 0.88f);
                ir.offsetMin = Vector2.zero;
                ir.offsetMax = Vector2.zero;
                Image iconImg = iconObj.GetComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                iconObj.SetActive(false);
                bagSlotIcons[i] = iconImg;

                GameObject nameObj = new GameObject("Name", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                nameObj.transform.SetParent(slotObj.transform, false);
                RectTransform nr = nameObj.GetComponent<RectTransform>();
                nr.anchorMin = new Vector2(0.06f, 0.04f);
                nr.anchorMax = new Vector2(0.94f, 0.25f);
                nr.offsetMin = Vector2.zero;
                nr.offsetMax = Vector2.zero;
                TextMeshProUGUI nameTmp = nameObj.GetComponent<TextMeshProUGUI>();
                if (bodyFont != null) nameTmp.font = bodyFont;
                nameTmp.fontSize = 15;
                nameTmp.fontStyle = FontStyles.Bold;
                nameTmp.alignment = TextAlignmentOptions.Center;
                nameTmp.color = Color.white;
                nameTmp.raycastTarget = false;
                bagSlotNames[i] = nameTmp;
            }

            GameObject exBar = new GameObject("ExamineBar", typeof(RectTransform));
            exBar.transform.SetParent(win.transform, false);
            RectTransform ebr = exBar.GetComponent<RectTransform>();
            ebr.anchorMin = new Vector2(0.088f, 0.144f);
            ebr.anchorMax = new Vector2(0.920f, 0.266f);
            ebr.offsetMin = Vector2.zero;
            ebr.offsetMax = Vector2.zero;

            GameObject exTitleObj = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            exTitleObj.transform.SetParent(exBar.transform, false);
            RectTransform etr = exTitleObj.GetComponent<RectTransform>();
            etr.anchorMin = new Vector2(0.02f, 0.56f);
            etr.anchorMax = new Vector2(0.58f, 0.96f);
            etr.offsetMin = Vector2.zero;
            etr.offsetMax = Vector2.zero;
            bagExamineTitle = exTitleObj.GetComponent<TextMeshProUGUI>();
            if (bodyFont != null) bagExamineTitle.font = bodyFont;
            bagExamineTitle.fontSize = 18;
            bagExamineTitle.fontStyle = FontStyles.Bold;
            bagExamineTitle.alignment = TextAlignmentOptions.Left;
            bagExamineTitle.color = new Color(1f, 0.88f, 0.62f, 1f);
            bagExamineTitle.raycastTarget = false;

            GameObject exDescObj = new GameObject("Desc", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            exDescObj.transform.SetParent(exBar.transform, false);
            RectTransform edr = exDescObj.GetComponent<RectTransform>();
            edr.anchorMin = new Vector2(0.02f, 0.04f);
            edr.anchorMax = new Vector2(0.58f, 0.54f);
            edr.offsetMin = Vector2.zero;
            edr.offsetMax = Vector2.zero;
            bagExamineDesc = exDescObj.GetComponent<TextMeshProUGUI>();
            if (bodyFont != null) bagExamineDesc.font = bodyFont;
            bagExamineDesc.fontSize = 15;
            bagExamineDesc.alignment = TextAlignmentOptions.TopLeft;
            bagExamineDesc.color = new Color(0.95f, 0.92f, 0.94f, 1f);
            bagExamineDesc.raycastTarget = false;

            GameObject useBtnObj = new GameObject("UseButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
            useBtnObj.transform.SetParent(exBar.transform, false);
            RectTransform useBr = useBtnObj.GetComponent<RectTransform>();
            useBr.anchorMin = new Vector2(0.60f, 0.16f);
            useBr.anchorMax = new Vector2(0.78f, 0.84f);
            useBr.offsetMin = Vector2.zero;
            useBr.offsetMax = Vector2.zero;
            useBtnObj.GetComponent<Image>().color = new Color(0.18f, 0.44f, 0.48f, 0.96f);
            Outline useOl = useBtnObj.GetComponent<Outline>();
            useOl.effectColor = new Color(0.96f, 0.82f, 0.54f, 0.95f);
            useOl.effectDistance = new Vector2(1.4f, -1.4f);

            bagUseButton = useBtnObj.GetComponent<Button>();
            ColorBlock ucb = bagUseButton.colors;
            ucb.normalColor = Color.white;
            ucb.highlightedColor = new Color(1.16f, 1.12f, 1.04f, 1f);
            ucb.pressedColor = new Color(0.80f, 0.84f, 0.86f, 1f);
            bagUseButton.colors = ucb;
            bagUseButton.onClick.AddListener(OnUseClicked);

            GameObject useBtnTxtObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            useBtnTxtObj.transform.SetParent(useBtnObj.transform, false);
            Stretch(useBtnTxtObj.GetComponent<RectTransform>());
            TextMeshProUGUI useBtnTmp = useBtnTxtObj.GetComponent<TextMeshProUGUI>();
            if (bodyFont != null) useBtnTmp.font = bodyFont;
            useBtnTmp.text = "Use";
            useBtnTmp.fontSize = 18;
            useBtnTmp.fontStyle = FontStyles.Bold;
            useBtnTmp.alignment = TextAlignmentOptions.Center;
            useBtnTmp.color = new Color(1f, 0.96f, 0.86f, 1f);
            useBtnTmp.raycastTarget = false;
            useBtnObj.SetActive(false);

            GameObject exBtnObj = new GameObject("ExamineButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
            exBtnObj.transform.SetParent(exBar.transform, false);
            RectTransform exBr = exBtnObj.GetComponent<RectTransform>();
            exBr.anchorMin = new Vector2(0.80f, 0.16f);
            exBr.anchorMax = new Vector2(0.98f, 0.84f);
            exBr.offsetMin = Vector2.zero;
            exBr.offsetMax = Vector2.zero;
            exBtnObj.GetComponent<Image>().color = new Color(0.55f, 0.26f, 0.34f, 0.95f);
            Outline exOl = exBtnObj.GetComponent<Outline>();
            exOl.effectColor = new Color(0.96f, 0.82f, 0.54f, 0.95f);
            exOl.effectDistance = new Vector2(1.4f, -1.4f);

            bagExamineButton = exBtnObj.GetComponent<Button>();
            ColorBlock ecb = bagExamineButton.colors;
            ecb.normalColor = Color.white;
            ecb.highlightedColor = new Color(1.16f, 1.08f, 0.96f, 1f);
            ecb.pressedColor = new Color(0.84f, 0.78f, 0.74f, 1f);
            bagExamineButton.colors = ecb;
            bagExamineButton.onClick.AddListener(OnExamineClicked);

            GameObject exBtnTxtObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            exBtnTxtObj.transform.SetParent(exBtnObj.transform, false);
            Stretch(exBtnTxtObj.GetComponent<RectTransform>());
            TextMeshProUGUI exBtnTmp = exBtnTxtObj.GetComponent<TextMeshProUGUI>();
            if (bodyFont != null) exBtnTmp.font = bodyFont;
            exBtnTmp.text = "Examine";
            exBtnTmp.fontSize = 18;
            exBtnTmp.fontStyle = FontStyles.Bold;
            exBtnTmp.alignment = TextAlignmentOptions.Center;
            exBtnTmp.color = new Color(1f, 0.94f, 0.82f, 1f);
            exBtnTmp.raycastTarget = false;
            exBtnTxtObj.SetActive(true);
            exBtnObj.SetActive(false);

            // Prompt toast banner inside bag window for invalid item-use feedback
            toastBanner = new GameObject("BagPromptToast", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(CanvasGroup));
            toastBanner.transform.SetParent(win.transform, false);
            RectTransform trt = toastBanner.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.16f, 0.875f);
            trt.anchorMax = new Vector2(0.84f, 0.955f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            toastBanner.GetComponent<Image>().color = new Color(0.28f, 0.08f, 0.12f, 0.96f);
            Outline tol = toastBanner.GetComponent<Outline>();
            tol.effectColor = new Color(0.96f, 0.72f, 0.48f, 0.95f);
            tol.effectDistance = new Vector2(1.5f, -1.5f);
            toastCg = toastBanner.GetComponent<CanvasGroup>();
            toastCg.alpha = 0f;
            toastCg.blocksRaycasts = false;

            GameObject toastTxtObj = new GameObject("ToastText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            toastTxtObj.transform.SetParent(toastBanner.transform, false);
            Stretch(toastTxtObj.GetComponent<RectTransform>());
            toastText = toastTxtObj.GetComponent<TextMeshProUGUI>();
            if (bodyFont != null) toastText.font = bodyFont;
            toastText.fontSize = 18;
            toastText.fontStyle = FontStyles.Bold;
            toastText.alignment = TextAlignmentOptions.Center;
            toastText.color = new Color(1f, 0.92f, 0.82f, 1f);
            toastText.raycastTarget = false;
            toastBanner.SetActive(false);

            bagPanel.SetActive(false);
        }

        if (previewModal == null)
        {
            previewModal = new GameObject("BagItemPreviewModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(CanvasGroup));
            previewModal.transform.SetParent(transform, false);
            Stretch(previewModal.GetComponent<RectTransform>());
            previewModal.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.65f);
            Button closePrevBtn = previewModal.GetComponent<Button>();
            closePrevBtn.transition = Selectable.Transition.None;
            closePrevBtn.onClick.AddListener(ClosePreview);
            previewModalCg = previewModal.GetComponent<CanvasGroup>();
            previewModalCg.alpha = 0f;
            previewModalCg.interactable = false;
            previewModalCg.blocksRaycasts = false;

            GameObject haloObj = new GameObject("InspectHaloGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            haloObj.transform.SetParent(previewModal.transform, false);
            RectTransform hr = haloObj.GetComponent<RectTransform>();
            hr.anchorMin = new Vector2(0.24f, 0.25f);
            hr.anchorMax = new Vector2(0.76f, 0.99f);
            hr.offsetMin = Vector2.zero;
            hr.offsetMax = Vector2.zero;
            Image hImg = haloObj.GetComponent<Image>();
            hImg.sprite = LoadResourceSprite("inspect_halo_glow");
            hImg.preserveAspect = true;
            hImg.color = new Color(1f, 0.99f, 0.95f, 0.95f);
            hImg.raycastTarget = false;

            GameObject pImgObj = new GameObject("PreviewItemImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            pImgObj.transform.SetParent(previewModal.transform, false);
            RectTransform pr = pImgObj.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(0.31f, 0.305f);
            pr.anchorMax = new Vector2(0.69f, 0.965f);
            pr.offsetMin = Vector2.zero;
            pr.offsetMax = Vector2.zero;
            previewItemImage = pImgObj.GetComponent<Image>();
            previewItemImage.preserveAspect = true;
            previewItemImage.color = Color.white;
            previewItemImage.raycastTarget = false;

            previewModal.SetActive(false);
        }
    }

    public void ToggleBag()
    {
        NotebookMenu nb = GetComponent<NotebookMenu>();
        if (nb != null && nb.IsOpen) return;

        EnsureBagUI();
        if (bagPanel == null) return;

        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        if (!bagPanel.activeSelf)
        {
            if (activeTargetHandler == null && targetResolver != null)
            {
                activeTargetHandler = targetResolver();
            }
            bagPanel.transform.SetAsLastSibling();
            RefreshBagUI();
            bagPanel.SetActive(true);
            if (bagAnimCoroutine != null) StopCoroutine(bagAnimCoroutine);
            bagAnimCoroutine = StartCoroutine(AnimateBagRoutine(true));
        }
        else
        {
            CloseBag();
        }
    }

    public void CloseBag()
    {
        activeTargetHandler = null;
        if (toastCoroutine != null) { StopCoroutine(toastCoroutine); toastCoroutine = null; }
        if (toastBanner != null) toastBanner.SetActive(false);
        if (bagPanel == null || !bagPanel.activeSelf) return;
        if (bagAnimCoroutine != null) StopCoroutine(bagAnimCoroutine);
        bagAnimCoroutine = StartCoroutine(AnimateBagRoutine(false));
    }

    public void RefreshBagUI()
    {
        if (bagBadgeText != null) bagBadgeText.text = GameInventory.Items.Count.ToString();
        selectedBagSlot = -1;

        for (int i = 0; i < 8; i++)
        {
            if (bagSlotSelectedBorders[i] != null) bagSlotSelectedBorders[i].gameObject.SetActive(false);
            if (i < GameInventory.Items.Count)
            {
                string itemName = GameInventory.Items[i];
                if (bagSlotIcons[i] != null)
                {
                    bagSlotIcons[i].sprite = LoadResourceSprite(GameInventory.GetIconResource(itemName));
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
                if (bagSlotNames[i] != null) bagSlotNames[i].text = "";
            }
        }

        if (bagExamineTitle != null) bagExamineTitle.text = "Bag";
        if (bagExamineDesc != null)
        {
            bagExamineDesc.text = "Click an item to select and inspect it.";
            bagExamineDesc.color = new Color(0.95f, 0.92f, 0.94f, 1f);
        }
        if (bagUseButton != null) bagUseButton.gameObject.SetActive(false);
        if (bagExamineButton != null) bagExamineButton.gameObject.SetActive(false);
    }

    private void OnBagSlotClicked(int slotIdx)
    {
        if (isDraggingSlot) return;
        if (slotIdx < 0 || slotIdx >= GameInventory.Items.Count) return;
        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        selectedBagSlot = slotIdx;
        for (int i = 0; i < 8; i++)
        {
            if (bagSlotSelectedBorders[i] != null)
            {
                bagSlotSelectedBorders[i].gameObject.SetActive(i == slotIdx);
            }
        }

        if (slotSelectAnimCoroutine != null) StopCoroutine(slotSelectAnimCoroutine);
        slotSelectAnimCoroutine = StartCoroutine(AnimateSlotSelectionRoutine(slotIdx));

        string itemName = GameInventory.Items[slotIdx];
        if (bagExamineTitle != null) bagExamineTitle.text = itemName;
        if (bagExamineDesc != null)
        {
            bagExamineDesc.text = GameInventory.GetDescription(itemName);
            bagExamineDesc.color = new Color(0.95f, 0.92f, 0.94f, 1f);
        }
        if (bagUseButton != null) bagUseButton.gameObject.SetActive(true);
        if (bagExamineButton != null) bagExamineButton.gameObject.SetActive(true);
    }

    private IEnumerator AnimateSlotSelectionRoutine(int slotIdx)
    {
        Image borderImg = bagSlotSelectedBorders[slotIdx];
        RectTransform borderRt = borderImg != null ? borderImg.GetComponent<RectTransform>() : null;
        RectTransform iconRt = bagSlotIcons[slotIdx] != null ? bagSlotIcons[slotIdx].GetComponent<RectTransform>() : null;

        float elapsed = 0f;
        float dur = 0.18f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float smooth = Mathf.SmoothStep(0f, 1f, t);

            if (borderImg != null) borderImg.color = new Color(1f, 1f, 1f, smooth);
            if (borderRt != null)
            {
                float bs = Mathf.Lerp(1.10f, 1.0f, smooth);
                borderRt.localScale = new Vector3(bs, bs, 1f);
            }
            if (iconRt != null)
            {
                float isc = t < 0.5f
                    ? Mathf.Lerp(1f, 1.12f, Mathf.SmoothStep(0f, 1f, t / 0.5f))
                    : Mathf.Lerp(1.12f, 1.0f, Mathf.SmoothStep(0f, 1f, (t - 0.5f) / 0.5f));
                iconRt.localScale = new Vector3(isc, isc, 1f);
            }
            yield return null;
        }

        if (borderImg != null) borderImg.color = Color.white;
        if (borderRt != null) borderRt.localScale = Vector3.one;
        if (iconRt != null) iconRt.localScale = Vector3.one;
        slotSelectAnimCoroutine = null;
    }

    private bool BeginSlotDrag(int slotIdx, Vector2 screenPos)
    {
        if (slotIdx < 0 || slotIdx >= GameInventory.Items.Count) return false;
        isDraggingSlot = true;
        selectedBagSlot = slotIdx;
        draggingItemName = GameInventory.Items[slotIdx];

        if (dragGhostObj == null)
        {
            dragGhostObj = new GameObject("BagDragGhost", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            dragGhostObj.transform.SetParent(transform, false);
            RectTransform gr = dragGhostObj.GetComponent<RectTransform>();
            gr.sizeDelta = new Vector2(84f, 84f);
            dragGhostImg = dragGhostObj.GetComponent<Image>();
            dragGhostImg.preserveAspect = true;
            dragGhostImg.raycastTarget = false;
        }
        dragGhostImg.sprite = LoadResourceSprite(GameInventory.GetIconResource(draggingItemName));
        dragGhostImg.color = Color.white;
        dragGhostObj.transform.SetAsLastSibling();
        dragGhostObj.SetActive(true);
        UpdateSlotDrag(screenPos);

        if (bagPanelCg != null)
        {
            bagPanelCg.alpha = 0f;
            bagPanelCg.blocksRaycasts = false;
            bagPanelCg.interactable = false;
        }
        if (toastBanner != null) toastBanner.SetActive(false);
        dragHoverHandler?.Invoke(true, draggingItemName, screenPos);
        return true;
    }

    private void UpdateSlotDrag(Vector2 screenPos)
    {
        if (dragGhostObj == null) return;
        dragGhostObj.transform.position = screenPos;
        dragHoverHandler?.Invoke(true, draggingItemName, screenPos);
    }

    private void EndSlotDrag(int slotIdx, Vector2 screenPos)
    {
        isDraggingSlot = false;
        if (dragGhostObj != null) dragGhostObj.SetActive(false);
        dragHoverHandler?.Invoke(false, draggingItemName, screenPos);

        string droppedItem = draggingItemName;
        draggingItemName = "";

        string feedback = "";
        if (screenDropHandler != null && screenDropHandler(droppedItem, screenPos, out feedback))
        {
            RefreshBagUI();
            activeTargetHandler = null;
            if (bagPanelCg != null)
            {
                bagPanelCg.alpha = 0f;
                bagPanelCg.interactable = false;
                bagPanelCg.blocksRaycasts = false;
            }
            if (bagPanel != null) bagPanel.SetActive(false);
            return;
        }

        // Dropped outside or on wrong target: restore bag panel cleanly
        if (bagPanel != null && bagPanel.activeSelf && bagPanelCg != null)
        {
            bagPanelCg.alpha = 1f;
            bagPanelCg.interactable = true;
            bagPanelCg.blocksRaycasts = true;
            OnBagSlotClicked(slotIdx);
            if (!string.IsNullOrEmpty(feedback))
            {
                if (clickClip != null && audioSource != null)
                {
                    audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume * 0.7f);
                }
                if (bagExamineDesc != null)
                {
                    bagExamineDesc.text = feedback;
                    bagExamineDesc.color = new Color(1f, 0.66f, 0.56f, 1f);
                }
                ShowToast(feedback);
            }
        }
    }

    private void OnUseClicked()
    {
        if (selectedBagSlot < 0 || selectedBagSlot >= GameInventory.Items.Count) return;
        string itemName = GameInventory.Items[selectedBagSlot];
        BagTargetUseHandler handler = activeTargetHandler != null ? activeTargetHandler : (targetResolver != null ? targetResolver() : null);

        string feedback = "This item cannot be used on this specific item.";
        if (handler != null && handler(itemName, out feedback))
        {
            RefreshBagUI();
            CloseBag();
            return;
        }

        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume * 0.7f);
        }
        if (string.IsNullOrEmpty(feedback)) feedback = "This item cannot be used on this specific item.";
        if (bagExamineDesc != null)
        {
            bagExamineDesc.text = feedback;
            bagExamineDesc.color = new Color(1f, 0.66f, 0.56f, 1f);
        }
        ShowToast(feedback);
    }

    private void ShowToast(string message)
    {
        if (toastBanner == null || toastText == null) return;
        toastText.text = message;
        toastBanner.SetActive(true);
        if (toastCoroutine != null) StopCoroutine(toastCoroutine);
        toastCoroutine = StartCoroutine(ToastRoutine());
    }

    private IEnumerator ToastRoutine()
    {
        if (toastCg != null) toastCg.alpha = 0f;
        float elapsed = 0f;
        while (elapsed < 0.16f)
        {
            elapsed += Time.unscaledDeltaTime;
            if (toastCg != null) toastCg.alpha = Mathf.Clamp01(elapsed / 0.16f);
            yield return null;
        }
        if (toastCg != null) toastCg.alpha = 1f;
        yield return new WaitForSecondsRealtime(2.0f);
        elapsed = 0f;
        while (elapsed < 0.25f)
        {
            elapsed += Time.unscaledDeltaTime;
            if (toastCg != null) toastCg.alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(elapsed / 0.25f));
            yield return null;
        }
        if (toastCg != null) toastCg.alpha = 0f;
        toastBanner.SetActive(false);
        toastCoroutine = null;
    }

    private void OnExamineClicked()
    {
        if (selectedBagSlot < 0 || selectedBagSlot >= GameInventory.Items.Count) return;
        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }

        string itemName = GameInventory.Items[selectedBagSlot];
        if (previewItemImage != null)
        {
            previewItemImage.sprite = LoadResourceSprite(GameInventory.GetIconResource(itemName));
        }

        CloseBag();
        if (previewModal != null)
        {
            previewModal.transform.SetAsLastSibling();
            previewModal.SetActive(true);
            if (previewModalCg != null)
            {
                previewModalCg.interactable = true;
                previewModalCg.blocksRaycasts = true;
                if (previewAnimCoroutine != null) StopCoroutine(previewAnimCoroutine);
                previewAnimCoroutine = StartCoroutine(FadeGroupRoutine(previewModalCg, 1f, 0.22f, false));
            }
        }
    }

    private void ClosePreview()
    {
        if (previewModal == null || !previewModal.activeSelf) return;
        if (clickClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clickClip, SettingsMenu.GlobalSoundVolume);
        }
        if (previewModalCg != null)
        {
            previewModalCg.interactable = false;
            previewModalCg.blocksRaycasts = false;
            if (previewAnimCoroutine != null) StopCoroutine(previewAnimCoroutine);
            previewAnimCoroutine = StartCoroutine(FadeGroupRoutine(previewModalCg, 0f, 0.18f, true));
        }
    }

    private IEnumerator AnimateBagRoutine(bool opening)
    {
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

    private IEnumerator FadeGroupRoutine(CanvasGroup cg, float targetAlpha, float duration, bool deactivateOnZero)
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
        if (deactivateOnZero && targetAlpha <= 0.01f) previewModal.SetActive(false);
        previewAnimCoroutine = null;
    }

    private static Sprite LoadResourceSprite(string resourceName)
    {
        Sprite sp = Resources.Load<Sprite>(resourceName);
        if (sp == null)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourceName);
            if (tex != null) sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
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
