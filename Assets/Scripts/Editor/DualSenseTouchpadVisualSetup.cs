using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DualSenseTouchpadVisualSetup
{
    private const string PointName = "Position tactile";

    [InitializeOnLoadMethod]
    private static void BuildAfterReload()
    {
        EditorApplication.delayCall += TryBuild;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += TryBuild;
        };
    }

    private static void TryBuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        DualSenseVisualController controller = Object.FindFirstObjectByType<DualSenseVisualController>();
        if (controller == null) return;

        SerializedObject serializedController = new SerializedObject(controller);
        Image touchpad = serializedController.FindProperty("touchpad").objectReferenceValue as Image;
        if (touchpad != null && (touchpad.transform.Find(PointName) == null ||
            serializedController.FindProperty("touchpadPoint").objectReferenceValue == null))
            Build();
    }

    [MenuItem("Tools/DualSense/Ajouter le suivi du pavé tactile")]
    public static void Build()
    {
        DualSenseVisualController controller = Object.FindFirstObjectByType<DualSenseVisualController>();
        if (controller == null) return;

        SerializedObject serializedController = new SerializedObject(controller);
        Image touchpad = serializedController.FindProperty("touchpad").objectReferenceValue as Image;
        if (touchpad == null) return;

        Transform existing = touchpad.transform.Find(PointName);
        Image point = existing == null ? CreatePoint(touchpad.rectTransform) : existing.GetComponent<Image>();
        serializedController.FindProperty("touchpadPoint").objectReferenceValue = point;
        serializedController.ApplyModifiedPropertiesWithoutUndo();

        point.gameObject.SetActive(false);
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        SceneView.RepaintAll();
    }

    private static Image CreatePoint(RectTransform parent)
    {
        Sprite circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        GameObject pointObject = new GameObject(PointName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        Undo.RegisterCreatedObjectUndo(pointObject, "Ajouter le suivi tactile");
        RectTransform pointRect = pointObject.GetComponent<RectTransform>();
        pointRect.SetParent(parent, false);
        pointRect.anchorMin = pointRect.anchorMax = pointRect.pivot = new Vector2(.5f, .5f);
        pointRect.anchoredPosition = Vector2.zero;
        pointRect.sizeDelta = new Vector2(22f, 22f);

        Image point = pointObject.GetComponent<Image>();
        point.sprite = circle;
        point.color = Color.cyan;
        point.preserveAspect = true;
        point.raycastTarget = false;

        GameObject haloObject = new GameObject("Halo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform haloRect = haloObject.GetComponent<RectTransform>();
        haloRect.SetParent(pointRect, false);
        haloRect.anchorMin = haloRect.anchorMax = haloRect.pivot = new Vector2(.5f, .5f);
        haloRect.anchoredPosition = Vector2.zero;
        haloRect.sizeDelta = new Vector2(38f, 38f);
        Image halo = haloObject.GetComponent<Image>();
        halo.sprite = circle;
        halo.color = new Color(0f, 1f, 1f, .22f);
        halo.preserveAspect = true;
        halo.raycastTarget = false;
        haloRect.SetAsFirstSibling();
        return point;
    }
}
