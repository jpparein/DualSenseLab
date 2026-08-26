using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DualSenseAccelerometerVisualSetup
{
    [InitializeOnLoadMethod]
    private static void BuildAfterReload()
    {
        EditorApplication.delayCall += () =>
        {
            const string sessionKey = "DualSense.AccelerometerVisual.v2";
            if (SessionState.GetBool(sessionKey, false)) return;
            SessionState.SetBool(sessionKey, true);
            Build();
        };
    }

    [MenuItem("Tools/DualSense/Installer le visuel accéléromètre")]
    public static void Build()
    {
        GameObject gyroObject = Find("Gyroscope 2D");
        GameObject accelerometerObject = Find("Accelerometre");
        GameObject sensorsObject = Find("Motion Sensors");
        if (gyroObject == null || accelerometerObject == null || sensorsObject == null) return;

        RectTransform gyro = gyroObject.GetComponent<RectTransform>();
        RectTransform card = accelerometerObject.GetComponent<RectTransform>();
        DualSenseMotionController controller = sensorsObject.GetComponent<DualSenseMotionController>();
        if (gyro == null || card == null || controller == null) return;

        Undo.RecordObject(card, "Adapter le visuel accéléromètre");
        card.sizeDelta = gyro.sizeDelta;

        Text valueText = GetReferencedText(controller, "accelerometerText");
        Text heading = FindHeading(card, valueText);
        if (heading != null)
        {
            heading.text = "ACCÉLÉROMÈTRE · FORCE G";
            heading.fontSize = 16;
            heading.fontStyle = FontStyle.Bold;
            SetupRect(heading.rectTransform, new Vector2(0f, 96f), new Vector2(305f, 24f));
        }

        Text planeLabel = GetOrCreateText(card, "Repère inclinaison");
        SetupText(planeLabel, "INCLINAISON X / Z", new Vector2(-38f, 76f), new Vector2(160f, 18f), 10, new Color(.7f, .78f, .92f, 1f));

        RectTransform dial = GetOrCreateRect(card, "Niveau à bulle", typeof(CanvasRenderer), typeof(Image));
        SetupRect(dial, new Vector2(-38f, 5f), new Vector2(136f, 136f));
        Sprite circleSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        Image dialImage = dial.GetComponent<Image>();
        dialImage.sprite = circleSprite;
        dialImage.color = new Color(.55f, .75f, 1f, .9f);
        dialImage.preserveAspect = true;
        dialImage.raycastTarget = false;

        RectTransform dialSurface = GetOrCreateRect(dial, "Surface du cadran", typeof(CanvasRenderer), typeof(Image));
        SetupRect(dialSurface, Vector2.zero, new Vector2(130f, 130f));
        Image dialSurfaceImage = dialSurface.GetComponent<Image>();
        dialSurfaceImage.sprite = circleSprite;
        dialSurfaceImage.color = new Color(.025f, .04f, .065f, 1f);
        dialSurfaceImage.preserveAspect = true;
        dialSurfaceImage.raycastTarget = false;
        dialSurface.SetAsFirstSibling();

        RectTransform horizontalAxis = GetOrCreateRect(dial, "Axe horizontal", typeof(CanvasRenderer), typeof(Image));
        SetupRect(horizontalAxis, Vector2.zero, new Vector2(122f, 2f));
        horizontalAxis.GetComponent<Image>().color = new Color(.65f, .78f, .95f, .65f);
        horizontalAxis.GetComponent<Image>().raycastTarget = false;
        horizontalAxis.SetSiblingIndex(1);

        RectTransform verticalAxis = GetOrCreateRect(dial, "Axe vertical", typeof(CanvasRenderer), typeof(Image));
        SetupRect(verticalAxis, Vector2.zero, new Vector2(2f, 122f));
        verticalAxis.GetComponent<Image>().color = new Color(.65f, .78f, .95f, .65f);
        verticalAxis.GetComponent<Image>().raycastTarget = false;
        verticalAxis.SetSiblingIndex(2);

        RectTransform neutralZone = GetOrCreateRect(dial, "Zone neutre", typeof(CanvasRenderer), typeof(Image));
        SetupRect(neutralZone, Vector2.zero, new Vector2(32f, 32f));
        Image neutralImage = neutralZone.GetComponent<Image>();
        neutralImage.sprite = circleSprite;
        neutralImage.color = new Color(0f, 1f, 1f, .55f);
        neutralImage.preserveAspect = true;
        neutralImage.raycastTarget = false;

        RectTransform neutralCenter = GetOrCreateRect(neutralZone, "Centre neutre", typeof(CanvasRenderer), typeof(Image));
        SetupRect(neutralCenter, Vector2.zero, new Vector2(27f, 27f));
        Image neutralCenterImage = neutralCenter.GetComponent<Image>();
        neutralCenterImage.sprite = circleSprite;
        neutralCenterImage.color = new Color(.025f, .04f, .065f, 1f);
        neutralCenterImage.preserveAspect = true;
        neutralCenterImage.raycastTarget = false;

        RectTransform bubble = GetOrCreateRect(dial, "Bille", typeof(CanvasRenderer), typeof(Image));
        SetupRect(bubble, Vector2.zero, new Vector2(18f, 18f));
        Image bubbleImage = bubble.GetComponent<Image>();
        bubbleImage.sprite = circleSprite;
        bubbleImage.color = Color.cyan;
        bubbleImage.preserveAspect = true;
        bubbleImage.raycastTarget = false;
        bubble.SetAsLastSibling();

        RectTransform pulse = GetOrCreateRect(bubble, "Impulsion", typeof(CanvasRenderer), typeof(Image));
        SetupRect(pulse, Vector2.zero, new Vector2(32f, 32f));
        Image pulseImage = pulse.GetComponent<Image>();
        pulseImage.sprite = circleSprite;
        pulseImage.color = new Color(0f, 1f, 1f, .18f);
        pulseImage.preserveAspect = true;
        pulseImage.raycastTarget = false;

        Text forceLabel = GetOrCreateText(card, "Titre force G");
        SetupText(forceLabel, "FORCE G", new Vector2(77f, 76f), new Vector2(80f, 18f), 10, new Color(.7f, .78f, .92f, 1f));

        RectTransform track = GetOrCreateRect(card, "Jauge force G", typeof(CanvasRenderer), typeof(Image));
        SetupRect(track, new Vector2(77f, 5f), new Vector2(24f, 132f));
        Image trackImage = track.GetComponent<Image>();
        trackImage.color = new Color(.025f, .04f, .065f, 1f);
        trackImage.raycastTarget = false;

        RectTransform fill = GetOrCreateRect(track, "Remplissage force G", typeof(CanvasRenderer), typeof(Image));
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(1f, .5f);
        fill.pivot = new Vector2(.5f, 0f);
        fill.anchoredPosition = Vector2.zero;
        fill.sizeDelta = Vector2.zero;
        Image fillImage = fill.GetComponent<Image>();
        fillImage.color = Color.cyan;
        fillImage.raycastTarget = false;

        RectTransform oneG = GetOrCreateRect(track, "Repère 1 G", typeof(CanvasRenderer), typeof(Image));
        oneG.anchorMin = new Vector2(0f, .5f);
        oneG.anchorMax = new Vector2(1f, .5f);
        oneG.pivot = new Vector2(.5f, .5f);
        oneG.anchoredPosition = Vector2.zero;
        oneG.sizeDelta = new Vector2(8f, 2f);
        Image oneGImage = oneG.GetComponent<Image>();
        oneGImage.color = Color.white;
        oneGImage.raycastTarget = false;

        SetupText(GetOrCreateText(card, "Valeur 2 G"), "2", new Vector2(101f, 69f), new Vector2(22f, 15f), 9, Color.white);
        SetupText(GetOrCreateText(card, "Valeur 1 G"), "1", new Vector2(101f, 5f), new Vector2(22f, 15f), 9, Color.white);
        SetupText(GetOrCreateText(card, "Valeur 0 G"), "0", new Vector2(101f, -59f), new Vector2(22f, 15f), 9, Color.white);

        if (valueText != null)
        {
            valueText.fontSize = 11;
            SetupRect(valueText.rectTransform, new Vector2(0f, -91f), new Vector2(310f, 24f));
        }

        SerializedObject serializedController = new SerializedObject(controller);
        serializedController.FindProperty("accelerometerDot").objectReferenceValue = bubble;
        serializedController.FindProperty("accelerometerPulse").objectReferenceValue = pulse;
        serializedController.FindProperty("accelerometerGFill").objectReferenceValue = fillImage;
        serializedController.FindProperty("dotDistance").floatValue = 50f;
        serializedController.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(accelerometerObject);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        SceneView.RepaintAll();
    }

    private static Text GetReferencedText(DualSenseMotionController controller, string propertyName)
    {
        SerializedObject serializedController = new SerializedObject(controller);
        return serializedController.FindProperty(propertyName).objectReferenceValue as Text;
    }

    private static Text FindHeading(RectTransform card, Text valueText)
    {
        Text result = null;
        float highestY = float.MinValue;
        foreach (Text text in card.GetComponentsInChildren<Text>(true))
        {
            if (text == valueText || text.transform.parent != card) continue;
            float y = text.rectTransform.anchoredPosition.y;
            if (y > highestY)
            {
                highestY = y;
                result = text;
            }
        }
        return result;
    }

    private static RectTransform GetOrCreateRect(RectTransform parent, string name, params System.Type[] components)
    {
        Transform existing = parent.Find(name);
        if (existing != null) return existing.GetComponent<RectTransform>();

        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        foreach (System.Type component in components) gameObject.AddComponent(component);
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static Text GetOrCreateText(RectTransform parent, string name)
    {
        RectTransform rect = GetOrCreateRect(parent, name, typeof(CanvasRenderer), typeof(Text));
        Text text = rect.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        return text;
    }

    private static void SetupText(Text text, string value, Vector2 position, Vector2 size, int fontSize, Color color)
    {
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        SetupRect(text.rectTransform, position, size);
    }

    private static void SetupRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
    }

    private static GameObject Find(string name)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                if (item.name == name) return item.gameObject;
            }
        }
        return null;
    }
}
