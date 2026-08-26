using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DualSenseTriggerValueSetup
{
    [InitializeOnLoadMethod]
    private static void BuildAfterReload()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            DualSenseVisualController controller = Object.FindFirstObjectByType<DualSenseVisualController>();
            if (controller == null) return;

            SerializedObject serializedController = new SerializedObject(controller);
            Image l2 = serializedController.FindProperty("l2").objectReferenceValue as Image;
            Image r2 = serializedController.FindProperty("r2").objectReferenceValue as Image;
            if (l2 == null || r2 == null) return;

            if (l2.transform.Find("Valeur L2") == null || r2.transform.Find("Valeur R2") == null ||
                serializedController.FindProperty("l2ValueText").objectReferenceValue == null ||
                serializedController.FindProperty("r2ValueText").objectReferenceValue == null)
                Build();
        };
    }

    [MenuItem("Tools/DualSense/Ajouter les valeurs L2 et R2")]
    public static void Build()
    {
        DualSenseVisualController controller = Object.FindFirstObjectByType<DualSenseVisualController>();
        if (controller == null) return;

        SerializedObject serializedController = new SerializedObject(controller);
        Image l2 = serializedController.FindProperty("l2").objectReferenceValue as Image;
        Image r2 = serializedController.FindProperty("r2").objectReferenceValue as Image;
        if (l2 == null || r2 == null) return;

        Text l2Value = GetOrCreateValue(l2.rectTransform, "Valeur L2");
        Text r2Value = GetOrCreateValue(r2.rectTransform, "Valeur R2");

        serializedController.FindProperty("l2ValueText").objectReferenceValue = l2Value;
        serializedController.FindProperty("r2ValueText").objectReferenceValue = r2Value;
        serializedController.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        SceneView.RepaintAll();
    }

    private static Text GetOrCreateValue(RectTransform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null) return existing.GetComponent<Text>();

        GameObject valueObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        Undo.RegisterCreatedObjectUndo(valueObject, "Ajouter la valeur de gâchette");

        RectTransform rect = valueObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;

        Text text = valueObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 18;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0f, 1f, 1f, 1f);
        text.raycastTarget = false;
        text.text = "0.00";
        return text;
    }
}
