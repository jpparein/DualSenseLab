using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DualSenseSupportSceneSetup
{
    private const string ScenePath = "Assets/Scenes/Soutenir.unity";
    private const string RootName = "DualSenseLab Support UI";

    private static readonly Color Background = new Color(.015f, .02f, .045f, 1f);
    private static readonly Color Header = new Color(.025f, .035f, .075f, .98f);
    private static readonly Color Panel = new Color(.055f, .075f, .13f, .96f);
    private static readonly Color PanelLight = new Color(.075f, .105f, .18f, 1f);
    private static readonly Color Cyan = new Color(0f, 1f, 1f, 1f);
    private static readonly Color Muted = new Color(.65f, .72f, .86f, 1f);
    private static Font font;

    [InitializeOnLoadMethod]
    private static void BuildAfterReload()
    {
        EditorApplication.delayCall += EnsureBuilt;
    }

    [MenuItem("Tools/DualSense/Construire la scène Soutenir")]
    public static void Rebuild()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool loadedByUs = !scene.IsValid() || !scene.isLoaded;
        if (loadedByUs)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        DestroyRoot(scene, RootName);
        DestroyRoot(scene, "EventSystem Soutenir");
        Build(scene);
        EditorSceneManager.SaveScene(scene);

        if (loadedByUs)
            EditorSceneManager.CloseScene(scene, true);
    }

    private static void EnsureBuilt()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool loadedByUs = !scene.IsValid() || !scene.isLoaded;
        if (loadedByUs)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        if (FindRoot(scene, RootName) == null)
        {
            Build(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (loadedByUs)
            EditorSceneManager.CloseScene(scene, true);
    }

    private static void Build(Scene scene)
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Sprite controllerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DualSenseVisual/Sprites/GyroControllerSimple.png");
        Sprite circle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DualSenseVisual/Sprites/StickDiagnosticDot.png");

        GameObject canvasObject = new GameObject(RootName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(DualSenseSupportController));
        SceneManager.MoveGameObjectToScene(canvasObject, scene);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;
        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();

        CreateStretchImage(canvasRect, "Fond", Background);
        CreateGlow(canvasRect, "Halo cyan", new Vector2(-620f, 260f), 650f, new Color(0f, 1f, 1f, .045f), circle);
        CreateGlow(canvasRect, "Halo bleu", new Vector2(690f, -300f), 720f, new Color(.25f, .35f, 1f, .055f), circle);

        RectTransform header = CreatePanel(canvasRect, "En-tête", new Vector2(0f, -55f), new Vector2(1920f, 110f), Header, new Vector2(.5f, 1f));
        Button back = CreateButton(header, "Retour", "←  RETOUR AU CENTRE DE TEST", new Vector2(165f, 0f), new Vector2(290f, 52f), PanelLight, Cyan, new Vector2(0f, .5f));
        CreateText(header, "Titre", "SOUTENIR DUALSENSELAB", new Vector2(0f, 8f), new Vector2(720f, 44f), 29, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        CreateText(header, "Sous-titre", "PROJET GRATUIT ET OPEN SOURCE", new Vector2(0f, -28f), new Vector2(520f, 24f), 14, Cyan, FontStyle.Bold, TextAnchor.MiddleCenter);

        RectTransform card = CreatePanel(canvasRect, "Soutenir le projet", new Vector2(0f, -15f), new Vector2(980f, 700f), Panel, new Vector2(.5f, .5f));
        CreateImage(card, "Accent supérieur", new Vector2(0f, 347f), new Vector2(980f, 6f), Cyan);
        Image controller = CreateImage(card, "DualSense", new Vector2(0f, 235f), new Vector2(240f, 130f), Color.white, controllerSprite).GetComponent<Image>();
        controller.preserveAspect = true;
        CreateText(card, "Merci", "AIDEZ DUALSENSELAB À ÉVOLUER", new Vector2(0f, 135f), new Vector2(820f, 46f), 28, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        CreateText(card, "Présentation", "DualSenseLab est développé comme un outil gratuit destiné au diagnostic, à la calibration et à la validation des manettes DualSense réparées.", new Vector2(0f, 55f), new Vector2(790f, 82f), 19, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);

        CreateImage(card, "Séparateur", new Vector2(0f, -18f), new Vector2(700f, 2f), new Color(0f, 1f, 1f, .28f));
        CreateText(card, "Utilité", "VOTRE SOUTIEN CONTRIBUE À", new Vector2(0f, -62f), new Vector2(700f, 28f), 15, Cyan, FontStyle.Bold, TextAnchor.MiddleCenter);
        CreateText(card, "Liste", "•  Maintenir l’application et corriger les problèmes\n•  Ajouter de nouveaux tests matériels\n•  Améliorer l’interface et la documentation", new Vector2(0f, -145f), new Vector2(720f, 120f), 18, Color.white, FontStyle.Normal, TextAnchor.MiddleLeft);

        Button donate = CreateButton(card, "Faire un don", "FAIRE UN DON  ↗", new Vector2(0f, -250f), new Vector2(500f, 68f), new Color(0f, .68f, .72f, 1f), Color.white, new Vector2(.5f, .5f));
        Text donateLabel = donate.GetComponentInChildren<Text>();
        if (donateLabel != null) donateLabel.fontSize = 19;
        CreateText(card, "Information", "Le bouton ouvre la plateforme de soutien configurée par l’auteur.", new Vector2(0f, -310f), new Vector2(720f, 26f), 14, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);

        CreateText(canvasRect, "Pied de page", "MERCI DE CONTRIBUER À UN OUTIL LIBRE POUR LA RÉPARATION", new Vector2(0f, 28f), new Vector2(900f, 28f), 14, Muted, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(.5f, 0f));

        GameObject eventObject = new GameObject("EventSystem Soutenir", typeof(EventSystem), typeof(InputSystemUIInputModule));
        SceneManager.MoveGameObjectToScene(eventObject, scene);

        DualSenseSupportController controllerScript = canvasObject.GetComponent<DualSenseSupportController>();
        UnityEventTools.AddPersistentListener(back.onClick, controllerScript.ReturnToTester);
        UnityEventTools.AddPersistentListener(donate.onClick, controllerScript.OpenDonationPage);
        EditorUtility.SetDirty(controllerScript);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static RectTransform CreateStretchImage(RectTransform parent, string name, Color color)
    {
        RectTransform rect = CreateImage(parent, name, Vector2.zero, Vector2.zero, color);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static RectTransform CreateGlow(RectTransform parent, string name, Vector2 position, float size, Color color, Sprite sprite)
    {
        return CreateImage(parent, name, position, new Vector2(size, size), color, sprite);
    }

    private static RectTransform CreatePanel(RectTransform parent, string name, Vector2 position, Vector2 size, Color color, Vector2 anchor)
    {
        RectTransform rect = CreateImage(parent, name, position, size, color);
        SetAnchor(rect, anchor);
        return rect;
    }

    private static RectTransform CreateImage(RectTransform parent, string name, Vector2 position, Vector2 size, Color color, Sprite sprite = null)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        image.preserveAspect = sprite != null;
        image.raycastTarget = false;
        return rect;
    }

    private static Text CreateText(RectTransform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, Color color, FontStyle style, TextAnchor alignment, Vector2? anchor = null)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        Vector2 selectedAnchor = anchor ?? new Vector2(.5f, .5f);
        rect.anchorMin = rect.anchorMax = rect.pivot = selectedAnchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = gameObject.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(RectTransform parent, string name, string label, Vector2 position, Vector2 size, Color background, Color foreground, Vector2 anchor)
    {
        RectTransform rect = CreateImage(parent, name, position, size, background);
        SetAnchor(rect, anchor);
        Image image = rect.GetComponent<Image>();
        image.raycastTarget = true;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(.75f, 1f, 1f, 1f);
        colors.pressedColor = new Color(.45f, .8f, .9f, 1f);
        button.colors = colors;
        CreateText(rect, "Libellé", label, Vector2.zero, size, 15, foreground, FontStyle.Bold, TextAnchor.MiddleCenter);
        return button;
    }

    private static void SetAnchor(RectTransform rect, Vector2 anchor)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        if (!scene.IsValid() || !scene.isLoaded) return null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == name) return root;
        return null;
    }

    private static void DestroyRoot(Scene scene, string name)
    {
        GameObject root = FindRoot(scene, name);
        if (root != null) Object.DestroyImmediate(root);
    }
}
