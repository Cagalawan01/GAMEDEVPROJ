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
public static class FestivalCourtyardSceneBuilder
{
    private const string SCENE_PATH = "Assets/Scenes/FestivalCourtyardScene.unity";
    private const string BUILD_KEY = "FestivalCourtyardScene_Built_V3";

    static FestivalCourtyardSceneBuilder()
    {
        EditorApplication.update += RunOnce;
    }

    private static void RunOnce()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
        {
            if (EditorApplication.isPlaying && (!File.Exists(SCENE_PATH) || !SessionState.GetBool(BUILD_KEY, false)))
            {
                Debug.Log("[FestivalCourtyardSceneBuilder] Exiting play mode to build FestivalCourtyardScene...");
                EditorApplication.isPlaying = false;
            }
            return;
        }
        EditorApplication.update -= RunOnce;

        if (!File.Exists(SCENE_PATH) || !SessionState.GetBool(BUILD_KEY, false))
        {
            SessionState.SetBool(BUILD_KEY, true);
            BuildFestivalCourtyardScene();
        }
        RegisterInBuildSettings();
    }

    [MenuItem("Tools/Build Festival Courtyard Scene")]
    public static void BuildFestivalCourtyardScene()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
        {
            Debug.LogWarning("[FestivalCourtyardSceneBuilder] Cannot build scene while Play Mode is active.");
            return;
        }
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

        GameObject bgmObj = new GameObject("BGM", typeof(AudioSource));
        AudioSource bgmSrc = bgmObj.GetComponent<AudioSource>();
        AudioClip courtyardBgm = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/BGM/courtyard_festival_bgm.wav");
        if (courtyardBgm == null) courtyardBgm = Resources.Load<AudioClip>("courtyard_festival_bgm");
        bgmSrc.spatialBlend = 0f;
        bgmSrc.clip = courtyardBgm;
        bgmSrc.loop = true;
        bgmSrc.playOnAwake = false;

        GameObject canvasObj = new GameObject("CourtyardCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Sprite bgSprite = LoadSprite("bg_courtyard_festival");
        Sprite stackSprite = LoadSprite("prop_schedule_card_stack_flat");
        Sprite celesteBgSprite = LoadSprite("celeste_at_courtyard");
        Sprite felixBgSprite = LoadSprite("felix_at_barrier");
        Sprite charShadowSprite = LoadSprite("courtyard_char_shadow");
        Sprite haloSprite = LoadSprite("inspect_halo_glow");
        Sprite diaBoxSprite = LoadSprite("vn_dialogue_box");
        Sprite plateSprite = LoadSprite("vn_speaker_plate");
        Sprite gearSprite = LoadSprite("settings_gear_icon");
        AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sound Effect/click.mp3");
        AudioClip hoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sound Effect/hover.mp3");
        TMP_FontAsset bodyFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        TMP_FontAsset menuFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Buttons/Fonts/BLKCHCRY SDF.asset");
        if (menuFont == null) menuFont = bodyFont;

        // Background
        GameObject bgObj = new GameObject("CourtyardBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgObj.transform.SetParent(canvasObj.transform, false);
        Stretch(bgObj.GetComponent<RectTransform>());
        Image bgImg = bgObj.GetComponent<Image>();
        bgImg.sprite = bgSprite;
        bgImg.color = Color.white;

        // Character Portrait Slots (Center when 1, Left+Right when 2; anchored behind solid DialogueBox)
        Image centerImg = CreatePortraitSlot(canvasObj.transform, "CenterPortrait", new Vector2(0.31f, 0.13f), new Vector2(0.69f, 0.95f));
        Image leftImg = CreatePortraitSlot(canvasObj.transform, "LeftPortrait", new Vector2(0.08f, 0.13f), new Vector2(0.46f, 0.95f));
        Image rightImg = CreatePortraitSlot(canvasObj.transform, "RightPortrait", new Vector2(0.54f, 0.13f), new Vector2(0.92f, 0.95f));

        // Advance Trigger
        GameObject advObj = new GameObject("AdvanceTrigger", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        advObj.transform.SetParent(canvasObj.transform, false);
        Stretch(advObj.GetComponent<RectTransform>());
        advObj.GetComponent<Image>().color = new Color(0, 0, 0, 0);

        // Courtyard Interactive Hotspots
        Button stackBtn = CreatePropHotspot(
            canvasObj.transform,
            "ScheduleStackHotspot",
            stackSprite,
            new Vector2(0.4449f, 0.2884f),
            new Vector2(0.4985f, 0.3228f),
            Color.white,
            0f,
            out Image stackGlow,
            haloSprite,
            new Color(1f, 0.85f, 0.30f, 0.85f));
        Button boardBtn = CreateRegionHotspot(canvasObj.transform, "ScheduleBoardHotspot", new Vector2(0.245f, 0.160f), new Vector2(0.420f, 0.540f), out Image boardHl);
        Button barrierBtn = CreateRegionHotspot(canvasObj.transform, "StageBarrierHotspot", new Vector2(0.595f, 0.275f), new Vector2(0.945f, 0.460f), out Image barrierHl);
        Button cratesBtn = CreateRegionHotspot(canvasObj.transform, "LanternCratesHotspot", new Vector2(0.020f, 0.090f), new Vector2(0.205f, 0.300f), out Image cratesHl);
        Button celesteBtn = CreateCharacterHotspot(canvasObj.transform, "CelesteCourtyardHotspot", celesteBgSprite, charShadowSprite, new Vector2(0.5469f, 0.3519f), new Vector2(0.5658f, 0.4656f), new Vector2(-0.08f, -0.05f), new Vector2(1.10f, 0.08f), new Color(0.99f, 0.98f, 0.96f, 1f), out Image celesteHl);
        Button felixBtn = CreateCharacterHotspot(canvasObj.transform, "FelixBarrierHotspot", felixBgSprite, charShadowSprite, new Vector2(0.6577f, 0.2963f), new Vector2(0.6947f, 0.4471f), new Vector2(-0.06f, -0.04f), new Vector2(1.02f, 0.09f), new Color(0.99f, 0.98f, 0.96f, 1f), out Image felixHl);

        // Inspection Modal (before DialogueBox)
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

        GameObject inspectImgObj = new GameObject("InspectItemImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        inspectImgObj.transform.SetParent(inspectModalObj.transform, false);
        RectTransform iir = inspectImgObj.GetComponent<RectTransform>();
        iir.anchorMin = new Vector2(0.31f, 0.305f);
        iir.anchorMax = new Vector2(0.69f, 0.965f);
        iir.offsetMin = Vector2.zero;
        iir.offsetMax = Vector2.zero;
        Image inspectCenterImg = inspectImgObj.GetComponent<Image>();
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
        else boxImg.color = new Color(0.02f, 0.14f, 0.19f, 0.96f);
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

        // Settings Icon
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

        // Black Fade Overlay
        GameObject fadeObj = new GameObject("BlackFadeOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        fadeObj.transform.SetParent(canvasObj.transform, false);
        Stretch(fadeObj.GetComponent<RectTransform>());
        fadeObj.GetComponent<Image>().color = Color.black;
        CanvasGroup fadeCg = fadeObj.GetComponent<CanvasGroup>();
        fadeCg.alpha = 1f;
        fadeCg.blocksRaycasts = true;
        fadeObj.transform.SetAsLastSibling();

        // Controller
        FestivalCourtyardController ctrl = canvasObj.AddComponent<FestivalCourtyardController>();
        AudioSource sfx = canvasObj.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        SerializedObject so = new SerializedObject(ctrl);
        so.Update();
        so.FindProperty("backgroundImage").objectReferenceValue = bgImg;
        so.FindProperty("centerPortraitImage").objectReferenceValue = centerImg;
        so.FindProperty("leftPortraitImage").objectReferenceValue = leftImg;
        so.FindProperty("rightPortraitImage").objectReferenceValue = rightImg;
        so.FindProperty("fadeOverlay").objectReferenceValue = fadeCg;
        so.FindProperty("dialoguePanel").objectReferenceValue = boxObj;
        so.FindProperty("speakerPlateObject").objectReferenceValue = plateObj;
        so.FindProperty("speakerNameText").objectReferenceValue = spTmp;
        so.FindProperty("dialogueText").objectReferenceValue = diaTmp;
        so.FindProperty("nextButton").objectReferenceValue = advObj.GetComponent<Button>();
        so.FindProperty("scheduleStackHotspotButton").objectReferenceValue = stackBtn;
        so.FindProperty("scheduleBoardHotspotButton").objectReferenceValue = boardBtn;
        so.FindProperty("stageBarrierHotspotButton").objectReferenceValue = barrierBtn;
        so.FindProperty("cratesHotspotButton").objectReferenceValue = cratesBtn;
        so.FindProperty("celesteHotspotButton").objectReferenceValue = celesteBtn;
        so.FindProperty("felixHotspotButton").objectReferenceValue = felixBtn;
        so.FindProperty("stackGoldGlow").objectReferenceValue = stackGlow;
        so.FindProperty("boardTabHighlight").objectReferenceValue = boardHl;
        so.FindProperty("barrierTabHighlight").objectReferenceValue = barrierHl;
        so.FindProperty("cratesTabHighlight").objectReferenceValue = cratesHl;
        so.FindProperty("celesteTabHighlight").objectReferenceValue = celesteHl;
        so.FindProperty("felixTabHighlight").objectReferenceValue = felixHl;
        so.FindProperty("inspectModalCanvasGroup").objectReferenceValue = inspectModalCg;
        so.FindProperty("inspectModalImage").objectReferenceValue = inspectCenterImg;
        so.FindProperty("inspectModalCloseButton").objectReferenceValue = closeInspectBtn;
        so.FindProperty("settingsIconButton").objectReferenceValue = gearBtn;
        so.FindProperty("settingsMenu").objectReferenceValue = settingsMenu;
        so.FindProperty("audioSource").objectReferenceValue = sfx;
        so.FindProperty("clickClip").objectReferenceValue = clickClip;
        so.FindProperty("hoverClip").objectReferenceValue = hoverClip;
        so.FindProperty("bgmSource").objectReferenceValue = bgmSrc;
        so.FindProperty("bgmClip").objectReferenceValue = courtyardBgm;
        so.ApplyModifiedProperties();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, SCENE_PATH);
        RegisterInBuildSettings();

        if (!string.IsNullOrEmpty(prevScene) && prevScene != SCENE_PATH && File.Exists(prevScene))
        {
            EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
        }
    }

    private static Image CreatePortraitSlot(Transform parent, string name, Vector2 min, Vector2 max)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = obj.GetComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        obj.SetActive(false);
        return img;
    }

    private static Button CreatePropHotspot(Transform parent, string name, Sprite sprite, Vector2 min, Vector2 max, Color tint, float rotZ, out Image glowImg, Sprite haloSprite, Color glowColor)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localRotation = Quaternion.Euler(0f, 0f, rotZ);

        Image img = obj.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.color = tint;

        GameObject glowObj = new GameObject("Glow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        glowObj.transform.SetParent(obj.transform, false);
        glowObj.transform.SetAsFirstSibling();
        RectTransform gr = glowObj.GetComponent<RectTransform>();
        gr.anchorMin = new Vector2(-0.55f, -0.55f);
        gr.anchorMax = new Vector2(1.55f, 1.55f);
        gr.offsetMin = Vector2.zero;
        gr.offsetMax = Vector2.zero;
        glowImg = glowObj.GetComponent<Image>();
        glowImg.sprite = haloSprite;
        glowImg.preserveAspect = true;
        glowImg.color = glowColor;
        glowImg.raycastTarget = false;

        Button btn = obj.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        obj.AddComponent<InteractableItemHighlight>();
        obj.SetActive(false);
        return btn;
    }

    private static Button CreateCharacterHotspot(Transform parent, string name, Sprite sprite, Sprite shadowSprite, Vector2 min, Vector2 max, Vector2 shadowMin, Vector2 shadowMax, Color tint, out Image charImg)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        obj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        Button btn = obj.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;

        if (shadowSprite != null)
        {
            GameObject shObj = new GameObject("Shadow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            shObj.transform.SetParent(obj.transform, false);
            RectTransform shRt = shObj.GetComponent<RectTransform>();
            shRt.anchorMin = shadowMin;
            shRt.anchorMax = shadowMax;
            shRt.offsetMin = Vector2.zero;
            shRt.offsetMax = Vector2.zero;
            Image shImg = shObj.GetComponent<Image>();
            shImg.sprite = shadowSprite;
            shImg.color = Color.white;
            shImg.raycastTarget = false;
        }

        GameObject visObj = new GameObject("Visual", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        visObj.transform.SetParent(obj.transform, false);
        RectTransform visRt = visObj.GetComponent<RectTransform>();
        visRt.anchorMin = Vector2.zero;
        visRt.anchorMax = Vector2.one;
        visRt.pivot = new Vector2(0.5f, 0f);
        visRt.offsetMin = Vector2.zero;
        visRt.offsetMax = Vector2.zero;
        charImg = visObj.GetComponent<Image>();
        charImg.sprite = sprite;
        charImg.preserveAspect = true;
        charImg.color = tint;
        charImg.raycastTarget = false;

        obj.SetActive(false);
        return btn;
    }

    private static Button CreateRegionHotspot(Transform parent, string name, Vector2 min, Vector2 max, out Image tabHighlight)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform r = obj.GetComponent<RectTransform>();
        r.anchorMin = min;
        r.anchorMax = max;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
        obj.GetComponent<Image>().color = new Color(0, 0, 0, 0);
        Button btn = obj.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;

        GameObject hlObj = new GameObject("TabHighlight", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        hlObj.transform.SetParent(obj.transform, false);
        Stretch(hlObj.GetComponent<RectTransform>());
        tabHighlight = hlObj.GetComponent<Image>();
        tabHighlight.color = new Color(1f, 0.92f, 0.55f, 0f);
        tabHighlight.raycastTarget = false;

        obj.SetActive(false);
        return btn;
    }

    private static Sprite LoadSprite(string resourceName)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourceName);
        Sprite sp = Resources.Load<Sprite>(resourceName);
        if (sp != null && (tex == null || sp.rect.width >= tex.width * 0.65f)) return sp;
        if (tex != null) return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return sp;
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

    private static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
#endif
