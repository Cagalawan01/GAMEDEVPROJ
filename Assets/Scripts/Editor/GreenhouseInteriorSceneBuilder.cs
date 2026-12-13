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
public static class GreenhouseInteriorSceneBuilder
{
    private const string SCENE_PATH = "Assets/Scenes/GreenhouseInteriorScene.unity";
    private const string BUILD_KEY = "GreenhouseInteriorScene_Built_V6";

    static GreenhouseInteriorSceneBuilder()
    {
        EditorApplication.update += RunOnce;
    }

    private static void RunOnce()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
        {
            if (EditorApplication.isPlaying && (!File.Exists(SCENE_PATH) || !SessionState.GetBool(BUILD_KEY, false)))
            {
                Debug.Log("[GreenhouseInteriorSceneBuilder] Exiting play mode to build GreenhouseInteriorScene...");
                EditorApplication.isPlaying = false;
            }
            return;
        }
        EditorApplication.update -= RunOnce;

        if (!File.Exists(SCENE_PATH) || !SessionState.GetBool(BUILD_KEY, false))
        {
            SessionState.SetBool(BUILD_KEY, true);
            BuildGreenhouseInteriorScene();
        }
        RegisterInBuildSettings();
    }

    [MenuItem("Tools/Build Greenhouse Interior Scene")]
    public static void BuildGreenhouseInteriorScene()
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

        GameObject bgmObj = new GameObject("BGM", typeof(AudioSource));
        AudioSource bgmSrc = bgmObj.GetComponent<AudioSource>();
        AudioClip pianoBgm = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/BGM/interior_piano_bgm.wav");
        if (pianoBgm == null) pianoBgm = Resources.Load<AudioClip>("interior_piano_bgm");
        bgmSrc.spatialBlend = 0f;
        bgmSrc.clip = pianoBgm;
        bgmSrc.loop = true;
        bgmSrc.playOnAwake = false;

        GameObject canvasObj = new GameObject("GreenhouseInteriorCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Sprite bgBackSprite = LoadSprite("bg_greenhouse_interior_back");
        Sprite bgDuskSprite = LoadSprite("bg_greenhouse_interior");
        Sprite adrianNeutral = LoadSprite("adrian_neutral");
        Sprite adrianGentle = LoadSprite("adrian_gentle");
        Sprite adrianTense = LoadSprite("adrian_tense");
        Sprite adrianAwkward = LoadSprite("adrian_awkward");

        Sprite diaBoxSprite = Resources.Load<Sprite>("vn_dialogue_box");
        Sprite plateSprite = Resources.Load<Sprite>("vn_speaker_plate");
        Sprite gearSprite = Resources.Load<Sprite>("settings_gear_icon");
        AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sound Effect/click.mp3");
        AudioClip hoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sound Effect/hover.mp3");
        TMP_FontAsset bodyFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        TMP_FontAsset menuFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Buttons/Fonts/BLKCHCRY SDF.asset");
        if (menuFont == null) menuFont = bodyFont;

        // Background
        GameObject bgObj = new GameObject("GreenhouseInteriorBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgObj.transform.SetParent(canvasObj.transform, false);
        Stretch(bgObj.GetComponent<RectTransform>());
        Image bgImg = bgObj.GetComponent<Image>();
        bgImg.sprite = bgBackSprite;
        bgImg.color = Color.white;

        // Centered Character Sprite (Adrian, shown starting Scene 0 behind solid DialogueBox 0.04..0.29)
        GameObject adrianSprObj = new GameObject("AdrianSprite", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        adrianSprObj.transform.SetParent(canvasObj.transform, false);
        RectTransform asr = adrianSprObj.GetComponent<RectTransform>();
        asr.anchorMin = new Vector2(0.31f, 0.13f);
        asr.anchorMax = new Vector2(0.69f, 0.95f);
        asr.offsetMin = Vector2.zero;
        asr.offsetMax = Vector2.zero;
        Image adrianSprImg = adrianSprObj.GetComponent<Image>();
        adrianSprImg.sprite = adrianNeutral;
        adrianSprImg.preserveAspect = true;
        adrianSprImg.raycastTarget = false;
        adrianSprObj.SetActive(false);

        // Advance Trigger
        GameObject advObj = new GameObject("AdvanceTrigger", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        advObj.transform.SetParent(canvasObj.transform, false);
        Stretch(advObj.GetComponent<RectTransform>());
        advObj.GetComponent<Image>().color = new Color(0, 0, 0, 0);

        // Free-look Hotspots (Scene 0 / BG04)
        Button adrianBtn = CreateRegionHotspot(canvasObj.transform, "AdrianHotspot", new Vector2(0.41f, 0.28f), new Vector2(0.59f, 0.88f), out Image adrianHl);
        Button looseGlassBtn = CreateRegionHotspot(canvasObj.transform, "LooseGlassHotspot", new Vector2(0.32f, 0.72f), new Vector2(0.68f, 0.95f), out Image glassHl);
        Button deadFlowersBtn = CreateRegionHotspot(canvasObj.transform, "DeadFlowersHotspot", new Vector2(0.05f, 0.22f), new Vector2(0.32f, 0.56f), out Image flowersHl);

        // Left-edge Back Outside Hotspot
        GameObject backObj = new GameObject("BackOutsideHotspot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        backObj.transform.SetParent(canvasObj.transform, false);
        RectTransform bkr = backObj.GetComponent<RectTransform>();
        bkr.anchorMin = new Vector2(0.0f, 0.0f);
        bkr.anchorMax = new Vector2(0.065f, 0.78f);
        bkr.offsetMin = Vector2.zero;
        bkr.offsetMax = Vector2.zero;
        backObj.GetComponent<Image>().color = new Color(0, 0, 0, 0);
        Button backBtn = backObj.GetComponent<Button>();
        backBtn.transition = Selectable.Transition.None;
        backObj.SetActive(false);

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

        // Black Fade Overlay (last sibling so fades cover all overlays cleanly)
        GameObject fadeObj = new GameObject("BlackFadeOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        fadeObj.transform.SetParent(canvasObj.transform, false);
        Stretch(fadeObj.GetComponent<RectTransform>());
        fadeObj.GetComponent<Image>().color = Color.black;
        CanvasGroup fadeCg = fadeObj.GetComponent<CanvasGroup>();
        fadeCg.alpha = 1f;
        fadeCg.blocksRaycasts = true;
        fadeObj.transform.SetAsLastSibling();

        // Controller
        GreenhouseInteriorController ctrl = canvasObj.AddComponent<GreenhouseInteriorController>();
        AudioSource sfx = canvasObj.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        SerializedObject so = new SerializedObject(ctrl);
        so.Update();
        so.FindProperty("backgroundImage").objectReferenceValue = bgImg;
        so.FindProperty("backViewBackgroundSprite").objectReferenceValue = bgBackSprite;
        so.FindProperty("interiorDuskBackgroundSprite").objectReferenceValue = bgDuskSprite;
        so.FindProperty("adrianSpriteImage").objectReferenceValue = adrianSprImg;
        so.FindProperty("adrianNeutralSprite").objectReferenceValue = adrianNeutral;
        so.FindProperty("adrianGentleSprite").objectReferenceValue = adrianGentle;
        so.FindProperty("adrianTenseSprite").objectReferenceValue = adrianTense;
        so.FindProperty("adrianAwkwardSprite").objectReferenceValue = adrianAwkward;
        so.FindProperty("fadeOverlay").objectReferenceValue = fadeCg;
        so.FindProperty("dialoguePanel").objectReferenceValue = boxObj;
        so.FindProperty("speakerPlateObject").objectReferenceValue = plateObj;
        so.FindProperty("speakerNameText").objectReferenceValue = spTmp;
        so.FindProperty("dialogueText").objectReferenceValue = diaTmp;
        so.FindProperty("nextButton").objectReferenceValue = advObj.GetComponent<Button>();
        so.FindProperty("adrianHotspotButton").objectReferenceValue = adrianBtn;
        so.FindProperty("looseGlassHotspotButton").objectReferenceValue = looseGlassBtn;
        so.FindProperty("deadFlowersHotspotButton").objectReferenceValue = deadFlowersBtn;
        so.FindProperty("backOutsideButton").objectReferenceValue = backBtn;
        so.FindProperty("adrianTabHighlight").objectReferenceValue = adrianHl;
        so.FindProperty("looseGlassTabHighlight").objectReferenceValue = glassHl;
        so.FindProperty("deadFlowersTabHighlight").objectReferenceValue = flowersHl;
        so.FindProperty("settingsIconButton").objectReferenceValue = gearBtn;
        so.FindProperty("settingsMenu").objectReferenceValue = settingsMenu;
        so.FindProperty("audioSource").objectReferenceValue = sfx;
        so.FindProperty("clickClip").objectReferenceValue = clickClip;
        so.FindProperty("hoverClip").objectReferenceValue = hoverClip;
        so.FindProperty("bgmSource").objectReferenceValue = bgmSrc;
        so.FindProperty("bgmClip").objectReferenceValue = pianoBgm;
        so.ApplyModifiedProperties();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, SCENE_PATH);
        RegisterInBuildSettings();

        if (!string.IsNullOrEmpty(prevScene) && prevScene != SCENE_PATH && File.Exists(prevScene))
        {
            EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
        }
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
