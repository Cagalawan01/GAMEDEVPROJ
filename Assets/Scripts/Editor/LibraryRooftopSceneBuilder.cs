#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

[InitializeOnLoad]
public static class LibraryRooftopSceneBuilder
{
    private const string SCENE_PATH = "Assets/Scenes/LibraryRooftopScene.unity";
    private const string BUILD_KEY = "LibraryRooftopScene_Built_V4";

    static LibraryRooftopSceneBuilder()
    {
        EditorApplication.update += RunOnce;
    }

    private static void RunOnce()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
        {
            if (EditorApplication.isPlaying && (!File.Exists(SCENE_PATH) || !SessionState.GetBool(BUILD_KEY, false)))
            {
                EditorApplication.isPlaying = false;
            }
            return;
        }
        EditorApplication.update -= RunOnce;

        if (!File.Exists(SCENE_PATH) || !SessionState.GetBool(BUILD_KEY, false))
        {
            SessionState.SetBool(BUILD_KEY, true);
            BuildLibraryRooftopScene();
        }
        RegisterInBuildSettings();
    }

    [MenuItem("Tools/Build Library Rooftop Scene")]
    public static void BuildLibraryRooftopScene()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
        {
            Debug.LogWarning("[LibraryRooftopSceneBuilder] Cannot build scene while Play Mode is active.");
            return;
        }

        string activeScenePath = SceneManager.GetActiveScene().path;
        EnsureSceneFolder();
        EnsureSpriteImporter("Assets/Resources/bg_library_afternoon.png");
        EnsureSpriteImporter("Assets/Resources/bg_rooftop_afternoon.png");
        EnsureSpriteImporter("Assets/Resources/oliver_neutral.png");
        EnsureSpriteImporter("Assets/Resources/oliver_talking.png");
        EnsureSpriteImporter("Assets/Resources/lily_tea.png");
        EnsureSpriteImporter("Assets/Resources/item_rooftop_key.png");
        EnsureSpriteImporter("Assets/Resources/item_overdue_ledger_slip.png");
        EnsureSpriteImporter("Assets/Resources/prop_overdue_slip_desk.png");
        EnsureSpriteImporter("Assets/Resources/prop_library_hook_empty.png");
        EnsureSpriteImporter("Assets/Resources/prop_library_desk_empty.png");
        EnsureSpriteImporter("Assets/Resources/prop_library_shelf_front.png");

        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            esObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            esObj.AddComponent<StandaloneInputModule>();
