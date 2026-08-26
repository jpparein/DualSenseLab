using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DualSenseCalibrationSceneSetup
{
    private const string ScenePath = "Assets/Scenes/Calibration.unity";
    private static readonly Color Background = new Color(.018f, .022f, .045f, 1f);
    private static readonly Color Header = new Color(.025f, .03f, .06f, 1f);
    private static readonly Color Panel = new Color(.055f, .065f, .11f, 1f);
    private static readonly Color PanelLight = new Color(.075f, .09f, .15f, 1f);
    private static readonly Color Cyan = new Color(0f, 1f, 1f, 1f);
    private static readonly Color Muted = new Color(.62f, .69f, .82f, 1f);

    [MenuItem("Tools/DualSense/Construire la scène Calibration")]
    public static void Build()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        EnsureCalibrationSprites();
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (GameObject root in scene.GetRootGameObjects()) Object.DestroyImmediate(root);

        GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;
        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();

        CreateStretchImage(canvasRect, "Fond général", Background);
        RectTransform header = CreatePanel(canvasRect, "En-tête", Vector2.zero, new Vector2(1920f, 132f), Header, new Vector2(.5f, 1f));
        Text title = CreateText(header, "Titre", "CALIBRATION DES JOYSTICKS", new Vector2(0f, 20f), new Vector2(850f, 42f), 32, Color.white, FontStyle.Bold);
        Text subtitle = CreateText(header, "Sous-titre", "DUALSENSE • CALIBRATION MATÉRIELLE USB", new Vector2(0f, -22f), new Vector2(850f, 26f), 15, Muted, FontStyle.Bold);

        Button backButton = CreateButton(header, "Retour", "←  CENTRE DE TEST", new Vector2(130f, 0f), new Vector2(230f, 52f), PanelLight, Cyan);
        SetAnchor(backButton.GetComponent<RectTransform>(), new Vector2(0f, .5f));
        Text connectionText = CreateText(header, "Connexion", "RECHERCHE DE LA DUALSENSE…", new Vector2(-60f, 0f), new Vector2(500f, 46f), 18, Muted, FontStyle.Bold);
        SetAnchor(connectionText.rectTransform, new Vector2(1f, .5f));

        RectTransform leftCard = CreatePanel(canvasRect, "Calibration stick gauche", new Vector2(-315f, 105f), new Vector2(570f, 570f), Panel, new Vector2(.5f, .5f));
        RectTransform rightCard = CreatePanel(canvasRect, "Calibration stick droit", new Vector2(315f, 105f), new Vector2(570f, 570f), Panel, new Vector2(.5f, .5f));

        StickUi left = CreateStickUi(leftCard, "STICK GAUCHE");
        StickUi right = CreateStickUi(rightCard, "STICK DROIT");

        RectTransform instructionPanel = CreatePanel(canvasRect, "Procédure", new Vector2(0f, -377f), new Vector2(1200f, 260f), Panel, new Vector2(.5f, .5f));
        Text stepText = CreateText(instructionPanel, "Étape", "CALIBRATION MATÉRIELLE DES JOYSTICKS", new Vector2(0f, 94f), new Vector2(1080f, 30f), 19, Cyan, FontStyle.Bold);
        Text instructionText = CreateText(instructionPanel, "Instruction", "Branche une DualSense standard en USB, puis démarre la procédure guidée.", new Vector2(0f, 48f), new Vector2(1080f, 44f), 20, Color.white, FontStyle.Bold);
        Text resultText = CreateText(instructionPanel, "Information", "La calibration reste temporaire jusqu’à la confirmation de l’enregistrement.", new Vector2(0f, 12f), new Vector2(1080f, 30f), 15, Muted, FontStyle.Normal);

        RectTransform progressTrack = CreateImage(instructionPanel, "Progression", new Vector2(0f, -24f), new Vector2(920f, 8f), new Color(.13f, .17f, .25f, 1f));
        RectTransform fillRect = CreateImage(progressTrack, "Remplissage", Vector2.zero, new Vector2(920f, 8f), Cyan);
        fillRect.anchorMin = new Vector2(0f, .5f);
        fillRect.anchorMax = new Vector2(1f, .5f);
        fillRect.pivot = new Vector2(0f, .5f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        Image progressFill = fillRect.GetComponent<Image>();
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;
        progressFill.fillOrigin = 0;
        progressFill.fillAmount = 0f;

        Button primaryButton = CreateButton(instructionPanel, "Action principale", "DÉMARRER LA CALIBRATION", new Vector2(0f, -82f), new Vector2(390f, 56f), Cyan, Background);
        Text primaryText = primaryButton.GetComponentInChildren<Text>();
        Button secondaryButton = CreateButton(instructionPanel, "Action secondaire", "RECOMMENCER", new Vector2(300f, -82f), new Vector2(190f, 56f), PanelLight, Color.white);
        Text secondaryText = secondaryButton.GetComponentInChildren<Text>();
        secondaryButton.gameObject.SetActive(false);

        GameObject confirmationPanel = CreateSaveConfirmation(canvasRect, out Button confirmSave, out Button cancelSave);

        GameObject controllerObject = new GameObject("DualSense Calibration Manager", typeof(DualSenseCalibrationController));
        DualSenseCalibrationController controller = controllerObject.GetComponent<DualSenseCalibrationController>();
        SerializedObject serialized = new SerializedObject(controller);
        Set(serialized, "connectionText", connectionText);
        Set(serialized, "stepText", stepText);
        Set(serialized, "instructionText", instructionText);
        Set(serialized, "resultText", resultText);
        Set(serialized, "progressFill", progressFill);
        SetStick(serialized, "left", left);
        SetStick(serialized, "right", right);
        Set(serialized, "primaryButton", primaryButton);
        Set(serialized, "primaryButtonText", primaryText);
        Set(serialized, "secondaryButton", secondaryButton);
        Set(serialized, "secondaryButtonText", secondaryText);
        Set(serialized, "backButton", backButton);
        Set(serialized, "saveConfirmationPanel", confirmationPanel);
        Set(serialized, "confirmSaveButton", confirmSave);
        Set(serialized, "cancelSaveButton", cancelSave);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<EventSystem>().sendNavigationEvents = true;

        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera));
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Background;
        camera.orthographic = true;
        cameraObject.tag = "MainCamera";

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Background;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddScenesToBuildSettings();
        Selection.activeGameObject = controllerObject;
        Debug.Log("Scène Calibration construite et enregistrée.");
    }

    private static StickUi CreateStickUi(RectTransform card, string title)
    {
        CreateImage(card, "Accent", new Vector2(0f, 282f), new Vector2(570f, 6f), Cyan);
        CreateText(card, "Titre", title, new Vector2(0f, 244f), new Vector2(480f, 34f), 23, Color.white, FontStyle.Bold);

        Sprite baseSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DualSenseVisual/Sprites/CalibrationStickDial.png");
        Sprite dotSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DualSenseVisual/Sprites/CalibrationStickDot.png");
        RectTransform dial = CreateImage(card, "Zone de déplacement", new Vector2(0f, 22f), new Vector2(360f, 360f), new Color(.92f, .95f, 1f, 1f), baseSprite);

        RectTransform target = new GameObject("Cible", typeof(RectTransform)).GetComponent<RectTransform>();
        target.SetParent(dial, false);
        target.anchorMin = target.anchorMax = target.pivot = new Vector2(.5f, .5f);
        target.sizeDelta = new Vector2(42f, 42f);
        CreateImage(target, "Horizontal", Vector2.zero, new Vector2(42f, 3f), Cyan);
        CreateImage(target, "Vertical", Vector2.zero, new Vector2(3f, 42f), Cyan);
        CreateImage(target, "Centre", Vector2.zero, new Vector2(9f, 9f), Cyan, dotSprite);

        RectTransform dot = CreateImage(dial, "Position réelle", Vector2.zero, new Vector2(22f, 22f), Cyan, dotSprite);
        List<Image> coverage = new List<Image>();
        for (int i = 0; i < 36; i++)
        {
            float angle = i * 10f * Mathf.Deg2Rad;
            Vector2 position = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 173f;
            RectTransform segment = CreateImage(dial, $"Couverture {i + 1:00}", position, new Vector2(8f, 8f), new Color(.22f, .29f, .42f, 1f), dotSprite);
            coverage.Add(segment.GetComponent<Image>());
        }
        dot.SetAsLastSibling();
        target.SetAsLastSibling();

        Text value = CreateText(card, "Valeurs", "X +0.000   Y +0.000", new Vector2(0f, -193f), new Vector2(480f, 28f), 17, Color.white, FontStyle.Bold);
        Text coverageText = CreateText(card, "Couverture", "COUVERTURE  0 %", new Vector2(0f, -229f), new Vector2(480f, 26f), 14, Muted, FontStyle.Bold);
        CreateText(card, "Conseil", "Garde le stick contre le bord pendant la rotation.", new Vector2(0f, -261f), new Vector2(500f, 22f), 13, new Color(.48f, .55f, .69f, 1f), FontStyle.Normal);

        return new StickUi { Dot = dot, Target = target, Value = value, CoverageText = coverageText, Coverage = coverage.ToArray() };
    }

    private static GameObject CreateSaveConfirmation(RectTransform canvas, out Button confirm, out Button cancel)
    {
        RectTransform overlay = CreateStretchImage(canvas, "Confirmation enregistrement", new Color(0f, 0f, 0f, .78f));
        overlay.SetAsLastSibling();
        RectTransform dialog = CreatePanel(overlay, "Fenêtre", Vector2.zero, new Vector2(720f, 350f), Header, new Vector2(.5f, .5f));
        CreateImage(dialog, "Accent", new Vector2(0f, 172f), new Vector2(720f, 6f), Cyan);
        CreateText(dialog, "Titre", "ENREGISTREMENT PERMANENT", new Vector2(0f, 115f), new Vector2(640f, 38f), 25, Color.white, FontStyle.Bold);
        CreateText(dialog, "Avertissement", "Cette action écrit la calibration dans la mémoire interne de la DualSense.\nNe débranche pas le câble USB pendant l’opération.", new Vector2(0f, 35f), new Vector2(620f, 90f), 18, Muted, FontStyle.Normal);
        confirm = CreateButton(dialog, "Confirmer", "CONFIRMER L’ENREGISTREMENT", new Vector2(-155f, -105f), new Vector2(340f, 58f), Cyan, Background);
        cancel = CreateButton(dialog, "Annuler", "ANNULER", new Vector2(215f, -105f), new Vector2(190f, 58f), PanelLight, Color.white);
        overlay.gameObject.SetActive(false);
        return overlay.gameObject;
    }

    private static Button CreateButton(RectTransform parent, string name, string label, Vector2 position, Vector2 size, Color background, Color foreground)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = buttonObject.GetComponent<Image>();
        image.color = background;
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(.75f, 1f, 1f, 1f);
        colors.pressedColor = new Color(.38f, .78f, .88f, 1f);
        colors.disabledColor = new Color(.35f, .39f, .47f, .6f);
        colors.fadeDuration = .08f;
        button.colors = colors;
        CreateText(rect, "Label", label, Vector2.zero, size - new Vector2(14f, 8f), 15, foreground, FontStyle.Bold);
        return button;
    }

    private static RectTransform CreatePanel(RectTransform parent, string name, Vector2 position, Vector2 size, Color color, Vector2 anchor)
    {
        RectTransform rect = CreateImage(parent, name, position, size, color);
        SetAnchor(rect, anchor);
        return rect;
    }

    private static RectTransform CreateStretchImage(RectTransform parent, string name, Color color)
    {
        RectTransform rect = CreateImage(parent, name, Vector2.zero, Vector2.zero, color);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static RectTransform CreateImage(RectTransform parent, string name, Vector2 position, Vector2 size, Color color, Sprite sprite = null)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        image.preserveAspect = sprite != null;
        image.raycastTarget = false;
        return rect;
    }

    private static Text CreateText(RectTransform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, Color color, FontStyle style)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.text = value;
        text.raycastTarget = false;
        text.resizeTextForBestFit = false;
        return text;
    }

    private static void SetAnchor(RectTransform rect, Vector2 anchor)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
    }

    private static void EnsureCalibrationSprites()
    {
        const string dialPath = "Assets/DualSenseVisual/Sprites/CalibrationStickDial.png";
        const string dotPath = "Assets/DualSenseVisual/Sprites/CalibrationStickDot.png";
        if (!File.Exists(dialPath)) WriteDialTexture(dialPath);
        if (!File.Exists(dotPath)) WriteDotTexture(dotPath);
        ConfigureSprite(dialPath);
        ConfigureSprite(dotPath);
    }

    private static void WriteDialTexture(string path)
    {
        const int size = 512;
        const float center = 255.5f;
        const float radius = 235f;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[size * size];
        Color32 white = new Color32(255, 255, 255, 255);
        Color32 soft = new Color32(255, 255, 255, 180);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                bool outerCircle = Mathf.Abs(distance - radius) <= 2.2f;
                bool centerCircle = Mathf.Abs(distance - 20f) <= 2f;
                bool axis = (Mathf.Abs(dx) <= 1.1f || Mathf.Abs(dy) <= 1.1f) && distance <= radius;
                pixels[y * size + x] = outerCircle || centerCircle ? white : axis ? soft : new Color32(0, 0, 0, 0);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
    }

    private static void WriteDotTexture(string path)
    {
        const int size = 64;
        const float center = 31.5f;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                pixels[y * size + x] = dx * dx + dy * dy <= 25f * 25f
                    ? new Color32(255, 255, 255, 255)
                    : new Color32(0, 0, 0, 0);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
    }

    private static void ConfigureSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
    }

    private static void Set(SerializedObject serialized, string property, Object value)
    {
        serialized.FindProperty(property).objectReferenceValue = value;
    }

    private static void SetStick(SerializedObject serialized, string prefix, StickUi stick)
    {
        Set(serialized, prefix + "StickDot", stick.Dot);
        Set(serialized, prefix + "Target", stick.Target);
        Set(serialized, prefix + "ValueText", stick.Value);
        Set(serialized, prefix + "CoverageText", stick.CoverageText);
        SerializedProperty array = serialized.FindProperty(prefix + "CoverageSegments");
        array.arraySize = stick.Coverage.Length;
        for (int i = 0; i < stick.Coverage.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = stick.Coverage[i];
    }

    private static void AddScenesToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(item => item.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private sealed class StickUi
    {
        public RectTransform Dot;
        public RectTransform Target;
        public Text Value;
        public Text CoverageText;
        public Image[] Coverage;
    }
}
