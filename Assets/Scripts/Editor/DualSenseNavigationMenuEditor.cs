using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UI;

[CustomEditor(typeof(DualSenseNavigationMenu))]
public sealed class DualSenseNavigationMenuEditor : Editor
{
    private SerializedProperty hamburgerButton;
    private SerializedProperty menuPanel;
    private SerializedProperty menuCanvasGroup;
    private SerializedProperty entries;
    private SerializedProperty transitionSpeed;
    private ReorderableList list;

    private void OnEnable()
    {
        hamburgerButton = serializedObject.FindProperty("hamburgerButton");
        menuPanel = serializedObject.FindProperty("menuPanel");
        menuCanvasGroup = serializedObject.FindProperty("menuCanvasGroup");
        entries = serializedObject.FindProperty("entries");
        transitionSpeed = serializedObject.FindProperty("transitionSpeed");

        list = new ReorderableList(serializedObject, entries, true, true, true, true)
        {
            drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Boutons configurables"),
            drawElementCallback = DrawEntry,
            elementHeightCallback = GetEntryHeight,
            onAddCallback = AddEntry,
            onRemoveCallback = RemoveEntry
        };
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(hamburgerButton);
        EditorGUILayout.PropertyField(menuPanel);
        EditorGUILayout.PropertyField(menuCanvasGroup);
        EditorGUILayout.Space(5f);

        EditorGUI.BeginChangeCheck();
        list.DoLayoutList();
        bool changed = EditorGUI.EndChangeCheck();

        EditorGUILayout.PropertyField(transitionSpeed);
        EditorGUILayout.Space(5f);
        EditorGUILayout.HelpBox(
            "Le + crée un vrai bouton UI. Glisse une scène dans Scène ou saisis son nom. " +
            "Une scène glissée est ajoutée automatiquement au build.",
            MessageType.Info);

        if (GUILayout.Button("Réappliquer les couleurs harmonisées"))
        {
            serializedObject.ApplyModifiedProperties();
            DualSenseNavigationMenuSetup.ConfigurerMenuExistant();
            serializedObject.Update();
        }

        SynchroniserScènes();
        serializedObject.ApplyModifiedProperties();

        if (changed)
        {
            EditorUtility.SetDirty(target);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                ((DualSenseNavigationMenu)target).gameObject.scene);
        }
    }

    private void DrawEntry(Rect rect, int index, bool active, bool focused)
    {
        SerializedProperty entry = entries.GetArrayElementAtIndex(index);
        SerializedProperty label = entry.FindPropertyRelative("label");
        SerializedProperty button = entry.FindPropertyRelative("button");
        SerializedProperty action = entry.FindPropertyRelative("action");

        float line = EditorGUIUtility.singleLineHeight;
        float gap = EditorGUIUtility.standardVerticalSpacing;
        rect.y += 2f;

        EditorGUI.PropertyField(new Rect(rect.x, rect.y, rect.width, line), label,
            new GUIContent("Texte affiché"));
        rect.y += line + gap;
        EditorGUI.PropertyField(new Rect(rect.x, rect.y, rect.width, line), button,
            new GUIContent("Bouton UI"));
        rect.y += line + gap;
        EditorGUI.PropertyField(new Rect(rect.x, rect.y, rect.width, line), action,
            new GUIContent("Action"));
        rect.y += line + gap;

        var selectedAction = (DualSenseNavigationMenu.NavigationAction)action.enumValueIndex;
        if (selectedAction == DualSenseNavigationMenu.NavigationAction.ChargerScene)
        {
            EditorGUI.PropertyField(new Rect(rect.x, rect.y, rect.width, line),
                entry.FindPropertyRelative("sceneAsset"), new GUIContent("Scène (glisser ici)"));
            rect.y += line + gap;
            EditorGUI.PropertyField(new Rect(rect.x, rect.y, rect.width, line),
                entry.FindPropertyRelative("sceneName"), new GUIContent("Ou nom de la scène"));
        }
        else if (selectedAction == DualSenseNavigationMenu.NavigationAction.OuvrirAdresseWeb)
        {
            EditorGUI.PropertyField(new Rect(rect.x, rect.y, rect.width, line),
                entry.FindPropertyRelative("webAddress"), new GUIContent("Adresse web"));
        }
    }

    private float GetEntryHeight(int index)
    {
        SerializedProperty action = entries.GetArrayElementAtIndex(index).FindPropertyRelative("action");
        var selectedAction = (DualSenseNavigationMenu.NavigationAction)action.enumValueIndex;
        int lines = selectedAction == DualSenseNavigationMenu.NavigationAction.ChargerScene ? 5 :
            selectedAction == DualSenseNavigationMenu.NavigationAction.OuvrirAdresseWeb ? 4 : 3;
        return lines * (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing) + 4f;
    }

    private void AddEntry(ReorderableList reorderableList)
    {
        serializedObject.Update();

        Button template = null;
        if (entries.arraySize > 0)
            template = entries.GetArrayElementAtIndex(entries.arraySize - 1)
                .FindPropertyRelative("button").objectReferenceValue as Button;

        Button createdButton = CreateButtonFromTemplate(template);
        int index = entries.arraySize;
        entries.InsertArrayElementAtIndex(index);
        SerializedProperty entry = entries.GetArrayElementAtIndex(index);
        entry.FindPropertyRelative("label").stringValue = "NOUVEAU BOUTON";
        entry.FindPropertyRelative("button").objectReferenceValue = createdButton;
        entry.FindPropertyRelative("action").enumValueIndex =
            (int)DualSenseNavigationMenu.NavigationAction.ChargerScene;
        entry.FindPropertyRelative("sceneName").stringValue = string.Empty;
        entry.FindPropertyRelative("webAddress").stringValue = string.Empty;
        entry.FindPropertyRelative("sceneAsset").objectReferenceValue = null;
        reorderableList.index = index;
        serializedObject.ApplyModifiedProperties();
    }

    private Button CreateButtonFromTemplate(Button template)
    {
        RectTransform parent = menuPanel.objectReferenceValue as RectTransform;
        if (parent == null || template == null) return null;

        GameObject clone = Object.Instantiate(template.gameObject, parent, false);
        clone.name = "Nouveau bouton";
        Undo.RegisterCreatedObjectUndo(clone, "Ajouter un bouton au menu");

        RectTransform cloneRect = clone.GetComponent<RectTransform>();
        RectTransform templateRect = template.GetComponent<RectTransform>();
        cloneRect.anchoredPosition = templateRect.anchoredPosition + new Vector2(0f, -56f);

        Button button = clone.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        Text text = clone.GetComponentInChildren<Text>(true);
        if (text != null) text.text = "NOUVEAU BOUTON";
        return button;
    }

    private void RemoveEntry(ReorderableList reorderableList)
    {
        if (reorderableList.index < 0 || reorderableList.index >= entries.arraySize) return;
        SerializedProperty entry = entries.GetArrayElementAtIndex(reorderableList.index);
        Button button = entry.FindPropertyRelative("button").objectReferenceValue as Button;

        if (!EditorUtility.DisplayDialog(
                "Supprimer le bouton",
                "Supprimer cette entrée et son objet UI de la scène ?",
                "Supprimer", "Annuler")) return;

        entries.DeleteArrayElementAtIndex(reorderableList.index);
        serializedObject.ApplyModifiedProperties();
        if (button != null) Undo.DestroyObjectImmediate(button.gameObject);
    }

    private void SynchroniserScènes()
    {
        for (int i = 0; i < entries.arraySize; i++)
        {
            SerializedProperty entry = entries.GetArrayElementAtIndex(i);
            SerializedProperty action = entry.FindPropertyRelative("action");
            if ((DualSenseNavigationMenu.NavigationAction)action.enumValueIndex !=
                DualSenseNavigationMenu.NavigationAction.ChargerScene)
            {
                SerializedProperty unusedAsset = entry.FindPropertyRelative("sceneAsset");
                SerializedProperty unusedName = entry.FindPropertyRelative("sceneName");
                if (unusedAsset.objectReferenceValue != null) unusedAsset.objectReferenceValue = null;
                if (!string.IsNullOrEmpty(unusedName.stringValue)) unusedName.stringValue = string.Empty;
                continue;
            }

            SerializedProperty sceneAssetProperty = entry.FindPropertyRelative("sceneAsset");
            SerializedProperty sceneNameProperty = entry.FindPropertyRelative("sceneName");
            SceneAsset sceneAsset = sceneAssetProperty.objectReferenceValue as SceneAsset;
            if (sceneAsset != null)
            {
                if (sceneNameProperty.stringValue != sceneAsset.name)
                    sceneNameProperty.stringValue = sceneAsset.name;
                AddSceneToBuild(AssetDatabase.GetAssetPath(sceneAsset));
                continue;
            }

            if (string.IsNullOrWhiteSpace(sceneNameProperty.stringValue)) continue;
            string exactPath = FindExactScenePath(sceneNameProperty.stringValue);
            if (!string.IsNullOrEmpty(exactPath)) AddSceneToBuild(exactPath);
        }
    }

    private static string FindExactScenePath(string sceneName)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Scene"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == sceneName) return path;
        }
        return null;
    }

    private static void AddSceneToBuild(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(scene => scene.path == path)) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
