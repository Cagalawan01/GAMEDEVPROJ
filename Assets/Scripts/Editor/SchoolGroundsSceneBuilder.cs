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
public static class SchoolGroundsSceneBuilder
{
    private const string SCENE_PATH = "Assets/Scenes/SchoolGroundsScene.unity";
    private const string BUILD_KEY = "SchoolGroundsScene_Built_V5";

    static SchoolGroundsSceneBuilder()
    {
        EditorApplication.update += RunOnce;
    }

    private static void RunOnce()
    {
        EditorApplication.update -= RunOnce;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        if (!File.Exists(SCENE_PATH) || !SessionState.GetBool(BUILD_KEY, false))
        {
            SessionState.SetBool(BUILD_KEY, true);
            BuildSchoolGroundsScene();
        }
        RegisterInBuildSettings();
    }

    [MenuItem("Tools/Build School Grounds Scene")]
    public static void BuildSchoolGroundsScene()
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

        GameObject canvasObj = new GameObject("SchoolGroundsCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Sprite bgSprite = LoadSprite("bg_school_grounds_dusk");
        Sprite diaBoxSprite = LoadSprite("vn_dialogue_box");
        Sprite plateSprite = LoadSprite("vn_speaker_plate");
        Sprite gearSprite = LoadSprite("settings_gear_icon");
        AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sound Effect/click.mp3");
        TMP_FontAsset bodyFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        TMP_FontAsset menuFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Buttons/Fonts/BLKCHCRY SDF.asset");
        if (menuFont == null) menuFont = bodyFont;

        // Background
        GameObject bgObj = new GameObject("SchoolGroundsBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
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

        // Greenhouse Shed Hotspot (clickable once dialogue finishes)
        GameObject ghObj = new GameObject("GreenhouseHotspot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        ghObj.transform.SetParent(canvasObj.transform, false);
        RectTransform ghr = ghObj.GetComponent<RectTransform>();
        ghr.anchorMin = new Vector2(0.635f, 0.405f);
        ghr.anchorMax = new Vector2(0.810f, 0.610f);
        ghr.offsetMin = Vector2.zero;
        ghr.offsetMax = Vector2.zero;
        Image ghImg = ghObj.GetComponent<Image>();
        ghImg.color = new Color(0, 0, 0, 0);
        Button ghBtn = ghObj.GetComponent<Button>();
        ghBtn.transition = Selectable.Transition.None;
        ghObj.SetActive(false);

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
        AudioClip hoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sound Effect/hover.mp3");
        SettingsMenu settingsMenu = SchoolSceneBuilder.BuildInGameSettingsPopup(canvas, null, menuFont, clickClip, hoverClip, out GameObject settingsPanelObj);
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

        // Black Fade Overlay (starts black and fades in)
        GameObject fadeObj = new GameObject("BlackFadeOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        fadeObj.transform.SetParent(canvasObj.transform, false);
        Stretch(fadeObj.GetComponent<RectTransform>());
        fadeObj.GetComponent<Image>().color = Color.black;
        CanvasGroup fadeCg = fadeObj.GetComponent<CanvasGroup>();
        fadeCg.alpha = 1f;
        fadeCg.blocksRaycasts = true;
        fadeObj.transform.SetAsLastSibling();

        // Controller
        SchoolGroundsController ctrl = canvasObj.AddComponent<SchoolGroundsController>();
        AudioSource sfx = canvasObj.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        SerializedObject so = new SerializedObject(ctrl);
        so.Update();
        so.FindProperty("backgroundImage").objectReferenceValue = bgImg;
        so.FindProperty("fadeOverlay").objectReferenceValue = fadeCg;
        so.FindProperty("dialoguePanel").objectReferenceValue = boxObj;
        so.FindProperty("speakerPlateObject").objectReferenceValue = plateObj;
        so.FindProperty("speakerNameText").objectReferenceValue = spTmp;
        so.FindProperty("dialogueText").objectReferenceValue = diaTmp;
        so.FindProperty("nextButton").objectReferenceValue = advObj.GetComponent<Button>();
        so.FindProperty("greenhouseHotspotButton").objectReferenceValue = ghBtn;
        so.FindProperty("settingsIconButton").objectReferenceValue = gearBtn;
        so.FindProperty("settingsMenu").objectReferenceValue = settingsMenu;
        so.FindProperty("audioSource").objectReferenceValue = sfx;
        so.FindProperty("clickClip").objectReferenceValue = clickClip;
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

    private static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
#endif
