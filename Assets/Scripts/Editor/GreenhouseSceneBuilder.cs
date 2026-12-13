#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

[InitializeOnLoad]
public static class GreenhouseSceneBuilder
{
    private const string SCENE_PATH = "Assets/Scenes/GreenhouseScene.unity";
    private const string BUILD_KEY = "GreenhouseScene_Built_V18";

    static GreenhouseSceneBuilder()
    {
        EditorApplication.update += RunOnce;
    }

    private static void RunOnce()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
        {
            if (EditorApplication.isPlaying && (!File.Exists(SCENE_PATH) || !SessionState.GetBool(BUILD_KEY, false)))
            {
                Debug.Log("[GreenhouseSceneBuilder] Exiting play mode to update GreenhouseScene...");
                EditorApplication.isPlaying = false;
            }
            return;
        }
        EditorApplication.update -= RunOnce;

        if (!File.Exists(SCENE_PATH) || !SessionState.GetBool(BUILD_KEY, false))
        {
            SessionState.SetBool(BUILD_KEY, true);
            BuildGreenhouseScene();
        }
        RegisterInBuildSettings();
    }

    [MenuItem("Tools/Build Greenhouse Scene")]
    public static void BuildGreenhouseScene()
    {
        string prevScene = EditorSceneManager.GetActiveScene().path;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        Camera cam = camObj.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.orthographic = true;
        camObj.tag = "MainCamera";

        GameObject esObj = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        esObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        esObj.AddComponent<StandaloneInputModule>();
#endif

        GameObject canvasObj = new GameObject("GreenhouseCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Sprite bgSprite = Resources.Load<Sprite>("bg_greenhouse_exterior");
        if (bgSprite == null)
        {
            Texture2D tex = Resources.Load<Texture2D>("bg_greenhouse_exterior");
            if (tex != null) bgSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
        Sprite diaBoxSprite = Resources.Load<Sprite>("vn_dialogue_box");
        Sprite plateSprite = Resources.Load<Sprite>("vn_speaker_plate");
        Sprite gearSprite = Resources.Load<Sprite>("settings_gear_icon");
        AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sound Effect/click.mp3");
        AudioClip hoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sound Effect/hover.mp3");
        AudioClip boltScrapeClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sound Effect/bolt_scrape.wav");
        if (boltScrapeClip == null) boltScrapeClip = Resources.Load<AudioClip>("bolt_scrape");
        AudioClip hingeCreakClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sound Effect/hinge_creak.wav");
        if (hingeCreakClip == null) hingeCreakClip = Resources.Load<AudioClip>("hinge_creak");
        AudioClip bgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/BGM/greenhouse_bgm.wav");
        if (bgmClip == null) bgmClip = Resources.Load<AudioClip>("greenhouse_bgm");
        TMP_FontAsset bodyFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        TMP_FontAsset menuFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Buttons/Fonts/BLKCHCRY SDF.asset");
        if (menuFont == null) menuFont = bodyFont;

        // Background
        GameObject bgObj = new GameObject("GreenhouseBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgObj.transform.SetParent(canvasObj.transform, false);
        Stretch(bgObj.GetComponent<RectTransform>());
        Image bgImg = bgObj.GetComponent<Image>();
        bgImg.sprite = bgSprite;
        bgImg.color = Color.white;

        // Advance Trigger
        GameObject advObj = new GameObject("AdvanceTrigger", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        advObj.transform.SetParent(canvasObj.transform, false);
        Stretch(advObj.GetComponent<RectTransform>());
        advObj.GetComponent<Image>().color = new Color(0, 0, 0, 0);

        Sprite bgOpenSprite = LoadSprite("bg_greenhouse_exterior_open");
        Sprite signSprite = LoadSprite("prop_caretaker_sign");
        Sprite padlockUnlockedSprite = LoadSprite("prop_open_padlock");
        Sprite blueFlowerSprite = LoadSprite("blue_flower_item");
        Sprite haloSprite = LoadSprite("inspect_halo_glow");

        // Door hotspot behind Sign & Padlock so clicking elsewhere on the door reports "Locked. Maybe the ledge?"
        GameObject doorObj = new GameObject("DoorHotspot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        doorObj.transform.SetParent(canvasObj.transform, false);
        RectTransform dhr = doorObj.GetComponent<RectTransform>();
        dhr.anchorMin = new Vector2(0.648f, 0.180f);
        dhr.anchorMax = new Vector2(0.760f, 0.670f);
        dhr.offsetMin = Vector2.zero;
        dhr.offsetMax = Vector2.zero;
        doorObj.GetComponent<Image>().color = new Color(0, 0, 0, 0);
        Button doorBtn = doorObj.GetComponent<Button>();
        doorBtn.transition = Selectable.Transition.None;

        GameObject doorTabObj = new GameObject("TabHighlight", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        doorTabObj.transform.SetParent(doorObj.transform, false);
        Stretch(doorTabObj.GetComponent<RectTransform>());
        Image doorTabImg = doorTabObj.GetComponent<Image>();
        doorTabImg.color = new Color(1f, 0.92f, 0.55f, 0f);
        doorTabImg.raycastTarget = false;

        // Free Look Hotspots (padlock hangs open on latch as script clue; glowing spot sits on smooth stone ledge)
        Button signBtn = CreatePropHotspot(canvasObj.transform, "CaretakerSignHotspot", signSprite, new Vector2(0.663f, 0.530f), new Vector2(0.696f, 0.592f), new Color(0.56f, 0.57f, 0.54f, 0.88f), 1.5f);
        Button padlockBtn = CreatePropHotspot(canvasObj.transform, "PadlockHotspot", padlockUnlockedSprite, new Vector2(0.748f, 0.364f), new Vector2(0.764f, 0.404f), new Color(0.48f, 0.46f, 0.44f, 0.96f), 2f);
        Button keyBtn = CreatePropHotspot(canvasObj.transform, "LedgeSpotHotspot", haloSprite, new Vector2(0.768f, 0.332f), new Vector2(0.815f, 0.370f), new Color(1f, 0.85f, 0.30f, 0.32f), 0f);

        // Pulsing gold glow behind the glowing key spot on the stone ledge
        GameObject keyGlowObj = new GameObject("GoldGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        keyGlowObj.transform.SetParent(keyBtn.transform, false);
        keyGlowObj.transform.SetAsFirstSibling();
        RectTransform kgr = keyGlowObj.GetComponent<RectTransform>();
        kgr.anchorMin = new Vector2(-0.55f, -0.85f);
        kgr.anchorMax = new Vector2(1.55f, 1.85f);
        kgr.offsetMin = Vector2.zero;
        kgr.offsetMax = Vector2.zero;
        Image keyGlowImg = keyGlowObj.GetComponent<Image>();
        keyGlowImg.sprite = haloSprite;
        keyGlowImg.preserveAspect = true;
        keyGlowImg.color = new Color(1f, 0.85f, 0.30f, 0.85f);
        keyGlowImg.raycastTarget = false;

        // Left-Edge Invisible Hotspot to return to SchoolGroundsScene
        GameObject backObj = new GameObject("BackToGroundsHotspot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        backObj.transform.SetParent(canvasObj.transform, false);
        RectTransform bkr = backObj.GetComponent<RectTransform>();
        bkr.anchorMin = new Vector2(0f, 0f);
        bkr.anchorMax = new Vector2(0.145f, 1f);
        bkr.offsetMin = Vector2.zero;
        bkr.offsetMax = Vector2.zero;
        backObj.GetComponent<Image>().color = new Color(0, 0, 0, 0);
        Button bkBtn = backObj.GetComponent<Button>();
        bkBtn.transition = Selectable.Transition.None;
        backObj.SetActive(false);

        // Center Inspection Modal (placed BEFORE DialogueBox so backdrop dims without blocking DialogueBox)
        GameObject inspectModalObj = new GameObject("InspectModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(CanvasGroup));
        inspectModalObj.transform.SetParent(canvasObj.transform, false);
        Stretch(inspectModalObj.GetComponent<RectTransform>());
        inspectModalObj.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.60f);
        Button closeInspectBtn = inspectModalObj.GetComponent<Button>();
        closeInspectBtn.transition = Selectable.Transition.None;
        CanvasGroup inspectModalCg = inspectModalObj.GetComponent<CanvasGroup>();
        inspectModalCg.alpha = 0f;
        inspectModalCg.interactable = false;
        inspectModalCg.blocksRaycasts = false;

        GameObject haloObj = new GameObject("InspectHaloGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        haloObj.transform.SetParent(inspectModalObj.transform, false);
        RectTransform haloRect = haloObj.GetComponent<RectTransform>();
        haloRect.anchorMin = new Vector2(0.24f, 0.25f);
        haloRect.anchorMax = new Vector2(0.76f, 0.99f);
        haloRect.offsetMin = Vector2.zero;
        haloRect.offsetMax = Vector2.zero;
        Image haloImg = haloObj.GetComponent<Image>();
        haloImg.sprite = haloSprite;
        haloImg.preserveAspect = true;
        haloImg.color = new Color(1f, 0.99f, 0.95f, 0.95f);
        haloImg.raycastTarget = false;

        GameObject inspectCenterImgObj = new GameObject("InspectItemImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        inspectCenterImgObj.transform.SetParent(inspectModalObj.transform, false);
        RectTransform inspectCenterRect = inspectCenterImgObj.GetComponent<RectTransform>();
        inspectCenterRect.anchorMin = new Vector2(0.31f, 0.305f);
        inspectCenterRect.anchorMax = new Vector2(0.69f, 0.965f);
        inspectCenterRect.offsetMin = Vector2.zero;
        inspectCenterRect.offsetMax = Vector2.zero;
        Image inspectCenterImg = inspectCenterImgObj.GetComponent<Image>();
        inspectCenterImg.preserveAspect = true;
        inspectCenterImg.color = Color.white;
        inspectCenterImg.raycastTarget = false;
        inspectModalObj.SetActive(false);

        // DialogueBox
        GameObject boxObj = new GameObject("DialogueBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        boxObj.transform.SetParent(canvasObj.transform, false);
        RectTransform br = boxObj.GetComponent<RectTransform>();
        br.anchorMin = new Vector2(0.07f, 0.04f);
        br.anchorMax = new Vector2(0.93f, 0.29f);
        br.offsetMin = Vector2.zero;
        br.offsetMax = Vector2.zero;
        Image boxImg = boxObj.GetComponent<Image>();
        if (diaBoxSprite != null) boxImg.sprite = diaBoxSprite;
        else boxImg.color = new Color(0.02f, 0.14f, 0.19f, 0.94f);
        boxImg.raycastTarget = false;

        GameObject plateObj = new GameObject("SpeakerPlate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        plateObj.transform.SetParent(boxObj.transform, false);
        RectTransform pr = plateObj.GetComponent<RectTransform>();
        pr.anchorMin = new Vector2(0.015f, 0.80f);
        pr.anchorMax = new Vector2(0.275f, 1.15f);
        pr.offsetMin = Vector2.zero;
        pr.offsetMax = Vector2.zero;
        Image plateImg = plateObj.GetComponent<Image>();
        if (plateSprite != null) plateImg.sprite = plateSprite;
        else plateImg.color = new Color(0.06f, 0.28f, 0.36f, 0.96f);
        plateImg.raycastTarget = false;

        GameObject spObj = new GameObject("SpeakerName", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        spObj.transform.SetParent(plateObj.transform, false);
        RectTransform spr = spObj.GetComponent<RectTransform>();
        spr.anchorMin = new Vector2(0.12f, 0.08f);
        spr.anchorMax = new Vector2(0.88f, 0.92f);
        spr.offsetMin = Vector2.zero;
        spr.offsetMax = Vector2.zero;
        TextMeshProUGUI spTmp = spObj.GetComponent<TextMeshProUGUI>();
        spTmp.font = menuFont;
        spTmp.fontSize = 28;
        spTmp.alignment = TextAlignmentOptions.Center;
        spTmp.color = new Color(0.93f, 0.98f, 1f, 1f);
        spTmp.raycastTarget = false;

        GameObject diaObj = new GameObject("DialogueText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        diaObj.transform.SetParent(boxObj.transform, false);
        RectTransform dr = diaObj.GetComponent<RectTransform>();
        dr.anchorMin = new Vector2(0.035f, 0.14f);
        dr.anchorMax = new Vector2(0.965f, 0.74f);
        dr.offsetMin = Vector2.zero;
        dr.offsetMax = Vector2.zero;
        TextMeshProUGUI diaTmp = diaObj.GetComponent<TextMeshProUGUI>();
        diaTmp.font = bodyFont;
        diaTmp.fontSize = 26;
        diaTmp.lineSpacing = 16f;
        diaTmp.textWrappingMode = TextWrappingModes.Normal;
        diaTmp.alignment = TextAlignmentOptions.TopLeft;
        diaTmp.color = new Color(0.96f, 0.98f, 1f, 1f);
        diaTmp.raycastTarget = false;

        // Settings Icon (after hotspots so gear sits on top of left-edge hotspot)
        GameObject gearObj = new GameObject("SettingsIconButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        gearObj.transform.SetParent(canvasObj.transform, false);
        RectTransform gr = gearObj.GetComponent<RectTransform>();
        gr.anchorMin = new Vector2(0.03f, 0.92f);
        gr.anchorMax = new Vector2(0.03f, 0.92f);
        gr.pivot = new Vector2(0f, 0.5f);
        gr.sizeDelta = new Vector2(74f, 74f);
        Image gImg = gearObj.GetComponent<Image>();
        if (gearSprite != null) gImg.sprite = gearSprite;
        gImg.preserveAspect = true;
        Button gearBtn = gearObj.GetComponent<Button>();

        // BGM & Controller
        GameObject bgmObj = new GameObject("BGM", typeof(AudioSource));
        AudioSource bgmSrc = bgmObj.GetComponent<AudioSource>();
        bgmSrc.spatialBlend = 0f;
        bgmSrc.loop = true;
        bgmSrc.playOnAwake = false;
        bgmSrc.clip = bgmClip;

        // In-Game Settings Popup & Save Archive Panel
        SettingsMenu settingsMenu = SchoolSceneBuilder.BuildInGameSettingsPopup(canvas, bgmSrc, menuFont, clickClip, hoverClip, out GameObject settingsPanelObj);
        SaveArchiveMenu saveArchiveMenu = SaveArchiveBuilder.BuildSaveArchiveForCanvas(canvas, settingsPanelObj, saveMode: true);
        if (settingsMenu != null && saveArchiveMenu != null)
        {
            SerializedObject sSo = new SerializedObject(settingsMenu);
            sSo.Update();
            sSo.FindProperty("saveArchiveMenu").objectReferenceValue = saveArchiveMenu;
            sSo.ApplyModifiedProperties();
        }
        if (settingsMenu != null)
        {
            UnityEventTools.AddPersistentListener(gearBtn.onClick, settingsMenu.ToggleSettings);
        }

        // Black Fade Overlay (last sibling so fades cover panels cleanly)
        GameObject fadeObj = new GameObject("BlackFadeOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        fadeObj.transform.SetParent(canvasObj.transform, false);
        Stretch(fadeObj.GetComponent<RectTransform>());
        fadeObj.GetComponent<Image>().color = Color.black;
        CanvasGroup fadeCg = fadeObj.GetComponent<CanvasGroup>();
        fadeCg.alpha = 1f;
        fadeCg.blocksRaycasts = true;
        fadeObj.transform.SetAsLastSibling();

        GreenhouseController ctrl = canvasObj.AddComponent<GreenhouseController>();
        AudioSource sfx = canvasObj.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        SerializedObject so = new SerializedObject(ctrl);
        so.Update();
        so.FindProperty("backgroundImage").objectReferenceValue = bgImg;
        so.FindProperty("openDoorBackgroundSprite").objectReferenceValue = bgOpenSprite;
        so.FindProperty("fadeOverlay").objectReferenceValue = fadeCg;
        so.FindProperty("dialoguePanel").objectReferenceValue = boxObj;
        so.FindProperty("speakerPlateObject").objectReferenceValue = plateObj;
        so.FindProperty("speakerNameText").objectReferenceValue = spTmp;
        so.FindProperty("dialogueText").objectReferenceValue = diaTmp;
        so.FindProperty("nextButton").objectReferenceValue = advObj.GetComponent<Button>();
        so.FindProperty("caretakerSignHotspotButton").objectReferenceValue = signBtn;
        so.FindProperty("padlockHotspotButton").objectReferenceValue = padlockBtn;
        so.FindProperty("keyHotspotButton").objectReferenceValue = keyBtn;
        so.FindProperty("doorHotspotButton").objectReferenceValue = doorBtn;
        so.FindProperty("doorTabHighlightImage").objectReferenceValue = doorTabImg;
        so.FindProperty("keyGoldGlow").objectReferenceValue = keyGlowImg;
        so.FindProperty("inspectModalCanvasGroup").objectReferenceValue = inspectModalCg;
        so.FindProperty("inspectModalImage").objectReferenceValue = inspectCenterImg;
        so.FindProperty("inspectModalCloseButton").objectReferenceValue = closeInspectBtn;
        so.FindProperty("caretakerSignSprite").objectReferenceValue = signSprite;
        so.FindProperty("padlockUnlockedSprite").objectReferenceValue = padlockUnlockedSprite;
        so.FindProperty("blueFlowerSprite").objectReferenceValue = blueFlowerSprite;
        so.FindProperty("backToGroundsButton").objectReferenceValue = bkBtn;
        so.FindProperty("settingsIconButton").objectReferenceValue = gearBtn;
        so.FindProperty("settingsMenu").objectReferenceValue = settingsMenu;
        so.FindProperty("audioSource").objectReferenceValue = sfx;
        so.FindProperty("clickClip").objectReferenceValue = clickClip;
        so.FindProperty("hoverClip").objectReferenceValue = hoverClip;
        so.FindProperty("boltScrapeClip").objectReferenceValue = boltScrapeClip;
        so.FindProperty("hingeCreakClip").objectReferenceValue = hingeCreakClip;
        so.FindProperty("bgmSource").objectReferenceValue = bgmSrc;
        so.FindProperty("bgmClip").objectReferenceValue = bgmClip;
        so.ApplyModifiedProperties();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, SCENE_PATH);
        RegisterInBuildSettings();

        if (!string.IsNullOrEmpty(prevScene) && prevScene != SCENE_PATH && File.Exists(prevScene))
        {
            EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
        }
    }

    private static void RegisterInBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == SCENE_PATH))
        {
            scenes.Add(new EditorBuildSettingsScene(SCENE_PATH, true));
            EditorBuildSettings.scenes = scenes.ToArray();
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

    private static Button CreatePropHotspot(Transform parent, string name, Sprite sprite, Vector2 min, Vector2 max, Color tint, float zRot)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(InteractableItemHighlight));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localRotation = Quaternion.Euler(0f, 0f, zRot);
        Image img = obj.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.color = sprite != null ? tint : new Color(0, 0, 0, 0);
        Button btn = obj.GetComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = Color.white;
        cb.pressedColor = Color.white;
        cb.selectedColor = Color.white;
        cb.disabledColor = Color.white;
        btn.colors = cb;
        InteractableItemHighlight hl = obj.GetComponent<InteractableItemHighlight>();
        if (hl != null) hl.EnsureOverlay();
        return btn;
    }

    private static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
#endif
