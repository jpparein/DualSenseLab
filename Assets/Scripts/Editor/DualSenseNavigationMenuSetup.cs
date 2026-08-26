using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DualSenseNavigationMenuSetup
{
    private const string MainSceneName = "DualSenseTester";
    private const int SetupVersion = 3;

    [InitializeOnLoadMethod]
    private static void ConvertirMenuExistantAprèsCompilation()
    {
        EditorApplication.delayCall += EssayerConversionAutomatique;
        EditorApplication.update -= EssayerConversionAutomatique;
        EditorApplication.update += EssayerConversionAutomatique;
        EditorApplication.playModeStateChanged -= AprèsChangementPlayMode;
        EditorApplication.playModeStateChanged += AprèsChangementPlayMode;
    }

    private static void AprèsChangementPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
            EditorApplication.delayCall += EssayerConversionAutomatique;
    }

    private static void EssayerConversionAutomatique()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().name != MainSceneName) return;

        DualSenseNavigationMenu menu = Object.FindFirstObjectByType<DualSenseNavigationMenu>(FindObjectsInactive.Include);
        if (menu == null) return;

        SerializedObject serializedMenu = new SerializedObject(menu);
        SerializedProperty version = serializedMenu.FindProperty("editorSetupVersion");
        if (version != null && version.intValue >= SetupVersion)
        {
            EditorApplication.update -= EssayerConversionAutomatique;
            return;
        }

        ConvertirEtHarmoniser(menu, true);
        EditorApplication.update -= EssayerConversionAutomatique;
    }

    [MenuItem("Tools/DualSense/Configurer le menu hamburger existant")]
    public static void ConfigurerMenuExistant()
    {
        DualSenseNavigationMenu menu = Object.FindFirstObjectByType<DualSenseNavigationMenu>(FindObjectsInactive.Include);
        if (menu == null)
        {
            Debug.Log("Aucun menu hamburger existant dans la scène active.");
            return;
        }

        ConvertirEtHarmoniser(menu, false);
        Selection.activeGameObject = menu.gameObject;
    }

    private static void ConvertirEtHarmoniser(DualSenseNavigationMenu menu, bool seulementSiVide)
    {
        SerializedObject serializedMenu = new SerializedObject(menu);
        SerializedProperty entries = serializedMenu.FindProperty("entries");
        if (entries == null || (seulementSiVide && entries.arraySize != 0)) return;

        Button calibration = LireBouton(serializedMenu, "calibrationButton");
        Button jeu = LireBouton(serializedMenu, "testGameButton");
        Button don = LireBouton(serializedMenu, "donationButton");
        Button aPropos = LireBouton(serializedMenu, "aboutButton");
        Button quitter = LireBouton(serializedMenu, "quitButton");

        if (entries.arraySize == 0)
        {
            AjouterEntrée(entries, "CALIBRATION", calibration,
                DualSenseNavigationMenu.NavigationAction.ChargerScene,
                "Calibration", "Assets/Scenes/Calibration.unity");
            AjouterEntrée(entries, "CENTRE DE TEST", jeu,
                DualSenseNavigationMenu.NavigationAction.ChargerScene,
                "SCENE DE JEU", "Assets/Scenes/SCENE DE JEU.unity");
            AjouterEntrée(entries, "SOUTENIR LE PROJET", don,
                DualSenseNavigationMenu.NavigationAction.ChargerScene, string.Empty, null);
            AjouterEntrée(entries, "À PROPOS", aPropos,
                DualSenseNavigationMenu.NavigationAction.ChargerScene, string.Empty, null);
            AjouterEntrée(entries, "QUITTER L'APPLICATION", quitter,
                DualSenseNavigationMenu.NavigationAction.QuitterApplication, string.Empty, null);
        }

        CorrigerAncienneMigration(entries, serializedMenu.FindProperty("editorSetupVersion")?.intValue ?? 0);

        serializedMenu.ApplyModifiedPropertiesWithoutUndo();

        EffacerÉvénementPersistant(calibration);
        EffacerÉvénementPersistant(jeu);
        EffacerÉvénementPersistant(don);
        EffacerÉvénementPersistant(aPropos);
        EffacerÉvénementPersistant(quitter);
        HarmoniserCouleurs(menu);

        serializedMenu.Update();
        SerializedProperty version = serializedMenu.FindProperty("editorSetupVersion");
        if (version != null) version.intValue = SetupVersion;
        serializedMenu.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(menu);
        EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        EditorSceneManager.SaveScene(menu.gameObject.scene);
        SceneView.RepaintAll();
    }

    private static Button LireBouton(SerializedObject serializedMenu, string propriété)
    {
        return serializedMenu.FindProperty(propriété)?.objectReferenceValue as Button;
    }

    private static void AjouterEntrée(
        SerializedProperty entries,
        string label,
        Button button,
        DualSenseNavigationMenu.NavigationAction action,
        string sceneName,
        string scenePath)
    {
        int index = entries.arraySize;
        entries.InsertArrayElementAtIndex(index);
        SerializedProperty entry = entries.GetArrayElementAtIndex(index);
        entry.FindPropertyRelative("label").stringValue = label;
        entry.FindPropertyRelative("button").objectReferenceValue = button;
        entry.FindPropertyRelative("action").enumValueIndex = (int)action;
        entry.FindPropertyRelative("sceneName").stringValue = sceneName;
        entry.FindPropertyRelative("webAddress").stringValue = string.Empty;

        SerializedProperty sceneAsset = entry.FindPropertyRelative("sceneAsset");
        if (sceneAsset != null)
            sceneAsset.objectReferenceValue = string.IsNullOrWhiteSpace(scenePath)
                ? null
                : AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
    }

    private static void CorrigerAncienneMigration(SerializedProperty entries, int version)
    {
        if (version >= 2 || entries.arraySize < 4) return;
        for (int i = 2; i < entries.arraySize; i++)
        {
            SerializedProperty entry = entries.GetArrayElementAtIndex(i);
            SerializedProperty sceneAsset = entry.FindPropertyRelative("sceneAsset");
            SerializedProperty sceneName = entry.FindPropertyRelative("sceneName");
            if (sceneAsset.objectReferenceValue is SceneAsset asset && asset.name == "SCENE DE JEU")
            {
                sceneAsset.objectReferenceValue = null;
                sceneName.stringValue = string.Empty;
            }
        }
    }

    private static void EffacerÉvénementPersistant(Button button)
    {
        if (button == null) return;
        Undo.RecordObject(button, "Nettoyer navigation du bouton");
        button.onClick = new Button.ButtonClickedEvent();
        EditorUtility.SetDirty(button);
    }

    private static void HarmoniserCouleurs(DualSenseNavigationMenu menu)
    {
        Color contour = new Color(.05f, .88f, .95f, 1f);
        Color fond = new Color(.025f, .04f, .065f, 1f);
        Color fondBouton = new Color(.035f, .11f, .145f, 1f);
        Color survol = new Color(.45f, .95f, 1f, 1f);
        Color pression = new Color(.12f, .72f, .82f, 1f);

        SerializedObject serializedMenu = new SerializedObject(menu);
        Button hamburger = serializedMenu.FindProperty("hamburgerButton")?.objectReferenceValue as Button;
        RectTransform panel = serializedMenu.FindProperty("menuPanel")?.objectReferenceValue as RectTransform;

        if (hamburger != null)
        {
            ModifierImage(hamburger.GetComponent<Image>(), contour);
            ModifierCouleursBouton(hamburger, survol, pression);
            Transform hamburgerFond = hamburger.transform.Find("Fond");
            if (hamburgerFond != null) ModifierImage(hamburgerFond.GetComponent<Image>(), fond);
        }

        if (panel != null)
        {
            Color contourTransparent = contour;
            contourTransparent.a = .8f;
            ModifierImage(panel.GetComponent<Image>(), contourTransparent);

            Transform panneauFond = panel.Find("Fond du panneau");
            if (panneauFond != null)
            {
                Color fondOpaque = fond;
                fondOpaque.a = .985f;
                ModifierImage(panneauFond.GetComponent<Image>(), fondOpaque);
                Transform séparateur = panneauFond.Find("Séparateur");
                if (séparateur != null)
                {
                    Color séparation = contour;
                    séparation.a = .65f;
                    ModifierImage(séparateur.GetComponent<Image>(), séparation);
                }
            }
        }

        SerializedProperty entries = serializedMenu.FindProperty("entries");
        for (int i = 0; entries != null && i < entries.arraySize; i++)
        {
            Button button = entries.GetArrayElementAtIndex(i)
                .FindPropertyRelative("button").objectReferenceValue as Button;
            if (button == null) continue;
            ModifierImage(button.GetComponent<Image>(), fondBouton);
            ModifierCouleursBouton(button, survol, pression);

            Transform accent = button.transform.Find("Accent");
            if (accent != null)
            {
                Color couleurAccent = button.name == "Quitter"
                    ? new Color(1f, .32f, .32f, 1f)
                    : contour;
                ModifierImage(accent.GetComponent<Image>(), couleurAccent);
            }
        }
    }

    private static void ModifierImage(Image image, Color color)
    {
        if (image == null) return;
        Undo.RecordObject(image, "Harmoniser les couleurs du menu");
        image.color = color;
        EditorUtility.SetDirty(image);
    }

    private static void ModifierCouleursBouton(Button button, Color survol, Color pression)
    {
        if (button == null) return;
        Undo.RecordObject(button, "Harmoniser les couleurs du menu");
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = survol;
        colors.selectedColor = survol;
        colors.pressedColor = pression;
        colors.fadeDuration = .08f;
        button.colors = colors;
        EditorUtility.SetDirty(button);
    }
}
