using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DualSenseAboutSceneSetup
{
    private const string ScenePath = "Assets/Scenes/About.unity";
    private const string RootName = "DualSenseLab About UI";
    private const string LayoutMarkerName = "Mise en page automatique v3";

    private static readonly Color Background = new Color(.015f, .02f, .045f, 1f);
    private static readonly Color Header = new Color(.025f, .035f, .075f, .98f);
    private static readonly Color Panel = new Color(.055f, .075f, .13f, .96f);
    private static readonly Color PanelLight = new Color(.075f, .105f, .18f, 1f);
    private static readonly Color Cyan = new Color(0f, 1f, 1f, 1f);
    private static readonly Color Blue = new Color(.28f, .42f, 1f, 1f);
    private static readonly Color Muted = new Color(.65f, .72f, .86f, 1f);
    private static Font font;

    [InitializeOnLoadMethod]
    private static void BuildAfterReload()
    {
        EditorApplication.delayCall += EnsureBuilt;
    }

    [MenuItem("Tools/DualSense/Construire la scène À propos")]
    public static void Rebuild()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool loadedByUs = !scene.IsValid() || !scene.isLoaded;
        if (loadedByUs)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        GameObject existing = FindRoot(scene, RootName);
        if (existing != null)
            Object.DestroyImmediate(existing);
        GameObject eventSystem = FindRoot(scene, "EventSystem About");
        if (eventSystem != null)
            Object.DestroyImmediate(eventSystem);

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

        GameObject root = FindRoot(scene, RootName);
        if (root == null || root.transform.Find(LayoutMarkerName) == null)
        {
            if (root != null)
                Object.DestroyImmediate(root);
            GameObject oldEventSystem = FindRoot(scene, "EventSystem About");
            if (oldEventSystem != null)
                Object.DestroyImmediate(oldEventSystem);
            Build(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (loadedByUs)
            EditorSceneManager.CloseScene(scene, true);
    }

    private static void Build(Scene scene)
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Sprite circle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DualSenseVisual/Sprites/StickDiagnosticDot.png");
        Sprite controllerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DualSenseVisual/Sprites/GyroControllerSimple.png");

        GameObject canvasObject = new GameObject(RootName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(DualSenseAboutController));
        SceneManager.MoveGameObjectToScene(canvasObject, scene);
        GameObject marker = new GameObject(LayoutMarkerName, typeof(RectTransform));
        marker.transform.SetParent(canvasObject.transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScaleMode.ScaleWithScreenSize == scaler.uiScaleMode
            ? CanvasScaler.ScreenMatchMode.MatchWidthOrHeight
            : scaler.screenMatchMode;
        scaler.matchWidthOrHeight = .5f;
        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();

        CreateStretchImage(canvasRect, "Fond", Background);
        RectTransform animatedBackground = CreateStretchRect(canvasRect, "Fond animé");
        List<RectTransform> shapes = new List<RectTransform>
        {
            CreateGlow(animatedBackground, "Halo cyan gauche", new Vector2(-720f, 240f), 520f, new Color(0f, 1f, 1f, .045f), circle),
            CreateGlow(animatedBackground, "Halo bleu droit", new Vector2(730f, -220f), 620f, new Color(.2f, .35f, 1f, .06f), circle),
            CreateGlow(animatedBackground, "Halo cyan bas", new Vector2(-250f, -500f), 380f, new Color(0f, .85f, 1f, .035f), circle)
        };
        CreateGrid(animatedBackground);

        RectTransform header = CreatePanel(canvasRect, "En-tête", new Vector2(0f, -55f), new Vector2(1920f, 110f), Header, new Vector2(.5f, 1f));
        Button back = CreateButton(header, "Retour", "←  RETOUR AU CENTRE DE TEST", new Vector2(165f, 0f), new Vector2(290f, 52f), PanelLight, Cyan, new Vector2(0f, .5f));
        CreateText(header, "Titre", "DUALSENSELAB", new Vector2(0f, 12f), new Vector2(600f, 48f), 32, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        CreateText(header, "Version", "VERSION 1.0  •  OPEN SOURCE", new Vector2(0f, -25f), new Vector2(500f, 24f), 14, Cyan, FontStyle.Bold, TextAnchor.MiddleCenter);
        CreateText(header, "Licence badge", "LICENCE MIT", new Vector2(-120f, 0f), new Vector2(180f, 38f), 15, Cyan, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(1f, .5f));

        RectTransform viewport = CreatePanel(canvasRect, "Fenêtre du générique", new Vector2(0f, -10f), new Vector2(1400f, 820f), new Color(.025f, .035f, .07f, .34f), new Vector2(.5f, .5f));
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform content = CreateRect(viewport, "Contenu du générique", new Vector2(0f, -25f), new Vector2(1120f, 0f), new Vector2(.5f, 1f));
        CanvasGroup creditsGroup = content.gameObject.AddComponent<CanvasGroup>();
        VerticalLayoutGroup verticalLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        verticalLayout.padding = new RectOffset(90, 90, 65, 80);
        verticalLayout.spacing = 24f;
        verticalLayout.childAlignment = TextAnchor.UpperCenter;
        verticalLayout.childControlWidth = true;
        verticalLayout.childControlHeight = true;
        verticalLayout.childForceExpandWidth = true;
        verticalLayout.childForceExpandHeight = false;
        ContentSizeFitter sizeFitter = content.gameObject.AddComponent<ContentSizeFitter>();
        sizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        BuildAutomaticCredits(content, controllerSprite, out Button github);

        RectTransform footer = CreatePanel(canvasRect, "Pied de page", new Vector2(0f, 24f), new Vector2(1920f, 48f), Header, new Vector2(.5f, 0f));
        CreateText(footer, "Aide", "DÉFILEMENT AUTOMATIQUE   •   MOLETTE OU STICK DROIT POUR PARCOURIR   •   ÉCHAP / ROND POUR REVENIR", Vector2.zero, new Vector2(1150f, 28f), 13, Muted, FontStyle.Bold, TextAnchor.MiddleCenter);

        GameObject eventObject = new GameObject("EventSystem About", typeof(EventSystem), typeof(InputSystemUIInputModule));
        SceneManager.MoveGameObjectToScene(eventObject, scene);

        DualSenseAboutController controller = canvasObject.GetComponent<DualSenseAboutController>();
        SerializedObject serializedController = new SerializedObject(controller);
        serializedController.FindProperty("creditsContent").objectReferenceValue = content;
        serializedController.FindProperty("creditsGroup").objectReferenceValue = creditsGroup;
        serializedController.FindProperty("loopDistance").floatValue = 100f;
        SerializedProperty shapeArray = serializedController.FindProperty("backgroundShapes");
        shapeArray.arraySize = shapes.Count;
        for (int i = 0; i < shapes.Count; i++)
            shapeArray.GetArrayElementAtIndex(i).objectReferenceValue = shapes[i];
        serializedController.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(back.onClick, controller.ReturnToTester);
        UnityEventTools.AddPersistentListener(github.onClick, controller.OpenGitHub);
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static void BuildAutomaticCredits(RectTransform content, Sprite controllerSprite, out Button github)
    {
        RectTransform logoRow = CreateLayoutRow(content, "Visuel DualSense", 150f);
        Image controllerImage = CreateImage(logoRow, "DualSense", Vector2.zero, new Vector2(280f, 145f), Color.white, controllerSprite).GetComponent<Image>();
        controllerImage.preserveAspect = true;

        AddLayoutText(content, "Nom", "DualSenseLab", 62f, 46, Color.white, FontStyle.Bold, 1f);
        AddLayoutText(content, "Signature", "DIAGNOSTIQUER  •  TESTER  •  CALIBRER", 34f, 18, Cyan, FontStyle.Bold, 1f);
        AddLayoutText(content, "Introduction", "Un atelier numérique conçu pour contrôler une DualSense en temps réel et valider une réparation avec des résultats clairs et mesurables.", 82f, 19, Muted, FontStyle.Normal, 1.15f);

        AddSeparator(content);
        AddHeading(content, "L’APPLICATION");
        AddLayoutText(content, "Mission", "DualSenseLab rassemble les contrôles essentiels après démontage, nettoyage ou remplacement de composants. Les entrées de la manette sont affichées immédiatement afin d’identifier rapidement une commande ou un capteur défaillant.", 125f, 19, Muted, FontStyle.Normal, 1.2f);

        AddSeparator(content);
        AddHeading(content, "FONCTIONNALITÉS");
        Text features = AddLayoutText(content, "Liste", "BOUTONS ET D-PAD\nSTICKS, CLICS L3/R3 ET GÂCHETTES ANALOGIQUES\nGYROSCOPE, ACCÉLÉROMÈTRE ET PAVÉ TACTILE\nVIBRATIONS, HAUT-PARLEUR, MICROPHONE ET BATTERIE\nCALIBRATION MATÉRIELLE GUIDÉE DES JOYSTICKS", 230f, 19, Color.white, FontStyle.Normal, 1.55f);
        features.alignment = TextAnchor.MiddleCenter;

        AddSeparator(content);
        AddHeading(content, "CRÉATION");
        AddLayoutText(content, "Auteur titre", "CONCEPTION ET DÉVELOPPEMENT", 28f, 14, Cyan, FontStyle.Bold, 1f);
        AddLayoutText(content, "Auteur nom", "PAREIN JEAN-PHILIPPE", 46f, 30, Color.white, FontStyle.Bold, 1f);
        AddLayoutText(content, "Version", "DualSenseLab  •  Version 1.0  •  2026", 30f, 17, Muted, FontStyle.Normal, 1f);

        AddSeparator(content);
        AddHeading(content, "OPEN SOURCE · LICENCE MIT");
        AddLayoutText(content, "Licence", "Le code source peut être utilisé, modifié et redistribué librement sous réserve de conserver la notice de copyright.", 76f, 18, Muted, FontStyle.Normal, 1.15f);
        RectTransform githubRow = CreateLayoutRow(content, "Accès au projet", 68f);
        github = CreateButton(githubRow, "GitHub", "OUVRIR LE PROJET SUR GITHUB  ↗", Vector2.zero, new Vector2(500f, 52f), new Color(0f, .62f, .72f, 1f), Color.white, new Vector2(.5f, .5f));

        AddSeparator(content);
        AddLayoutText(content, "Copyright", "Copyright © 2026 Parein Jean-Philippe", 34f, 19, Color.white, FontStyle.Bold, 1f);
        AddLayoutText(content, "Avertissement", "Projet indépendant, non affilié ni approuvé par Sony Interactive Entertainment. PlayStation et DualSense sont des marques appartenant à leurs propriétaires respectifs.", 78f, 16, Muted, FontStyle.Normal, 1.15f);
        AddLayoutText(content, "Remerciements", "Réalisé avec Unity et le nouveau Input System. Merci aux communautés du logiciel libre et de la réparation électronique.", 68f, 16, Muted, FontStyle.Normal, 1.15f);
        AddLayoutText(content, "Conclusion", "MERCI D’UTILISER DUALSENSELAB", 48f, 27, Cyan, FontStyle.Bold, 1f);
        AddLayoutText(content, "Fin", "TESTER AVEC PRÉCISION. RÉPARER AVEC CONFIANCE.", 30f, 14, Muted, FontStyle.Bold, 1f);
    }

    private static Text AddLayoutText(RectTransform parent, string name, string value, float height, int fontSize, Color color, FontStyle style, float lineSpacing)
    {
        Text text = CreateText(parent, name, value, Vector2.zero, new Vector2(940f, height), fontSize, color, style, TextAnchor.MiddleCenter);
        text.lineSpacing = lineSpacing;
        LayoutElement element = text.gameObject.AddComponent<LayoutElement>();
        element.preferredHeight = height;
        element.flexibleHeight = 0f;
        return text;
    }

    private static void AddHeading(RectTransform parent, string title)
    {
        AddLayoutText(parent, title, title, 40f, 22, Cyan, FontStyle.Bold, 1f);
    }

    private static void AddSeparator(RectTransform parent)
    {
        RectTransform row = CreateLayoutRow(parent, "Séparateur", 22f);
        CreateImage(row, "Ligne", Vector2.zero, new Vector2(760f, 2f), new Color(0f, 1f, 1f, .28f));
    }

    private static RectTransform CreateLayoutRow(RectTransform parent, string name, float height)
    {
        RectTransform row = CreateRect(parent, name, Vector2.zero, new Vector2(940f, height), new Vector2(.5f, .5f));
        LayoutElement element = row.gameObject.AddComponent<LayoutElement>();
        element.preferredHeight = height;
        element.flexibleHeight = 0f;
        return row;
    }

    private static void BuildCredits(RectTransform content, Sprite controllerSprite, Sprite circle, out Button github)
    {
        RectTransform controllerRect = CreateImage(content, "DualSense", new Vector2(0f, -100f), new Vector2(280f, 145f), Color.white, controllerSprite);
        SetAnchor(controllerRect, new Vector2(.5f, 1f));
        Image controllerImage = controllerRect.GetComponent<Image>();
        controllerImage.preserveAspect = true;
        CreateText(content, "Nom", "DualSenseLab", new Vector2(0f, -210f), new Vector2(900f, 62f), 46, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));
        CreateText(content, "Signature", "DIAGNOSTIQUER  •  TESTER  •  CALIBRER", new Vector2(0f, -267f), new Vector2(900f, 32f), 18, Cyan, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));
        CreateText(content, "Introduction", "Un atelier numérique conçu pour contrôler une DualSense en temps réel et valider une réparation avec des résultats clairs et mesurables.", new Vector2(0f, -342f), new Vector2(900f, 72f), 19, Muted, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));

        CreateSeparator(content, -430f);
        CreateSimpleHeading(content, "L’APPLICATION", -485f);
        CreateText(content, "Mission", "DualSenseLab rassemble les contrôles essentiels après démontage, nettoyage ou remplacement de composants. Les entrées de la manette sont affichées immédiatement afin d’identifier rapidement une commande ou un capteur défaillant.", new Vector2(0f, -575f), new Vector2(920f, 120f), 19, Muted, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));

        CreateSeparator(content, -685f);
        CreateSimpleHeading(content, "FONCTIONNALITÉS", -740f);
        CreateText(content, "Liste", "BOUTONS ET D-PAD\nSTICKS, CLICS L3/R3 ET GÂCHETTES ANALOGIQUES\nGYROSCOPE, ACCÉLÉROMÈTRE ET PAVÉ TACTILE\nVIBRATIONS, HAUT-PARLEUR, MICROPHONE ET BATTERIE\nCALIBRATION MATÉRIELLE GUIDÉE DES JOYSTICKS", new Vector2(0f, -890f), new Vector2(960f, 220f), 19, Color.white, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));

        CreateSeparator(content, -1040f);
        CreateSimpleHeading(content, "CRÉATION", -1095f);
        CreateText(content, "Auteur titre", "CONCEPTION ET DÉVELOPPEMENT", new Vector2(0f, -1150f), new Vector2(800f, 28f), 14, Cyan, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));
        CreateText(content, "Auteur nom", "PAREIN JEAN-PHILIPPE", new Vector2(0f, -1202f), new Vector2(850f, 46f), 30, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));
        CreateText(content, "Version texte", "DualSenseLab  •  Version 1.0  •  2026", new Vector2(0f, -1255f), new Vector2(800f, 28f), 17, Muted, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));

        CreateSeparator(content, -1335f);
        CreateSimpleHeading(content, "OPEN SOURCE · LICENCE MIT", -1390f);
        CreateText(content, "Licence texte", "Le code source peut être utilisé, modifié et redistribué librement sous réserve de conserver la notice de copyright.", new Vector2(0f, -1470f), new Vector2(900f, 72f), 18, Muted, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));
        github = CreateButton(content, "GitHub", "OUVRIR LE PROJET SUR GITHUB  ↗", new Vector2(0f, -1555f), new Vector2(500f, 52f), new Color(0f, .62f, .72f, 1f), Color.white, new Vector2(.5f, 1f));

        CreateSeparator(content, -1650f);
        CreateText(content, "Copyright", "Copyright © 2026 Parein Jean-Philippe", new Vector2(0f, -1710f), new Vector2(900f, 32f), 19, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));
        CreateText(content, "Avertissement", "Projet indépendant, non affilié ni approuvé par Sony Interactive Entertainment. PlayStation et DualSense sont des marques appartenant à leurs propriétaires respectifs.", new Vector2(0f, -1785f), new Vector2(920f, 72f), 16, Muted, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));
        CreateText(content, "Remerciements", "Réalisé avec Unity et le nouveau Input System. Merci aux communautés du logiciel libre et de la réparation électronique.", new Vector2(0f, -1870f), new Vector2(900f, 62f), 16, Muted, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));
        CreateText(content, "Conclusion", "MERCI D’UTILISER DUALSENSELAB", new Vector2(0f, -1960f), new Vector2(1000f, 48f), 27, Cyan, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));
        CreateText(content, "Fin", "TESTER AVEC PRÉCISION. RÉPARER AVEC CONFIANCE.", new Vector2(0f, -2012f), new Vector2(1000f, 28f), 14, Muted, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));
    }

    private static void CreateSimpleHeading(RectTransform parent, string title, float y)
    {
        CreateText(parent, title, title, new Vector2(0f, y), new Vector2(900f, 38f), 22, Cyan, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(.5f, 1f));
    }

    private static void CreateSeparator(RectTransform parent, float y)
    {
        RectTransform separator = CreateImage(parent, "Séparateur", new Vector2(0f, y), new Vector2(760f, 2f), new Color(0f, 1f, 1f, .28f));
        SetAnchor(separator, new Vector2(.5f, 1f));
    }

    private static void CreateFeatureCard(RectTransform parent, Vector2 position, string title, string description, string number, Sprite circle)
    {
        RectTransform card = CreatePanel(parent, title, position, new Vector2(540f, 195f), Panel, new Vector2(.5f, 1f));
        CreateImage(card, "Pastille", new Vector2(-205f, 55f), new Vector2(54f, 54f), new Color(0f, 1f, 1f, .13f), circle);
        CreateText(card, "Numéro", number, new Vector2(-205f, 55f), new Vector2(54f, 54f), 17, Cyan, FontStyle.Bold, TextAnchor.MiddleCenter);
        CreateText(card, "Titre", title, new Vector2(15f, 58f), new Vector2(370f, 34f), 20, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
        CreateText(card, "Description", description, new Vector2(0f, -28f), new Vector2(450f, 92f), 17, Muted, FontStyle.Normal, TextAnchor.UpperLeft);
    }

    private static void CreateSectionTitle(RectTransform parent, string title, string subtitle, float y)
    {
        CreateImage(parent, title + " Accent", new Vector2(-520f, y), new Vector2(70f, 4f), Cyan);
        CreateText(parent, title, title, new Vector2(-385f, y + 12f), new Vector2(210f, 32f), 20, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(.5f, 1f));
        CreateText(parent, title + " Sous-titre", subtitle, new Vector2(165f, y + 12f), new Vector2(760f, 28f), 14, Muted, FontStyle.Bold, TextAnchor.MiddleRight, new Vector2(.5f, 1f));
    }

    private static void CreateGrid(RectTransform parent)
    {
        for (int i = -4; i <= 4; i++)
            CreateImage(parent, "Ligne verticale " + i, new Vector2(i * 220f, 0f), new Vector2(1f, 1080f), new Color(.18f, .32f, .55f, .055f));
        for (int i = -3; i <= 3; i++)
            CreateImage(parent, "Ligne horizontale " + i, new Vector2(0f, i * 180f), new Vector2(1920f, 1f), new Color(.18f, .32f, .55f, .055f));
    }

    private static RectTransform CreateGlow(RectTransform parent, string name, Vector2 position, float size, Color color, Sprite sprite)
    {
        return CreateImage(parent, name, position, new Vector2(size, size), color, sprite);
    }

    private static RectTransform CreateStretchRect(RectTransform parent, string name)
    {
        RectTransform rect = CreateRect(parent, name, Vector2.zero, Vector2.zero, new Vector2(.5f, .5f));
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static RectTransform CreateStretchImage(RectTransform parent, string name, Color color)
    {
        RectTransform rect = CreateImage(parent, name, Vector2.zero, Vector2.zero, color);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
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
        image.raycastTarget = false;
        image.preserveAspect = sprite != null;
        return rect;
    }

    private static RectTransform CreateRect(RectTransform parent, string name, Vector2 position, Vector2 size, Vector2 anchor)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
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
        colors.normalColor = Color.white;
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
        if (!scene.IsValid() || !scene.isLoaded)
            return null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == name)
                return root;
        return null;
    }
}
