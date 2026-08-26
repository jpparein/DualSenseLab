#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DualSenseVisualSetup
{
    private const int Width = 1024;
    private const int Height = 640;
    private const string ScenePath = "Assets/Scenes/DualSenseTester.unity";
    private const string SpriteFolder = "Assets/DualSenseVisual/Sprites";

    private static void AddVibrationTestsAutomatically()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != ScenePath) return;
            GameObject root = Find("DualSense Visual");
            if (root == null || root.transform.Find("Vibration Tests") != null) return;
            AddVibrationTests();
        };
    }

    private static void AddAudioTestsAutomatically()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != ScenePath) return;
            GameObject panel = Find("Dual Sense") ?? Find("PanelDualSense");
            if (panel == null || panel.transform.Find("Audio Tests") != null) return;
            AddAudioTests();
        };
    }

    private static void AddBatteryStatusAutomatically()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != ScenePath) return;
            GameObject panel = Find("Dual Sense") ?? Find("PanelDualSense");
            if (panel == null || panel.transform.Find("Battery Status") != null) return;
            AddBatteryStatus();
        };
    }

    private static void AddMotionTestsAutomatically()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().path != ScenePath) return;
            GameObject panel = Find("Dual Sense") ?? Find("PanelDualSense");
            if (panel != null && panel.transform.Find("Motion Sensors") == null) AddMotionTests();
        };
    }

    private static bool FindInSceneFileMarker()
    {
        if (!File.Exists(ScenePath)) return false;
        return File.ReadAllText(ScenePath).Contains("m_Name: DualSense Visual");
    }

    [MenuItem("Tools/DualSense/Construire le visuel %#d")]
    public static void Build()
    {
        Directory.CreateDirectory(SpriteFolder);
        GenerateVectorSprites();
        AssetDatabase.Refresh();
        ConfigurePngAsSprite("StickDiagnosticBase");
        ConfigurePngAsSprite("StickDiagnosticDot");

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject panel = Find("Dual Sense") ?? Find("PanelDualSense");
        if (panel == null || panel.GetComponent<RectTransform>() == null)
            throw new InvalidOperationException("Le Panel existant 'Dual Sense' ou 'PanelDualSense' est introuvable.");

        Image panelImage = panel.GetComponent<Image>();
        if (panelImage != null) panelImage.color = new Color(0.035f, 0.055f, 0.09f, 1f);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, panelRect.anchorMin.y);
        panelRect.anchorMax = new Vector2(1f, panelRect.anchorMax.y);
        panelRect.sizeDelta = new Vector2(0f, panelRect.sizeDelta.y);

        Transform oldRoot = panel.transform.Find("DualSense Visual");
        if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot.gameObject);
        Transform oldLeftDiagnostic = panel.transform.Find("Stick gauche");
        if (oldLeftDiagnostic != null) UnityEngine.Object.DestroyImmediate(oldLeftDiagnostic.gameObject);
        Transform oldRightDiagnostic = panel.transform.Find("Stick droit");
        if (oldRightDiagnostic != null) UnityEngine.Object.DestroyImmediate(oldRightDiagnostic.gameObject);

        GameObject root = new GameObject("DualSense Visual", typeof(RectTransform), typeof(DualSenseVisualController));
        root.transform.SetParent(panel.transform, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = new Vector2(1120f, 700f);
        rootRect.anchoredPosition = Vector2.zero;
        rootRect.anchoredPosition = new Vector2(-285f, 0f);

        Dictionary<string, Image> images = new Dictionary<string, Image>();
        string[] order = { "ControllerBase", "L2", "R2", "L1", "R1", "Touchpad", "DpadUp", "DpadDown", "DpadLeft", "DpadRight", "Square", "Triangle", "Circle", "Cross", "Create", "Options", "PS", "Micro", "LeftStick", "RightStick", "L3", "R3" };
        foreach (string item in order) images[item] = AddImage(root.transform, item);

        SerializedObject controller = new SerializedObject(root.GetComponent<DualSenseVisualController>());
        Bind(controller, images, "cross", "Cross"); Bind(controller, images, "circle", "Circle");
        Bind(controller, images, "square", "Square"); Bind(controller, images, "triangle", "Triangle");
        Bind(controller, images, "dpadUp", "DpadUp"); Bind(controller, images, "dpadDown", "DpadDown");
        Bind(controller, images, "dpadLeft", "DpadLeft"); Bind(controller, images, "dpadRight", "DpadRight");
        Bind(controller, images, "l1", "L1"); Bind(controller, images, "r1", "R1");
        Bind(controller, images, "l2", "L2"); Bind(controller, images, "r2", "R2");
        Bind(controller, images, "l3", "L3"); Bind(controller, images, "r3", "R3");
        Bind(controller, images, "create", "Create"); Bind(controller, images, "options", "Options");
        Bind(controller, images, "ps", "PS"); Bind(controller, images, "micro", "Micro");
        Bind(controller, images, "touchpad", "Touchpad"); Bind(controller, images, "leftStick", "LeftStick");
        Bind(controller, images, "rightStick", "RightStick");

        Text leftDiagnosticText;
        Text rightDiagnosticText;
        Image leftDiagnosticDot = AddStickDiagnostic(panel.transform, "Stick gauche", new Vector2(420f, 45f), out leftDiagnosticText);
        Image rightDiagnosticDot = AddStickDiagnostic(panel.transform, "Stick droit", new Vector2(745f, 45f), out rightDiagnosticText);
        controller.FindProperty("leftStickDiagnosticDot").objectReferenceValue = leftDiagnosticDot;
        controller.FindProperty("rightStickDiagnosticDot").objectReferenceValue = rightDiagnosticDot;
        controller.FindProperty("leftStickDiagnosticText").objectReferenceValue = leftDiagnosticText;
        controller.FindProperty("rightStickDiagnosticText").objectReferenceValue = rightDiagnosticText;
        controller.FindProperty("diagnosticStickMaxDistance").floatValue = 62f;
        controller.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        File.WriteAllText($"{SpriteFolder}/visual-v2.ready", "DualSense visual v2");
        Selection.activeGameObject = root;
        Debug.Log("DualSense Visual construit et scène sauvegardée.");
    }

    [MenuItem("Tools/DualSense/Séparer les fonds des sticks %#j")]
    public static void SeparateStickBases()
    {
        AssetDatabase.ImportAsset($"{SpriteFolder}/LeftStickBase.png", ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset($"{SpriteFolder}/RightStickBase.png", ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        ConfigurePngAsSprite("LeftStickBase");
        ConfigurePngAsSprite("RightStickBase");

        GameObject root = Find("DualSense Visual");
        if (root == null) throw new InvalidOperationException("DualSense Visual est introuvable.");

        Transform leftExisting = root.transform.Find("LeftStickBase");
        Transform rightExisting = root.transform.Find("RightStickBase");
        Image leftBase = leftExisting == null ? AddImage(root.transform, "LeftStickBase") : leftExisting.GetComponent<Image>();
        Image rightBase = rightExisting == null ? AddImage(root.transform, "RightStickBase") : rightExisting.GetComponent<Image>();
        leftBase.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/LeftStickBase.png");
        rightBase.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/RightStickBase.png");

        Transform controllerBase = root.transform.Find("ControllerBase");
        int baseIndex = controllerBase == null ? 0 : controllerBase.GetSiblingIndex() + 1;
        leftBase.transform.SetSiblingIndex(baseIndex);
        rightBase.transform.SetSiblingIndex(baseIndex + 1);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("Fonds des sticks séparés sans modifier les RectTransform existants.");
    }

    [MenuItem("Tools/DualSense/Ajouter les tests de vibration")]
    public static void AddVibrationTests()
    {
        GameObject root = Find("DualSense Visual");
        if (root == null) throw new InvalidOperationException("DualSense Visual est introuvable.");
        DualSenseVisualController component = root.GetComponent<DualSenseVisualController>();
        if (component == null) throw new InvalidOperationException("DualSenseVisualController est introuvable.");

        Transform existing = root.transform.Find("Vibration Tests");
        if (existing != null)
        {
            Selection.activeGameObject = existing.gameObject;
            return;
        }

        GameObject bar = new GameObject("Vibration Tests", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform barRect = bar.GetComponent<RectTransform>();
        barRect.SetParent(root.transform, false);
        barRect.anchorMin = barRect.anchorMax = barRect.pivot = new Vector2(0.5f, 0.5f);
        barRect.anchoredPosition = new Vector2(0f, -245f);
        barRect.sizeDelta = new Vector2(820f, 58f);
        bar.GetComponent<Image>().color = new Color(0.035f, 0.045f, 0.065f, 0.96f);

        Button low = AddVibrationButton(barRect, "Moteur grave", new Vector2(-310f, 0f), new Vector2(145f, 40f));
        Button high = AddVibrationButton(barRect, "Moteur aigu", new Vector2(-155f, 0f), new Vector2(145f, 40f));
        Button both = AddVibrationButton(barRect, "Les deux", new Vector2(-20f, 0f), new Vector2(105f, 40f));
        Button stop = AddVibrationButton(barRect, "ARRÊT", new Vector2(95f, 0f), new Vector2(105f, 40f));
        Button decrease = AddVibrationButton(barRect, "−", new Vector2(177f, 0f), new Vector2(42f, 40f));
        Text intensity = AddVibrationLabel(barRect, "75 %", new Vector2(238f, 0f), new Vector2(72f, 40f), 16);
        Button increase = AddVibrationButton(barRect, "+", new Vector2(299f, 0f), new Vector2(42f, 40f));

        SerializedObject controller = new SerializedObject(component);
        controller.FindProperty("lowMotorButton").objectReferenceValue = low;
        controller.FindProperty("highMotorButton").objectReferenceValue = high;
        controller.FindProperty("bothMotorsButton").objectReferenceValue = both;
        controller.FindProperty("stopMotorsButton").objectReferenceValue = stop;
        controller.FindProperty("decreaseVibrationButton").objectReferenceValue = decrease;
        controller.FindProperty("increaseVibrationButton").objectReferenceValue = increase;
        controller.FindProperty("lowMotorButtonImage").objectReferenceValue = low.image;
        controller.FindProperty("highMotorButtonImage").objectReferenceValue = high.image;
        controller.FindProperty("bothMotorsButtonImage").objectReferenceValue = both.image;
        controller.FindProperty("vibrationIntensityText").objectReferenceValue = intensity;
        controller.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Selection.activeGameObject = bar;
        Debug.Log("Tests de vibration ajoutés dans la scène et sauvegardés.");
    }

    [MenuItem("Tools/DualSense/Ajouter les tests haut-parleur et micro")]
    public static void AddAudioTests()
    {
        GameObject panel = Find("Dual Sense") ?? Find("PanelDualSense");
        if (panel == null) throw new InvalidOperationException("PanelDualSense est introuvable.");
        Transform existing = panel.transform.Find("Audio Tests");
        if (existing != null)
        {
            Selection.activeGameObject = existing.gameObject;
            return;
        }

        GameObject group = new GameObject("Audio Tests", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(DualSenseAudioTestController));
        RectTransform rect = group.GetComponent<RectTransform>();
        rect.SetParent(panel.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(525f, -245f);
        rect.sizeDelta = new Vector2(560f, 118f);
        group.GetComponent<Image>().color = new Color(0.035f, 0.045f, 0.065f, 0.96f);

        AddVibrationLabel(rect, "TEST AUDIO DUALSENSE", new Vector2(0f, 43f), new Vector2(520f, 24f), 16);
        Button speaker = AddVibrationButton(rect, "Haut-parleur", new Vector2(-190f, 8f), new Vector2(150f, 36f));
        Button microphone = AddVibrationButton(rect, "Tester le micro", new Vector2(-25f, 8f), new Vector2(150f, 36f));
        Button stop = AddVibrationButton(rect, "ARRÊT", new Vector2(115f, 8f), new Vector2(105f, 36f));

        GameObject meterBackground = new GameObject("Niveau micro", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform meterRect = meterBackground.GetComponent<RectTransform>();
        meterRect.SetParent(rect, false);
        meterRect.anchorMin = meterRect.anchorMax = meterRect.pivot = new Vector2(0.5f, 0.5f);
        meterRect.anchoredPosition = new Vector2(218f, 8f);
        meterRect.sizeDelta = new Vector2(90f, 18f);
        meterBackground.GetComponent<Image>().color = new Color(0.12f, 0.14f, 0.19f, 1f);

        GameObject meterFill = new GameObject("Remplissage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform fillRect = meterFill.GetComponent<RectTransform>();
        fillRect.SetParent(meterRect, false);
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(1f, 1f);
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);
        Image fill = meterFill.GetComponent<Image>();
        fill.color = Color.cyan;
        fillRect.localScale = new Vector3(0f, 1f, 1f);

        Text value = AddVibrationLabel(rect, "0 %", new Vector2(218f, -12f), new Vector2(90f, 20f), 12);
        Text status = AddVibrationLabel(rect, "Sélectionne la DualSense comme sortie audio Windows", new Vector2(0f, -34f), new Vector2(520f, 22f), 12);

        SerializedObject controller = new SerializedObject(group.GetComponent<DualSenseAudioTestController>());
        controller.FindProperty("speakerButton").objectReferenceValue = speaker;
        controller.FindProperty("microphoneButton").objectReferenceValue = microphone;
        controller.FindProperty("stopButton").objectReferenceValue = stop;
        controller.FindProperty("microphoneLevel").objectReferenceValue = fill;
        controller.FindProperty("statusText").objectReferenceValue = status;
        controller.FindProperty("microphoneValueText").objectReferenceValue = value;
        controller.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Selection.activeGameObject = group;
        Debug.Log("Tests haut-parleur et microphone ajoutés dans la scène et sauvegardés.");
    }

    [MenuItem("Tools/DualSense/Ajouter le niveau de batterie")]
    public static void AddBatteryStatus()
    {
        GameObject panel = Find("Dual Sense") ?? Find("PanelDualSense");
        if (panel == null) throw new InvalidOperationException("PanelDualSense est introuvable.");
        Transform existing = panel.transform.Find("Battery Status");
        if (existing != null)
        {
            Selection.activeGameObject = existing.gameObject;
            return;
        }

        GameObject group = new GameObject("Battery Status", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(DualSenseBatteryController));
        RectTransform rect = group.GetComponent<RectTransform>();
        rect.SetParent(panel.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(525f, -105f);
        rect.sizeDelta = new Vector2(560f, 92f);
        group.GetComponent<Image>().color = new Color(0.035f, 0.045f, 0.065f, 0.96f);

        AddVibrationLabel(rect, "BATTERIE DUALSENSE", new Vector2(0f, 30f), new Vector2(520f, 22f), 16);
        GameObject batteryBackground = new GameObject("Jauge batterie", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform batteryRect = batteryBackground.GetComponent<RectTransform>();
        batteryRect.SetParent(rect, false);
        batteryRect.anchorMin = batteryRect.anchorMax = batteryRect.pivot = new Vector2(0.5f, 0.5f);
        batteryRect.anchoredPosition = new Vector2(-145f, -2f);
        batteryRect.sizeDelta = new Vector2(180f, 24f);
        batteryBackground.GetComponent<Image>().color = new Color(0.12f, 0.14f, 0.19f, 1f);

        GameObject fillObject = new GameObject("Remplissage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.SetParent(batteryRect, false);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.offsetMin = new Vector2(3f, 3f);
        fillRect.offsetMax = new Vector2(-3f, -3f);
        Image fill = fillObject.GetComponent<Image>();
        fill.color = Color.cyan;
        fillRect.localScale = new Vector3(0f, 1f, 1f);

        Text percentage = AddVibrationLabel(rect, "-- %", new Vector2(-15f, -2f), new Vector2(90f, 26f), 18);
        Text status = AddVibrationLabel(rect, "Batterie indisponible", new Vector2(105f, 4f), new Vector2(170f, 22f), 14);
        Text connection = AddVibrationLabel(rect, "USB / Bluetooth", new Vector2(105f, -18f), new Vector2(170f, 18f), 11);

        SerializedObject controller = new SerializedObject(group.GetComponent<DualSenseBatteryController>());
        controller.FindProperty("batteryFill").objectReferenceValue = fill;
        controller.FindProperty("percentageText").objectReferenceValue = percentage;
        controller.FindProperty("statusText").objectReferenceValue = status;
        controller.FindProperty("connectionText").objectReferenceValue = connection;
        controller.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Selection.activeGameObject = group;
        Debug.Log("Niveau et état de batterie ajoutés dans la scène et sauvegardés.");
    }

    [MenuItem("Tools/DualSense/Ajouter gyroscope et accéléromètre")]
    public static void AddMotionTests()
    {
        GameObject panel = Find("Dual Sense") ?? Find("PanelDualSense");
        if (panel == null) throw new InvalidOperationException("PanelDualSense est introuvable.");
        if (panel.transform.Find("Motion Sensors") != null) return;
        GameObject group = new GameObject("Motion Sensors", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(DualSenseMotionController));
        RectTransform rect = group.GetComponent<RectTransform>();
        rect.SetParent(panel.transform, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(0f, 245f); rect.sizeDelta = new Vector2(650f, 92f);
        group.GetComponent<Image>().color = new Color(.035f, .045f, .065f, .96f);
        Text gyroText = AddVibrationLabel(rect, "GYRO  X      0  Y      0  Z      0", new Vector2(-90f, 18f), new Vector2(440f, 26f), 14);
        Text accelText = AddVibrationLabel(rect, "ACCEL X      0  Y      0  Z      0", new Vector2(-90f, -18f), new Vector2(440f, 26f), 14);
        RectTransform gyroDot = AddMotionIndicator(rect, "Direction gyro", new Vector2(190f, 18f));
        RectTransform accelDot = AddMotionIndicator(rect, "Direction accel", new Vector2(265f, 18f));
        SerializedObject controller = new SerializedObject(group.GetComponent<DualSenseMotionController>());
        controller.FindProperty("gyroscopeText").objectReferenceValue = gyroText;
        controller.FindProperty("accelerometerText").objectReferenceValue = accelText;
        controller.FindProperty("gyroscopeDot").objectReferenceValue = gyroDot;
        controller.FindProperty("accelerometerDot").objectReferenceValue = accelDot;
        controller.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Selection.activeGameObject = group;
    }

    [MenuItem("Tools/DualSense/Améliorer affichage gyroscope et accéléromètre")]
    public static void UpgradeMotionTests()
    {
        GameObject group = Find("Motion Sensors");
        if (group == null) { AddMotionTests(); group = Find("Motion Sensors"); }
        RectTransform root = group.GetComponent<RectTransform>();
        DualSenseMotionController motion = group.GetComponent<DualSenseMotionController>();
        SerializedObject old = new SerializedObject(motion);
        Text oldGyroText = old.FindProperty("gyroscopeText").objectReferenceValue as Text;
        Text oldAccelText = old.FindProperty("accelerometerText").objectReferenceValue as Text;
        RectTransform oldGyroDot = old.FindProperty("gyroscopeDot").objectReferenceValue as RectTransform;
        RectTransform oldAccelDot = old.FindProperty("accelerometerDot").objectReferenceValue as RectTransform;
        if (oldGyroText != null) Undo.DestroyObjectImmediate(oldGyroText.gameObject);
        if (oldAccelText != null) Undo.DestroyObjectImmediate(oldAccelText.gameObject);
        if (oldGyroDot != null) Undo.DestroyObjectImmediate(oldGyroDot.parent.gameObject);
        if (oldAccelDot != null) Undo.DestroyObjectImmediate(oldAccelDot.parent.gameObject);

        root.sizeDelta = new Vector2(650f, 190f);
        Text gyroText; RectTransform gyroDot;
        Text accelText; RectTransform accelDot;
        AddMotionCard(root, "Gyroscope", "GYROSCOPE", new Vector2(-160f, 0f), out gyroText, out gyroDot);
        AddMotionCard(root, "Accelerometre", "ACCÉLÉROMÈTRE", new Vector2(160f, 0f), out accelText, out accelDot);

        SerializedObject controller = new SerializedObject(motion);
        controller.FindProperty("gyroscopeText").objectReferenceValue = gyroText;
        controller.FindProperty("accelerometerText").objectReferenceValue = accelText;
        controller.FindProperty("gyroscopeDot").objectReferenceValue = gyroDot;
        controller.FindProperty("accelerometerDot").objectReferenceValue = accelDot;
        controller.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Selection.activeGameObject = group;
    }

    private static void AddMotionCard(RectTransform parent, string name, string title, Vector2 position, out Text valueText, out RectTransform dot)
    {
        GameObject card = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.SetParent(parent, false); cardRect.anchorMin = cardRect.anchorMax = cardRect.pivot = new Vector2(.5f, .5f);
        cardRect.anchoredPosition = position; cardRect.sizeDelta = new Vector2(300f, 176f);
        card.GetComponent<Image>().color = new Color(.075f, .09f, .125f, 1f);
        AddVibrationLabel(cardRect, title, new Vector2(0f, 61f), new Vector2(270f, 24f), 16).fontStyle = FontStyle.Bold;

        GameObject plot = new GameObject("Zone visuelle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform plotRect = plot.GetComponent<RectTransform>(); plotRect.SetParent(cardRect, false);
        plotRect.anchorMin = plotRect.anchorMax = plotRect.pivot = new Vector2(.5f, .5f); plotRect.anchoredPosition = new Vector2(0f, 10f); plotRect.sizeDelta = new Vector2(86f, 86f);
        Image plotImage = plot.GetComponent<Image>();
        plotImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DualSenseVisual/Sprites/StickDiagnosticBase.png");
        plotImage.color = new Color(.75f, .8f, .9f, .7f); plotImage.preserveAspect = true;

        GameObject point = new GameObject("Point mobile", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dot = point.GetComponent<RectTransform>(); dot.SetParent(plotRect, false);
        dot.anchorMin = dot.anchorMax = dot.pivot = new Vector2(.5f, .5f); dot.sizeDelta = new Vector2(13f, 13f);
        Image pointImage = point.GetComponent<Image>();
        pointImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DualSenseVisual/Sprites/StickDiagnosticDot.png");
        pointImage.color = Color.cyan; pointImage.preserveAspect = true;
        valueText = AddVibrationLabel(cardRect, "X 0   Y 0   Z 0", new Vector2(0f, -57f), new Vector2(280f, 25f), 13);
    }

    [MenuItem("Tools/DualSense/Créer le visuel 2D des capteurs")]
    public static void BuildMotionVisual2D()
    {
        GameObject group = Find("Motion Sensors");
        if (group == null) { AddMotionTests(); group = Find("Motion Sensors"); }
        RectTransform root = group.GetComponent<RectTransform>();
        Vector2 preservedPosition = root.anchoredPosition;
        for (int i = root.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(root.GetChild(i).gameObject);
        root.anchoredPosition = preservedPosition;
        root.sizeDelta = new Vector2(650f, 190f);

        Text gyroText; RectTransform gyroFace; RectTransform gyroSide;
        AddGyroscopeCard(root, new Vector2(-160f, 0f), out gyroText, out gyroFace, out gyroSide);
        Text accelText; RectTransform accelBubble;
        AddAccelerometerCard(root, new Vector2(160f, 0f), out accelText, out accelBubble);

        SerializedObject controller = new SerializedObject(group.GetComponent<DualSenseMotionController>());
        controller.FindProperty("gyroscopeText").objectReferenceValue = gyroText;
        controller.FindProperty("accelerometerText").objectReferenceValue = accelText;
        controller.FindProperty("gyroscopeDot").objectReferenceValue = gyroFace;
        controller.FindProperty("gyroscopeSide").objectReferenceValue = gyroSide;
        controller.FindProperty("accelerometerDot").objectReferenceValue = accelBubble;
        controller.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Selection.activeGameObject = group;
    }

    private static RectTransform AddSensorCard(RectTransform parent, string name, string title, Vector2 position)
    {
        GameObject card = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = card.GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = new Vector2(300f, 176f);
        card.GetComponent<Image>().color = new Color(.075f, .09f, .125f, 1f);
        Text heading = AddVibrationLabel(rect, title, new Vector2(0f, 62f), new Vector2(280f, 24f), 16); heading.fontStyle = FontStyle.Bold;
        return rect;
    }

    private static void AddGyroscopeCard(RectTransform parent, Vector2 position, out Text valueText, out RectTransform face, out RectTransform side)
    {
        RectTransform card = AddSensorCard(parent, "Gyroscope 2D", "GYROSCOPE · ROTATION", position);
        GameObject faceObject = new GameObject("Vue face", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        face = faceObject.GetComponent<RectTransform>(); face.SetParent(card, false); face.anchorMin = face.anchorMax = face.pivot = new Vector2(.5f, .5f);
        face.anchoredPosition = new Vector2(0f, 14f); face.sizeDelta = new Vector2(220f, 112f);
        const string iconPath = "Assets/DualSenseVisual/Sprites/GyroControllerSimple.png";
        TextureImporter iconImporter = AssetImporter.GetAtPath(iconPath) as TextureImporter;
        if (iconImporter != null && (iconImporter.textureType != TextureImporterType.Sprite || iconImporter.spriteImportMode != SpriteImportMode.Single))
        {
            iconImporter.textureType = TextureImporterType.Sprite;
            iconImporter.spriteImportMode = SpriteImportMode.Single;
            iconImporter.alphaIsTransparency = true;
            iconImporter.mipmapEnabled = false;
            iconImporter.SaveAndReimport();
        }
        Image faceImage = faceObject.GetComponent<Image>(); faceImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath); faceImage.color = Color.white; faceImage.preserveAspect = true;
        AddVibrationLabel(card, "INCLINAISON ET BASCULE", new Vector2(0f, -31f), new Vector2(200f, 18f), 10);

        GameObject directionLine = new GameObject("Axe rotation gauche droite", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform lineRect = directionLine.GetComponent<RectTransform>(); lineRect.SetParent(card, false);
        lineRect.anchorMin = lineRect.anchorMax = lineRect.pivot = new Vector2(.5f, .5f); lineRect.anchoredPosition = new Vector2(0f, -40f); lineRect.sizeDelta = new Vector2(105f, 2f);
        directionLine.GetComponent<Image>().color = new Color(.65f, .72f, .85f, .8f);
        GameObject sideObject = new GameObject("Indicateur rotation gauche droite", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        side = sideObject.GetComponent<RectTransform>(); side.SetParent(card, false); side.anchorMin = side.anchorMax = side.pivot = new Vector2(.5f, .5f);
        side.anchoredPosition = new Vector2(0f, -40f); side.sizeDelta = new Vector2(10f, 10f);
        sideObject.GetComponent<Image>().color = Color.cyan;
        AddVibrationLabel(card, "ROTATION GAUCHE / DROITE", new Vector2(0f, -54f), new Vector2(210f, 16f), 9);
        valueText = AddVibrationLabel(card, "X 0   Y 0   Z 0", new Vector2(0f, -70f), new Vector2(280f, 18f), 10);
    }

    private static void AddAccelerometerCard(RectTransform parent, Vector2 position, out Text valueText, out RectTransform bubble)
    {
        RectTransform card = AddSensorCard(parent, "Accelerometre", "ACCÉLÉROMÈTRE · NIVEAU", position);
        GameObject level = new GameObject("Niveau à bulle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform levelRect = level.GetComponent<RectTransform>(); levelRect.SetParent(card, false);
        levelRect.anchorMin = levelRect.anchorMax = levelRect.pivot = new Vector2(.5f, .5f); levelRect.anchoredPosition = new Vector2(0f, 8f); levelRect.sizeDelta = new Vector2(92f, 92f);
        Image levelImage = level.GetComponent<Image>(); levelImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DualSenseVisual/Sprites/StickDiagnosticBase.png"); levelImage.color = new Color(.8f, .85f, .95f, .85f); levelImage.preserveAspect = true;
        GameObject point = new GameObject("Bille", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bubble = point.GetComponent<RectTransform>(); bubble.SetParent(levelRect, false); bubble.anchorMin = bubble.anchorMax = bubble.pivot = new Vector2(.5f, .5f); bubble.sizeDelta = new Vector2(16f, 16f);
        Image bubbleImage = point.GetComponent<Image>(); bubbleImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DualSenseVisual/Sprites/StickDiagnosticDot.png"); bubbleImage.color = Color.cyan; bubbleImage.preserveAspect = true;
        valueText = AddVibrationLabel(card, "X 0   Y 0   Z 0", new Vector2(0f, -58f), new Vector2(280f, 22f), 12);
    }

    private static RectTransform AddMotionIndicator(RectTransform parent, string name, Vector2 position)
    {
        GameObject box = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform boxRect = box.GetComponent<RectTransform>(); boxRect.SetParent(parent, false);
        boxRect.anchorMin = boxRect.anchorMax = boxRect.pivot = new Vector2(.5f, .5f); boxRect.anchoredPosition = position; boxRect.sizeDelta = new Vector2(58f, 58f);
        box.GetComponent<Image>().color = new Color(.12f, .14f, .19f, 1f);
        GameObject dot = new GameObject("Point", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform dotRect = dot.GetComponent<RectTransform>(); dotRect.SetParent(boxRect, false);
        dotRect.anchorMin = dotRect.anchorMax = dotRect.pivot = new Vector2(.5f, .5f); dotRect.sizeDelta = new Vector2(10f, 10f);
        dot.GetComponent<Image>().color = Color.cyan; return dotRect;
    }

    [MenuItem("Tools/DualSense/Recharger la scène sauvegardée %#k")]
    public static void ReloadSavedScene()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    private static GameObject Find(string name)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform item in all) if (item.name == name) return item.gameObject;
        }
        return null;
    }

    private static Button AddVibrationButton(RectTransform parent, string label, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = go.GetComponent<Image>();
        image.color = new Color(0.12f, 0.14f, 0.19f, 1f);
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        AddVibrationLabel(rect, label, Vector2.zero, size, 14);
        return button;
    }

    private static Text AddVibrationLabel(RectTransform parent, string value, Vector2 position, Vector2 size, int fontSize)
    {
        GameObject go = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text label = go.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = fontSize;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        label.text = value;
        return label;
    }

    private static Image AddImage(Transform parent, string spriteName)
    {
        GameObject go = new GameObject(spriteName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1120f, 700f);
        rect.anchoredPosition = Vector2.zero;
        Image image = go.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/{spriteName}.png");
        image.color = Color.white;
        image.raycastTarget = false;
        image.preserveAspect = true;
        return image;
    }

    private static void Bind(SerializedObject controller, Dictionary<string, Image> images, string field, string key)
        => controller.FindProperty(field).objectReferenceValue = images[key];

    private static Image AddStickDiagnostic(Transform parent, string name, Vector2 position, out Text label)
    {
        GameObject group = new GameObject(name, typeof(RectTransform));
        group.transform.SetParent(parent, false);
        RectTransform groupRect = group.GetComponent<RectTransform>();
        groupRect.anchorMin = groupRect.anchorMax = groupRect.pivot = new Vector2(0.5f, 0.5f);
        groupRect.sizeDelta = new Vector2(300f, 280f);
        groupRect.anchoredPosition = position;

        Image background = AddDiagnosticImage(group.transform, "Piste", "StickDiagnosticBase", new Vector2(300f, 187.5f));
        Image dot = AddDiagnosticImage(group.transform, "Point", "StickDiagnosticDot", new Vector2(300f, 187.5f));
        background.rectTransform.anchoredPosition = new Vector2(0f, 35f);
        dot.rectTransform.anchoredPosition = new Vector2(0f, 35f);
        GameObject textObject = new GameObject("Valeurs", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(group.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(300f, 70f);
        textRect.anchoredPosition = new Vector2(0f, -90f);
        label = textObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 20;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.text = name.ToUpperInvariant() + "\nX +0.000   Y +0.000";
        label.raycastTarget = false;
        return dot;
    }

    private static Image AddDiagnosticImage(Transform parent, string name, string spriteName, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
        Image image = go.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/{spriteName}.png");
        image.color = Color.white;
        image.raycastTarget = false;
        image.preserveAspect = true;
        return image;
    }

    private static void GenerateSprites()
    {
        Save("ControllerBase", p => DrawBase(p));
        Save("Touchpad", p => RoundedRect(p, 365, 376, 659, 530, 30, 6));
        // La piste des sticks reste dans ControllerBase ; seuls les capuchons se déplacent.
        Save("LeftStick", p => { Circle(p, 382, 214, 31, 7); Circle(p, 382, 214, 25, 2); Disc(p,382,214,5); });
        Save("RightStick", p => { Circle(p, 642, 214, 31, 7); Circle(p, 642, 214, 25, 2); Disc(p,642,214,5); });
        Save("L3", p => Circle(p, 382, 214, 17, 4)); Save("R3", p => Circle(p, 642, 214, 17, 4));
        Save("Cross", p => { Circle(p, 830, 275, 34, 6); Line(p, 816,289,844,261,7); Line(p,844,289,816,261,7); });
        Save("Circle", p => { Circle(p, 892, 334, 34, 6); Circle(p,892,334,14,5); });
        Save("Square", p => { Circle(p, 768, 334, 34, 6); Rect(p,756,322,780,346,5); });
        Save("Triangle", p => { Circle(p, 830, 393, 34, 6); Triangle(p,830,408,816,382,844,382,5); });
        Save("DpadUp", p => RoundedRect(p, 199, 355, 237, 407, 9, 6));
        Save("DpadDown", p => RoundedRect(p, 199, 260, 237, 311, 9, 6));
        Save("DpadLeft", p => RoundedRect(p, 150, 315, 195, 351, 9, 6));
        Save("DpadRight", p => RoundedRect(p, 241, 315, 286, 351, 9, 6));
        Save("L1", p => RoundedRect(p, 151, 503, 329, 542, 18, 7));
        Save("R1", p => RoundedRect(p, 695, 503, 873, 542, 18, 7));
        Save("L2", p => RoundedRect(p, 181, 548, 310, 579, 14, 6));
        Save("R2", p => RoundedRect(p, 714, 548, 843, 579, 14, 6));
        Save("Create", p => { Line(p, 323, 397, 339, 405, 4); Line(p, 323, 413, 339, 421, 4); });
        Save("Options", p => { Line(p, 685, 397, 701, 397, 4); Line(p, 685, 409, 701, 409, 4); Line(p, 685, 421, 701, 421, 4); });
        Save("PS", p => { Line(p, 500, 145, 500, 174, 6); Line(p, 500, 174, 516, 174, 6); Line(p, 516, 174, 516, 161, 6); Line(p, 516, 161, 503, 161, 5); });
        Save("Micro", p => { RoundedRect(p, 505, 105, 519, 129, 6, 4); Line(p, 499, 119, 499, 132, 3); Line(p, 499, 132, 525, 132, 3); Line(p, 525, 132, 525, 119, 3); Line(p, 512, 132, 512, 140, 3); });
    }

    private static void GenerateVectorSprites()
    {
        const string stroke = "fill='none' stroke='white' stroke-width='6' stroke-linecap='round' stroke-linejoin='round'";
        SaveSvg("ControllerBase", $@"
<path {stroke} d='M222 148 C177 148 144 172 119 222 C88 284 80 403 96 485 C105 535 132 582 176 590 C198 594 218 580 233 553 L315 456 C337 435 368 426 410 426 H614 C656 426 687 435 709 456 L791 553 C806 580 826 594 848 590 C892 582 919 535 928 485 C944 403 936 284 905 222 C880 172 847 148 802 148 C731 148 684 121 620 112 H404 C340 121 293 148 222 148Z'/>
");
        SaveSvg("LeftStickBase", $"<circle {stroke} cx='390' cy='365' r='55'/>");
        SaveSvg("RightStickBase", $"<circle {stroke} cx='634' cy='365' r='55'/>");
        SaveSvg("Touchpad", $"<path {stroke} d='M357 145 H667 Q677 145 675 158 L660 280 Q657 302 634 307 H390 Q367 302 364 280 L349 158 Q347 145 357 145Z'/>");
        SaveSvg("LeftStick", StickCap(390,365,stroke)); SaveSvg("RightStick", StickCap(634,365,stroke));
        SaveSvg("L3", $"<circle {stroke} cx='390' cy='365' r='30'/>");
        SaveSvg("R3", $"<circle {stroke} cx='634' cy='365' r='30'/>");
        SaveSvg("Cross", FaceButton(795,350,"<path d='M-12-12L12 12M12-12L-12 12'/>",stroke));
        SaveSvg("Circle", FaceButton(845,300,"<circle cx='0' cy='0' r='12'/>",stroke));
        SaveSvg("Square", FaceButton(745,300,"<rect x='-12' y='-12' width='24' height='24' rx='2'/>",stroke));
        SaveSvg("Triangle", FaceButton(795,250,"<path d='M0-14L14 12H-14Z'/>",stroke));
        SaveSvg("DpadUp", $"<rect {stroke} x='184' y='216' width='44' height='57' rx='10'/>");
        SaveSvg("DpadDown", $"<rect {stroke} x='184' y='310' width='44' height='57' rx='10'/>");
        SaveSvg("DpadLeft", $"<rect {stroke} x='133' y='270' width='57' height='44' rx='10'/>");
        SaveSvg("DpadRight", $"<rect {stroke} x='222' y='270' width='57' height='44' rx='10'/>");
        SaveSvg("L1", $"<path {stroke} d='M174 128 Q177 107 199 104 H302 Q322 107 326 128 Q296 135 250 135 Q204 135 174 128Z'/>");
        SaveSvg("R1", $"<path {stroke} d='M850 128 Q847 107 825 104 H722 Q702 107 698 128 Q728 135 774 135 Q820 135 850 128Z'/>");
        SaveSvg("L2", $"<path {stroke} d='M196 91 Q198 67 218 61 H284 Q304 67 306 91Z'/>");
        SaveSvg("R2", $"<path {stroke} d='M828 91 Q826 67 806 61 H740 Q720 67 718 91Z'/>");
        SaveSvg("Create", $"<path {stroke} d='M315 201l15 8-15 8'/>");
        SaveSvg("Options", $"<path {stroke} d='M694 201h17m-17 10h17m-17 10h17'/>");
        SaveSvg("PS", $"<circle {stroke} cx='512' cy='394' r='16'/><path {stroke} d='M505 403v-18h10q7 0 7 6t-7 6h-10'/>");
        SaveSvg("Micro", $"<rect {stroke} x='506' y='414' width='12' height='17' rx='6'/><path {stroke} d='M500 425v3q0 8 12 8t12-8v-3m-12 11v7'/>");
        SaveSvg("StickDiagnosticBase", $"<circle {stroke} cx='512' cy='320' r='235'/><path {stroke} d='M277 320h470M512 85v470'/><circle {stroke} cx='512' cy='320' r='42'/>");
        SaveSvg("StickDiagnosticDot", "<circle fill='white' cx='512' cy='320' r='22'/>");
        Save("StickDiagnosticBase", p => { Circle(p,512,320,235,6); Line(p,277,320,747,320,4); Line(p,512,85,512,555,4); Circle(p,512,320,42,4); });
        Save("StickDiagnosticDot", p => Disc(p,512,320,22));
    }

    private static string StickCap(int x, int y, string stroke)
        => $"<circle {stroke} cx='{x}' cy='{y}' r='30'/><circle fill='white' cx='{x}' cy='{y}' r='5'/>";

    private static string FaceButton(int x, int y, string symbol, string stroke)
        => $"<g transform='translate({x} {y})' {stroke}><circle cx='0' cy='0' r='30'/>{symbol}</g>";

    private static void SaveSvg(string name, string body)
    {
        string svg = $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 {Width} {Height}'>{body}</svg>";
        string path = $"{SpriteFolder}/{name}.svg";
        File.WriteAllText(path, svg);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
    }

    private static void ConfigurePngAsSprite(string name)
    {
        string path = $"{SpriteFolder}/{name}.png";
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static void DrawBase(Color32[] p)
    {
        // Silhouette frontale douce et symétrique inspirée de la DualSense.
        Bezier(p, new Vector2(237,526), new Vector2(152,526), new Vector2(105,494), new Vector2(82,430), 8);
        Bezier(p, new Vector2(82,430), new Vector2(52,344), new Vector2(45,181), new Vector2(67,103), 8);
        Bezier(p, new Vector2(67,103), new Vector2(82,48), new Vector2(135,37), new Vector2(172,69), 8);
        Bezier(p, new Vector2(172,69), new Vector2(210,103), new Vector2(225,159), new Vector2(279,191), 8);
        Bezier(p, new Vector2(279,191), new Vector2(340,226), new Vector2(406,239), new Vector2(512,239), 8);
        Bezier(p, new Vector2(512,239), new Vector2(618,239), new Vector2(684,226), new Vector2(745,191), 8);
        Bezier(p, new Vector2(745,191), new Vector2(799,159), new Vector2(814,103), new Vector2(852,69), 8);
        Bezier(p, new Vector2(852,69), new Vector2(889,37), new Vector2(942,48), new Vector2(957,103), 8);
        Bezier(p, new Vector2(957,103), new Vector2(979,181), new Vector2(972,344), new Vector2(942,430), 8);
        Bezier(p, new Vector2(942,430), new Vector2(919,494), new Vector2(872,526), new Vector2(787,526), 8);
        Line(p,787,526,237,526,8);
        Bezier(p,new Vector2(172,69),new Vector2(207,132),new Vector2(236,202),new Vector2(300,238),5);
        Bezier(p,new Vector2(852,69),new Vector2(817,132),new Vector2(788,202),new Vector2(724,238),5);
        Bezier(p,new Vector2(301,238),new Vector2(346,264),new Vector2(397,275),new Vector2(448,276),4);
        Bezier(p,new Vector2(723,238),new Vector2(678,264),new Vector2(627,275),new Vector2(576,276),4);
        // Pistes fixes et repères centraux pour lire immédiatement la position analogique.
        StickTrack(p,382,214); StickTrack(p,642,214);
        Line(p,446,83,578,83,4); Line(p,462,70,562,70,3);
        for(int x=474;x<=550;x+=19) Circle(p,x,337,3,3);
    }

    private static void Save(string name, Action<Color32[]> draw)
    {
        Color32[] pixels = new Color32[Width * Height];
        draw(pixels);
        Texture2D texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false, true);
        texture.SetPixels32(pixels); texture.Apply();
        File.WriteAllBytes($"{SpriteFolder}/{name}.png", texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset($"{SpriteFolder}/{name}.png", ImportAssetOptions.ForceUpdate);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath($"{SpriteFolder}/{name}.png");
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear; importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static void Pixel(Color32[] p, int x, int y)
    { if (x >= 0 && x < Width && y >= 0 && y < Height) p[y * Width + x] = new Color32(255,255,255,255); }
    private static void Disc(Color32[] p, int cx, int cy, int r)
    { for (int y=-r;y<=r;y++) for(int x=-r;x<=r;x++) if(x*x+y*y<=r*r) Pixel(p,cx+x,cy+y); }
    private static void Line(Color32[] p, int x0,int y0,int x1,int y1,int w)
    { int dx=x1-x0,dy=y1-y0,steps=Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dy)); for(int i=0;i<=steps;i++){float t=steps==0?0:(float)i/steps;Disc(p,Mathf.RoundToInt(x0+dx*t),Mathf.RoundToInt(y0+dy*t),w/2);} }
    private static void Circle(Color32[] p,int cx,int cy,int r,int w)
    { for(int i=0;i<360;i++){float a=i*Mathf.Deg2Rad;Disc(p,cx+Mathf.RoundToInt(Mathf.Cos(a)*r),cy+Mathf.RoundToInt(Mathf.Sin(a)*r),w/2);} }
    private static void Rect(Color32[] p,int x0,int y0,int x1,int y1,int w)
    { Line(p,x0,y0,x1,y0,w);Line(p,x1,y0,x1,y1,w);Line(p,x1,y1,x0,y1,w);Line(p,x0,y1,x0,y0,w); }
    private static void RoundedRect(Color32[] p,int x0,int y0,int x1,int y1,int r,int w)
    { Line(p,x0+r,y0,x1-r,y0,w);Line(p,x0+r,y1,x1-r,y1,w);Line(p,x0,y0+r,x0,y1-r,w);Line(p,x1,y0+r,x1,y1-r,w); Arc(p,x0+r,y0+r,r,180,270,w);Arc(p,x1-r,y0+r,r,270,360,w);Arc(p,x1-r,y1-r,r,0,90,w);Arc(p,x0+r,y1-r,r,90,180,w); }
    private static void Arc(Color32[] p,int cx,int cy,int r,int a0,int a1,int w)
    { for(int i=a0;i<=a1;i++){float a=i*Mathf.Deg2Rad;Disc(p,cx+Mathf.RoundToInt(Mathf.Cos(a)*r),cy+Mathf.RoundToInt(Mathf.Sin(a)*r),w/2);} }
    private static void Triangle(Color32[] p,int ax,int ay,int bx,int by,int cx,int cy,int w)
    { Line(p,ax,ay,bx,by,w);Line(p,bx,by,cx,cy,w);Line(p,cx,cy,ax,ay,w); }
    private static void Polyline(Color32[] p,Vector2[] v,bool close,int w)
    { for(int i=0;i<v.Length-1;i++)Line(p,(int)v[i].x,(int)v[i].y,(int)v[i+1].x,(int)v[i+1].y,w);if(close)Line(p,(int)v[v.Length-1].x,(int)v[v.Length-1].y,(int)v[0].x,(int)v[0].y,w); }
    private static void Arrow(Color32[] p,int cx,int cy,float rotation)
    { float a=rotation*Mathf.Deg2Rad; Vector2[] v={new Vector2(0,24),new Vector2(-18,-12),new Vector2(18,-12)};for(int i=0;i<3;i++){float x=v[i].x,y=v[i].y;v[i]=new Vector2(cx+x*Mathf.Cos(a)-y*Mathf.Sin(a),cy+x*Mathf.Sin(a)+y*Mathf.Cos(a));}Triangle(p,(int)v[0].x,(int)v[0].y,(int)v[1].x,(int)v[1].y,(int)v[2].x,(int)v[2].y,6); }
    private static void Bezier(Color32[] p, Vector2 a, Vector2 b, Vector2 c, Vector2 d, int w)
    { Vector2 last=a; for(int i=1;i<=80;i++){float t=i/80f,u=1f-t;Vector2 next=u*u*u*a+3f*u*u*t*b+3f*u*t*t*c+t*t*t*d;Line(p,Mathf.RoundToInt(last.x),Mathf.RoundToInt(last.y),Mathf.RoundToInt(next.x),Mathf.RoundToInt(next.y),w);last=next;} }
    private static void StickTrack(Color32[] p,int cx,int cy)
    { Circle(p,cx,cy,61,5); Circle(p,cx,cy,49,2); Line(p,cx-61,cy,cx-38,cy,2);Line(p,cx+38,cy,cx+61,cy,2);Line(p,cx,cy-61,cx,cy-38,2);Line(p,cx,cy+38,cx,cy+61,2);Disc(p,cx,cy,3); }
}
#endif