#endif
        }

        GameObject bgmObj = new GameObject("BGM");
        AudioSource bgmSource = bgmObj.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.clip = Resources.Load<AudioClip>("library_bgm");

        AudioSource sfxSource = bgmObj.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        GameObject canvasObj = new GameObject("LibraryRooftopCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        TMP_FontAsset mainFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        TMP_FontAsset menuFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Buttons/Fonts/BLKCHCRY SDF.asset");
        if (menuFont == null) menuFont = mainFont;
        AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sound Effect/click.mp3");
        if (clickClip == null) clickClip = Resources.Load<AudioClip>("click");
        AudioClip hoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sound Effect/hover.mp3");
        if (hoverClip == null) hoverClip = Resources.Load<AudioClip>("hover");

        // 1. Background
        GameObject bgObj = CreateFullStretchUI("LibraryRooftopBackground", canvasObj.transform);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.sprite = LoadSprite("bg_library_afternoon");
        bgImg.color = Color.white;

        // Clean wood cover patches revealed once Rooftop Key / Overdue Slip are picked up
        GameObject hookEmptyObj = CreateAnchorRect("LibraryHookEmptyPatch", canvasObj.transform, new Vector2(0.146f, 0.628f), new Vector2(0.178f, 0.696f));
        Image hookEmptyImg = hookEmptyObj.AddComponent<Image>();
        hookEmptyImg.sprite = LoadSprite("prop_library_hook_empty");
        hookEmptyImg.raycastTarget = false;
        hookEmptyObj.SetActive(false);

        GameObject deskEmptyObj = CreateAnchorRect("LibraryDeskEmptyPatch", canvasObj.transform, new Vector2(0.138f, 0.294f), new Vector2(0.250f, 0.360f));
        Image deskEmptyImg = deskEmptyObj.AddComponent<Image>();
        deskEmptyImg.sprite = LoadSprite("prop_library_desk_empty");
        deskEmptyImg.raycastTarget = false;
        deskEmptyObj.SetActive(false);

        // Soft floor contact shadow under Lily's shoes angled toward bookcase shade
        GameObject lilyShadowObj = CreateAnchorRect("LilyShadow", canvasObj.transform, new Vector2(0.488f, 0.312f), new Vector2(0.562f, 0.338f));
        Image lilyShadowImg = lilyShadowObj.AddComponent<Image>();
        lilyShadowImg.sprite = LoadSprite("courtyard_char_shadow");
        lilyShadowImg.color = new Color(0.14f, 0.09f, 0.06f, 0.65f);
        lilyShadowImg.raycastTarget = false;
        lilyShadowObj.SetActive(false);

        // Lily standing quietly full-body tucked behind bookcase #1 holding two teacups
        GameObject lilyWorldObj = CreateAnchorRect("LilyInWorld", canvasObj.transform, new Vector2(0.468f, 0.320f), new Vector2(0.605f, 0.685f));
        Image lilyWorldImg = lilyWorldObj.AddComponent<Image>();
        lilyWorldImg.sprite = LoadSprite("lily_tea");
        lilyWorldImg.preserveAspect = true;
        lilyWorldImg.color = new Color(0.96f, 0.94f, 0.92f, 1f);
        lilyWorldImg.raycastTarget = false;
        CanvasGroup lilyWorldCg = lilyWorldObj.AddComponent<CanvasGroup>();
        lilyWorldCg.alpha = 0f;
        lilyWorldObj.SetActive(false);

        // Bookcase front strip occluding Lily's left edge cleanly down to the floor line
        GameObject shelfFrontObj = CreateAnchorRect("LibraryShelfFrontOverlay", canvasObj.transform, new Vector2(0.468f, 0.232f), new Vector2(0.512f, 0.890f));
        Image shelfFrontImg = shelfFrontObj.AddComponent<Image>();
        shelfFrontImg.sprite = LoadSprite("prop_library_shelf_front");
        shelfFrontImg.raycastTarget = false;
        shelfFrontObj.SetActive(false);

        // 2. Interactive Halos & Hotspots
        //    Gold glow = Required Rooftop Key (pillar behind Oliver's desk)
        GameObject keyHaloObj = CreateAnchorRect("RooftopKeyHalo", canvasObj.transform, new Vector2(0.122f, 0.625f), new Vector2(0.194f, 0.770f));
        Image keyHaloImg = keyHaloObj.AddComponent<Image>();
        keyHaloImg.sprite = LoadSprite("inspect_halo_glow");
        keyHaloImg.preserveAspect = true;
        keyHaloImg.color = new Color(1f, 0.86f, 0.32f, 0.6f);
        keyHaloImg.raycastTarget = false;

        Button rooftopKeyBtn = CreateHotspotButton("RooftopKeyHotspot", canvasObj.transform, new Vector2(0.132f, 0.640f), new Vector2(0.184f, 0.755f), null, true);

        //    Silver glow = Optional Overdue Ledger Slip (lying on Oliver's desk)
        GameObject slipHaloObj = CreateAnchorRect("OverdueSlipHalo", canvasObj.transform, new Vector2(0.130f, 0.278f), new Vector2(0.262f, 0.372f));
        Image slipHaloImg = slipHaloObj.AddComponent<Image>();
        slipHaloImg.sprite = LoadSprite("inspect_halo_glow");
        slipHaloImg.preserveAspect = true;
        slipHaloImg.color = new Color(0.84f, 0.90f, 1f, 0.5f);
        slipHaloImg.raycastTarget = false;

        Button overdueSlipBtn = CreateHotspotButton("OverdueSlipHotspot", canvasObj.transform, new Vector2(0.140f, 0.294f), new Vector2(0.250f, 0.356f), null, true);

        //    Stairwell Door (far back wall in Library) + Tab/Drag highlight overlay
        Button stairwellDoorBtn = CreateHotspotButton("StairwellDoorHotspot", canvasObj.transform, new Vector2(0.621f, 0.467f), new Vector2(0.671f, 0.676f), null, false);
        GameObject doorHlObj = CreateFullStretchUI("StairwellTabHighlight", stairwellDoorBtn.transform);
        Image stairwellHlImg = doorHlObj.AddComponent<Image>();
        stairwellHlImg.color = new Color(1f, 0.92f, 0.55f, 0f);
        stairwellHlImg.raycastTarget = false;

        Button eastTableBtn = CreateHotspotButton("EastTableHotspot", canvasObj.transform, new Vector2(0.675f, 0.160f), new Vector2(0.940f, 0.430f), null, false);
        Button lilyShelfBtn = CreateHotspotButton("LilyBehindShelfHotspot", canvasObj.transform, new Vector2(0.495f, 0.320f), new Vector2(0.585f, 0.685f), null, false);

        // 3. Portrait Slots
        CreatePortraitSlot("CenterPortrait", canvasObj.transform, new Vector2(0.31f, 0.13f), new Vector2(0.69f, 0.95f), out Image centerImg, out CanvasGroup centerCg);
        CreatePortraitSlot("LeftPortrait", canvasObj.transform, new Vector2(0.08f, 0.13f), new Vector2(0.46f, 0.95f), out Image leftImg, out CanvasGroup leftCg);
        CreatePortraitSlot("RightPortrait", canvasObj.transform, new Vector2(0.54f, 0.13f), new Vector2(0.92f, 0.95f), out Image rightImg, out CanvasGroup rightCg);

        // 4. InspectModal (matching Scene 1/2/3 close-up halo style)
        GameObject inspectModalObj = CreateFullStretchUI("InspectModal", canvasObj.transform);
        inspectModalObj.AddComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.60f);
        Button inspectCloseBtn = inspectModalObj.AddComponent<Button>();
        inspectCloseBtn.transition = Selectable.Transition.None;
        CanvasGroup inspectModalCg = inspectModalObj.AddComponent<CanvasGroup>();
        inspectModalCg.alpha = 0f;
        inspectModalCg.interactable = false;
        inspectModalCg.blocksRaycasts = false;

        GameObject inspectHaloObj = CreateAnchorRect("InspectHaloGlow", inspectModalObj.transform, new Vector2(0.24f, 0.25f), new Vector2(0.76f, 0.99f));
        Image inspectHaloImg = inspectHaloObj.AddComponent<Image>();
        inspectHaloImg.sprite = LoadSprite("inspect_halo_glow");
        inspectHaloImg.preserveAspect = true;
        inspectHaloImg.color = new Color(1f, 0.99f, 0.95f, 0.95f);
        inspectHaloImg.raycastTarget = false;

        GameObject inspectItemObj = CreateAnchorRect("InspectItemImage", inspectModalObj.transform, new Vector2(0.31f, 0.305f), new Vector2(0.69f, 0.965f));
        Image inspectItemImg = inspectItemObj.AddComponent<Image>();
        inspectItemImg.preserveAspect = true;
        inspectItemImg.color = Color.white;
        inspectItemImg.raycastTarget = false;
        inspectModalObj.SetActive(false);

        // 5. DialogueBox
        GameObject dBoxObj = CreateAnchorRect("DialogueBox", canvasObj.transform, new Vector2(0.07f, 0.04f), new Vector2(0.93f, 0.29f));
        dBoxObj.AddComponent<Image>().color = new Color(0.03f, 0.06f, 0.12f, 0.96f);

        GameObject dFrameObj = CreateFullStretchUI("DialogueFrame", dBoxObj.transform);
        Image dFrameImg = dFrameObj.AddComponent<Image>();
        dFrameImg.sprite = LoadSprite("vn_dialogue_box");
        dFrameImg.type = Image.Type.Sliced;
        dFrameImg.color = Color.white;
        dFrameImg.raycastTarget = false;

        GameObject namePlateObj = CreateAnchorRect("SpeakerPlate", dBoxObj.transform, new Vector2(0.025f, 0.84f), new Vector2(0.25f, 1.13f));
        Image plateImg = namePlateObj.AddComponent<Image>();
        plateImg.sprite = LoadSprite("vn_speaker_plate");
        plateImg.type = Image.Type.Sliced;
        plateImg.color = Color.white;
        plateImg.raycastTarget = false;

        GameObject spkTextObj = CreateFullStretchUI("SpeakerName", namePlateObj.transform);
        TextMeshProUGUI speakerTmp = spkTextObj.AddComponent<TextMeshProUGUI>();
        if (menuFont != null) speakerTmp.font = menuFont;
        speakerTmp.fontSize = 28;
        speakerTmp.alignment = TextAlignmentOptions.Center;
        speakerTmp.color = new Color(0.94f, 0.97f, 1f, 1f);
        speakerTmp.raycastTarget = false;

        GameObject dlgTextObj = CreateAnchorRect("DialogueText", dBoxObj.transform, new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.80f));
        TextMeshProUGUI dlgTmp = dlgTextObj.AddComponent<TextMeshProUGUI>();
        if (mainFont != null) dlgTmp.font = mainFont;
        dlgTmp.fontSize = 27;
        dlgTmp.alignment = TextAlignmentOptions.TopLeft;
        dlgTmp.color = new Color(0.93f, 0.96f, 0.99f, 1f);
        dlgTmp.raycastTarget = false;

        // 6. InspectActionBar (Take / Dismiss / Open Bag)
        GameObject inspectActionBar = CreateAnchorRect("InspectActionBar", canvasObj.transform, new Vector2(0.36f, 0.305f), new Vector2(0.64f, 0.365f));
        Button takeBtn = CreateInspectActionBtn("TakeButton", inspectActionBar.transform, "Take Item", new Vector2(0.02f, 0f), new Vector2(0.48f, 1f), mainFont);
        Button dismissBtn = CreateInspectActionBtn("DismissButton", inspectActionBar.transform, "Dismiss", new Vector2(0.52f, 0f), new Vector2(0.98f, 1f), mainFont);
        Button openBagBtn = CreateInspectActionBtn("OpenBagButton", inspectActionBar.transform, "Open Bag", new Vector2(0.24f, 0f), new Vector2(0.76f, 1f), mainFont);
        inspectActionBar.SetActive(false);

        // 7. Objective Tracker (Sakura ribbon prompt aligned identically)
        GameObject objPanel = new GameObject("ObjectiveTracker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        objPanel.transform.SetParent(canvasObj.transform, false);
        RectTransform objRect = objPanel.GetComponent<RectTransform>();
        objRect.anchorMin = new Vector2(1f, 1f);
        objRect.anchorMax = new Vector2(1f, 1f);
        objRect.pivot = new Vector2(1f, 1f);
        objRect.anchoredPosition = new Vector2(610f, -18f);
        objRect.sizeDelta = new Vector2(570f, 250f);

        Image objFrame = objPanel.GetComponent<Image>();
        objFrame.sprite = LoadSprite("tutorial_prompt_frame");
        objFrame.preserveAspect = true;
        objFrame.color = Color.white;
        objFrame.raycastTarget = false;
        CanvasGroup objCg = objPanel.GetComponent<CanvasGroup>();
        objCg.alpha = 0f;
        objCg.interactable = false;
        objCg.blocksRaycasts = false;

        TextMeshProUGUI objTitle = CreateTMP(objPanel.transform, "TitleText", new Vector2(0.158f, 0.650f), new Vector2(0.600f, 0.760f), mainFont, 17, FontStyles.Normal, TextAlignmentOptions.TopLeft, new Color(1f, 0.94f, 0.76f, 1f));
        objTitle.text = "ITEM GATE: Rooftop Key";
        TextMeshProUGUI objBody = CreateTMP(objPanel.transform, "BodyText", new Vector2(0.075f, 0.365f), new Vector2(0.895f, 0.605f), mainFont, 17, FontStyles.Normal, TextAlignmentOptions.TopLeft, Color.white);
        objBody.text = "Take the Rooftop Key behind Oliver's desk, then use it on the stairwell door.";
        TextMeshProUGUI reqLabel = CreateTMP(objPanel.transform, "RequiredLabel", new Vector2(0.610f, 0.242f), new Vector2(0.762f, 0.352f), mainFont, 16, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.38f, 0.16f, 0.20f, 1f));
        reqLabel.text = "Required";
        TextMeshProUGUI objCounter = CreateTMP(objPanel.transform, "TrackerText", new Vector2(0.768f, 0.252f), new Vector2(0.855f, 0.332f), mainFont, 15, FontStyles.Normal, TextAlignmentOptions.Center, Color.white);
        objCounter.text = "0/1";

        GameObject chkObj = new GameObject("CheckBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        chkObj.transform.SetParent(objPanel.transform, false);
        RectTransform chkRt = chkObj.GetComponent<RectTransform>();
        chkRt.anchorMin = new Vector2(0.900f, 0.292f);
        chkRt.anchorMax = new Vector2(0.900f, 0.292f);
        chkRt.pivot = new Vector2(0.5f, 0.5f);
        chkRt.sizeDelta = new Vector2(24f, 24f);
        chkRt.localScale = Vector3.zero;
        Image chkImg = chkObj.GetComponent<Image>();
        chkImg.color = new Color(0.14f, 0.72f, 0.45f, 0.98f);
        chkImg.raycastTarget = false;
        Outline chkOutline = chkObj.GetComponent<Outline>();
        chkOutline.effectColor = new Color(0.85f, 1f, 0.92f, 0.95f);
        chkOutline.effectDistance = new Vector2(1.2f, -1.2f);

        GameObject tickPivotObj = new GameObject("TickPivot", typeof(RectTransform));
        tickPivotObj.transform.SetParent(chkObj.transform, false);
        RectTransform tpRt = tickPivotObj.GetComponent<RectTransform>();
        tpRt.anchorMin = new Vector2(0.5f, 0.5f);
        tpRt.anchorMax = new Vector2(0.5f, 0.5f);
        tpRt.anchoredPosition = new Vector2(-1f, -2f);
        tpRt.localRotation = Quaternion.Euler(0f, 0f, -45f);
        RectTransform tickShort = CreateTickBar(tickPivotObj.transform, "Short", new Vector2(-5f, 4f), new Vector2(0f, 1f), new Vector2(3.2f, 7f));
        RectTransform tickLong = CreateTickBar(tickPivotObj.transform, "Long", new Vector2(-5f, -2.5f), new Vector2(0f, 0.5f), new Vector2(13f, 3.2f));
        objPanel.SetActive(false);

        // 8. HUD Settings + In-Game Popups
        GameObject settingsBtnObj = new GameObject("SettingsIconButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        settingsBtnObj.transform.SetParent(canvasObj.transform, false);
        RectTransform sbRt = settingsBtnObj.GetComponent<RectTransform>();
        sbRt.anchorMin = new Vector2(0.03f, 0.92f);
        sbRt.anchorMax = new Vector2(0.03f, 0.92f);
        sbRt.pivot = new Vector2(0f, 0.5f);
        sbRt.anchoredPosition = Vector2.zero;
        sbRt.sizeDelta = new Vector2(74f, 74f);
        Image sbImg = settingsBtnObj.GetComponent<Image>();
        sbImg.sprite = LoadSprite("settings_gear_icon");
        sbImg.preserveAspect = true;
        Button settingsBtn = settingsBtnObj.GetComponent<Button>();

        SettingsMenu settingsMenu = SchoolSceneBuilder.BuildInGameSettingsPopup(canvas, bgmSource, menuFont, clickClip, hoverClip, out GameObject settingsPanelObj);
        SaveArchiveMenu archiveMenu = SaveArchiveBuilder.BuildSaveArchiveForCanvas(canvas, null, true);
        SerializedObject smSo = new SerializedObject(settingsMenu);
        SerializedProperty saProp = smSo.FindProperty("saveArchiveMenu");
        if (saProp != null) saProp.objectReferenceValue = archiveMenu;
        smSo.ApplyModifiedProperties();

        // 9. Fade Overlay
        GameObject fadeObj = CreateFullStretchUI("FadeOverlay", canvasObj.transform);
        fadeObj.AddComponent<Image>().color = Color.black;
        CanvasGroup fadeCg = fadeObj.AddComponent<CanvasGroup>();
        fadeCg.alpha = 1f;
        fadeCg.blocksRaycasts = true;

        // 10. Wire Controller
        LibraryRooftopController ctrl = canvasObj.AddComponent<LibraryRooftopController>();
        SerializedObject so = new SerializedObject(ctrl);
        so.FindProperty("backgroundImage").objectReferenceValue = bgImg;
        so.FindProperty("libraryHookEmptyPatch").objectReferenceValue = hookEmptyObj;
        so.FindProperty("libraryDeskEmptyPatch").objectReferenceValue = deskEmptyObj;
        so.FindProperty("lilyShadowObject").objectReferenceValue = lilyShadowObj;
        so.FindProperty("lilyInWorldImage").objectReferenceValue = lilyWorldImg;
        so.FindProperty("lilyInWorldCg").objectReferenceValue = lilyWorldCg;
        so.FindProperty("libraryShelfFrontOverlay").objectReferenceValue = shelfFrontObj;
        so.FindProperty("bgmSource").objectReferenceValue = bgmSource;
        so.FindProperty("sfxSource").objectReferenceValue = sfxSource;
        so.FindProperty("clickClip").objectReferenceValue = clickClip;
        so.FindProperty("hoverClip").objectReferenceValue = hoverClip;
        so.FindProperty("doorLockedClip").objectReferenceValue = Resources.Load<AudioClip>("door_locked_rattle");
        so.FindProperty("doorUnlockClip").objectReferenceValue = Resources.Load<AudioClip>("door_unlock");
        so.FindProperty("phoneBuzzClip").objectReferenceValue = Resources.Load<AudioClip>("phone_buzz");
        so.FindProperty("libraryBgmClip").objectReferenceValue = Resources.Load<AudioClip>("library_bgm");
        so.FindProperty("rooftopBgmClip").objectReferenceValue = Resources.Load<AudioClip>("rooftop_wind_bgm");
        so.FindProperty("settingsMenu").objectReferenceValue = settingsMenu;
        so.FindProperty("saveArchiveMenu").objectReferenceValue = archiveMenu;
        so.FindProperty("settingsIconButton").objectReferenceValue = settingsBtn;
        so.FindProperty("dialogueBox").objectReferenceValue = dBoxObj;
        so.FindProperty("speakerText").objectReferenceValue = speakerTmp;
        so.FindProperty("dialogueText").objectReferenceValue = dlgTmp;
        so.FindProperty("leftPortraitImage").objectReferenceValue = leftImg;
        so.FindProperty("rightPortraitImage").objectReferenceValue = rightImg;
        so.FindProperty("centerPortraitImage").objectReferenceValue = centerImg;
        so.FindProperty("leftPortraitCg").objectReferenceValue = leftCg;
        so.FindProperty("rightPortraitCg").objectReferenceValue = rightCg;
        so.FindProperty("centerPortraitCg").objectReferenceValue = centerCg;
        so.FindProperty("rooftopKeyHotspot").objectReferenceValue = rooftopKeyBtn;
        so.FindProperty("rooftopKeyHalo").objectReferenceValue = keyHaloImg;
        so.FindProperty("overdueSlipHotspot").objectReferenceValue = overdueSlipBtn;
        so.FindProperty("overdueSlipHalo").objectReferenceValue = slipHaloImg;
        so.FindProperty("stairwellDoorHotspot").objectReferenceValue = stairwellDoorBtn;
        so.FindProperty("stairwellTabHighlight").objectReferenceValue = stairwellHlImg;
        so.FindProperty("eastTableHotspot").objectReferenceValue = eastTableBtn;
        so.FindProperty("lilyBehindShelfHotspot").objectReferenceValue = lilyShelfBtn;
        so.FindProperty("inspectModal").objectReferenceValue = inspectModalObj;
        so.FindProperty("inspectModalCg").objectReferenceValue = inspectModalCg;
        so.FindProperty("inspectModalCloseButton").objectReferenceValue = inspectCloseBtn;
        so.FindProperty("inspectItemImage").objectReferenceValue = inspectItemImg;
        so.FindProperty("inspectActionBar").objectReferenceValue = inspectActionBar;
        so.FindProperty("takeActionButton").objectReferenceValue = takeBtn;
        so.FindProperty("dismissActionButton").objectReferenceValue = dismissBtn;
        so.FindProperty("openBagActionButton").objectReferenceValue = openBagBtn;
        so.FindProperty("objectivePanel").objectReferenceValue = objPanel;
        so.FindProperty("objectiveCg").objectReferenceValue = objCg;
        so.FindProperty("objectiveRect").objectReferenceValue = objRect;
        so.FindProperty("objectiveTitleText").objectReferenceValue = objTitle;
        so.FindProperty("objectiveBodyText").objectReferenceValue = objBody;
        so.FindProperty("objectiveCounterText").objectReferenceValue = objCounter;
        so.FindProperty("objectiveCheckBadge").objectReferenceValue = chkRt;
        so.FindProperty("objectiveTickShort").objectReferenceValue = tickShort;
        so.FindProperty("objectiveTickLong").objectReferenceValue = tickLong;
        so.FindProperty("fadeOverlay").objectReferenceValue = fadeCg;
        so.ApplyModifiedProperties();

        EditorSceneManager.SaveScene(newScene, SCENE_PATH);
        RegisterInBuildSettings();
        SessionState.SetBool(BUILD_KEY, true);
        EditorPrefs.SetBool(BUILD_KEY, true);

        if (!string.IsNullOrEmpty(activeScenePath) && activeScenePath != SCENE_PATH && File.Exists(activeScenePath))
        {
            EditorSceneManager.OpenScene(activeScenePath, OpenSceneMode.Single);
        }

        Debug.Log("<color=green>[LibraryRooftopSceneBuilder] Built LibraryRooftopScene successfully!</color>");
    }

    private static void RegisterInBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool exists = scenes.Exists(s => s.path == SCENE_PATH);
        if (!exists && File.Exists(SCENE_PATH))
        {
            scenes.Add(new EditorBuildSettingsScene(SCENE_PATH, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }

    private static void EnsureSceneFolder()
    {
        if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
    }

    private static void EnsureSpriteImporter(string assetPath)
    {
        if (!File.Exists(assetPath)) return;
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
    }

    private static Sprite LoadSprite(string resourceName)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourceName);
        Sprite sp = Resources.Load<Sprite>(resourceName);
        if (sp != null && (tex == null || sp.rect.width >= tex.width * 0.65f)) return sp;
        if (tex != null) return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return sp;
    }

    private static GameObject CreateFullStretchUI(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return obj;
    }

    private static GameObject CreateAnchorRect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return obj;
    }

    private static Button CreateHotspotButton(string name, Transform parent, Vector2 min, Vector2 max, Sprite sprite, bool preserveAspect)
    {
        GameObject obj = CreateAnchorRect(name, parent, min, max);
        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = preserveAspect;
        img.color = sprite != null ? Color.white : new Color(1f, 1f, 1f, 0f);
        Button btn = obj.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        return btn;
    }

    private static void AddHighlight(GameObject target, float intensity)
    {
        InteractableItemHighlight hl = target.AddComponent<InteractableItemHighlight>();
        SerializedObject so = new SerializedObject(hl);
        SerializedProperty p = so.FindProperty("highlightIntensity");
        if (p != null) p.floatValue = intensity;
        so.ApplyModifiedProperties();
    }

    private static void CreatePortraitSlot(string name, Transform parent, Vector2 min, Vector2 max, out Image img, out CanvasGroup cg)
    {
        GameObject obj = CreateAnchorRect(name, parent, min, max);
        img = obj.AddComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        cg = obj.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        obj.SetActive(false);
    }

    private static TextMeshProUGUI CreateTMP(Transform parent, string name, Vector2 min, Vector2 max, TMP_FontAsset font, float size, FontStyles style, TextAlignmentOptions align, Color color)
    {
        GameObject obj = CreateAnchorRect(name, parent, min, max);
        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.alignment = align;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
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

    private static Button CreateInspectActionBtn(string name, Transform parent, string label, Vector2 min, Vector2 max, TMP_FontAsset font)
    {
        GameObject obj = CreateAnchorRect(name, parent, min, max);
        obj.AddComponent<Image>().color = new Color(0.14f, 0.36f, 0.42f, 0.96f);
        Outline o = obj.AddComponent<Outline>();
        o.effectColor = new Color(0.96f, 0.84f, 0.54f, 0.95f);
        o.effectDistance = new Vector2(1.5f, -1.5f);
        TextMeshProUGUI tmp = CreateTMP(obj.transform, "Text", Vector2.zero, Vector2.one, font, 18, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        tmp.text = label;
        Button btn = obj.AddComponent<Button>();
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.18f, 1.18f, 1.24f, 1f);
        cb.pressedColor = new Color(0.82f, 0.84f, 0.88f, 1f);
        btn.colors = cb;
        return btn;
    }
}
#endif
