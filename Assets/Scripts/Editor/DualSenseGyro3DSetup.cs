using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;
using System.IO;

public static class DualSenseGyro3DSetup
{
    private const string ModelPath = "Assets/DualSenseVisual/sony-ps5-dualsense-controller/Models/LowPoly_Joystick8.fbx";
    private const string RenderTexturePath = "Assets/DualSenseVisual/Gyroscope3D.renderTexture";
    private const string TextureFolder = "Assets/DualSenseVisual/sony-ps5-dualsense-controller/textures";
    private const string MaterialFolder = "Assets/DualSenseVisual/Gyroscope3DMaterials";
    private const string PreviewRootName = "DualSense Gyroscope 3D";

    [InitializeOnLoadMethod]
    private static void OptimizeSharpnessAfterReload()
    {
        EditorApplication.delayCall += () =>
        {
            const string sessionKey = "DualSense.ModelSharpness.SourceModel.v1";
            if (SessionState.GetBool(sessionKey, false)) return;
            SessionState.SetBool(sessionKey, true);
            OptimizeModelSharpness();
        };
    }

    [InitializeOnLoadMethod]
    private static void RestoreTransparentBackgroundAfterReload()
    {
        EditorApplication.delayCall += () =>
        {
            const string sessionKey = "DualSense.GyroVisual.TransparentBackground.v1";
            if (SessionState.GetBool(sessionKey, false)) return;
            SessionState.SetBool(sessionKey, true);
            RestoreTransparentBackground();
        };
    }

    [MenuItem("Tools/DualSense/Rétablir le fond transparent du gyroscope")]
    public static void RestoreTransparentBackground()
    {
        GameObject cameraObject = FindInScene("Camera gyroscope 3D");
        if (cameraObject == null) return;

        Camera previewCamera = cameraObject.GetComponent<Camera>();
        if (previewCamera == null) return;

        UniversalAdditionalCameraData cameraData = cameraObject.GetComponent<UniversalAdditionalCameraData>();
        if (cameraData != null)
        {
            cameraData.renderPostProcessing = false;
            cameraData.antialiasing = AntialiasingMode.None;
            cameraData.volumeLayerMask = 0;
            EditorUtility.SetDirty(cameraData);
        }

        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        previewCamera.allowHDR = false;
        previewCamera.allowMSAA = true;

        EditorUtility.SetDirty(previewCamera);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        SceneView.RepaintAll();
    }

    [MenuItem("Tools/DualSense/Optimiser la netteté du modèle 3D")]
    public static void OptimizeModelSharpness()
    {
        GameObject model = FindInScene("DualSense 3D");
        if (model == null)
        {
            GameObject pivot = FindInScene("Pivot gyroscope");
            if (pivot != null && pivot.transform.childCount > 0)
                model = pivot.transform.GetChild(0).gameObject;
        }

        string activeModelPath = ModelPath;
        if (model != null)
        {
            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(model) as GameObject;
            string sourcePath = AssetDatabase.GetAssetPath(source);
            if (!string.IsNullOrEmpty(sourcePath)) activeModelPath = sourcePath;
        }

        ModelImporter modelImporter = AssetImporter.GetAtPath(activeModelPath) as ModelImporter;
        if (modelImporter != null)
        {
            modelImporter.meshCompression = ModelImporterMeshCompression.Off;
            modelImporter.importNormals = ModelImporterNormals.Calculate;
            modelImporter.normalSmoothingAngle = 80f;
            modelImporter.importTangents = ModelImporterTangents.CalculateMikk;
            modelImporter.SaveAndReimport();
        }

        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TextureFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter textureImporter = AssetImporter.GetAtPath(path) as TextureImporter;
            if (textureImporter == null) continue;

            bool isNormalMap = path.IndexOf("_Normal.", System.StringComparison.OrdinalIgnoreCase) >= 0;
            textureImporter.textureType = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            textureImporter.sRGBTexture = !isNormalMap;
            textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
            textureImporter.maxTextureSize = 2048;
            textureImporter.mipmapEnabled = true;
            textureImporter.filterMode = FilterMode.Trilinear;
            textureImporter.anisoLevel = 4;
            textureImporter.SaveAndReimport();
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Netteté du modèle DualSense optimisée sans modifier son orientation ni l'interface.");
    }

    [MenuItem("Tools/DualSense/Installer le visuel gyroscope 3D")]
    public static void Install()
    {
        GameObject gyroCard = FindInScene("Gyroscope 2D");
        GameObject motionSensors = FindInScene("Motion Sensors");
        if (gyroCard == null || motionSensors == null)
        {
            Debug.LogError("Carte Gyroscope 2D ou conteneur Motion Sensors introuvable.");
            return;
        }

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (modelAsset == null)
        {
            Debug.LogError("Modèle DualSense introuvable : " + ModelPath);
            return;
        }

        RenderTexture renderTexture = GetOrCreateRenderTexture();

        GameObject oldPreview = FindInScene(PreviewRootName);
        if (oldPreview != null) Undo.DestroyObjectImmediate(oldPreview);

        GameObject previewRoot = new GameObject(PreviewRootName);
        Undo.RegisterCreatedObjectUndo(previewRoot, "Installer le visuel gyroscope 3D");
        previewRoot.transform.position = new Vector3(0f, -10000f, 0f);

        GameObject pivotObject = new GameObject("Pivot gyroscope");
        pivotObject.transform.SetParent(previewRoot.transform, false);

        GameObject instance = PrefabUtility.InstantiatePrefab(modelAsset, SceneManager.GetActiveScene()) as GameObject;
        if (instance == null)
        {
            Undo.DestroyObjectImmediate(previewRoot);
            Debug.LogError("Impossible d'instancier le modèle DualSense.");
            return;
        }
        instance.name = "DualSense 3D";
        instance.transform.SetParent(pivotObject.transform, false);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
        ApplyModelMaterials(instance);

        Bounds bounds = CalculateBounds(instance);
        instance.transform.position -= bounds.center - pivotObject.transform.position;
        bounds = CalculateBounds(instance);

        GameObject cameraObject = new GameObject("Camera gyroscope 3D", typeof(Camera));
        cameraObject.transform.SetParent(previewRoot.transform, false);
        Camera previewCamera = cameraObject.GetComponent<Camera>();
        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        previewCamera.orthographic = false;
        previewCamera.fieldOfView = 28f;
        previewCamera.nearClipPlane = 0.01f;
        previewCamera.farClipPlane = 100f;
        previewCamera.depth = -50f;
        previewCamera.allowHDR = false;
        previewCamera.allowMSAA = true;
        previewCamera.targetTexture = renderTexture;

        float aspect = renderTexture.width / (float)renderTexture.height;
        float verticalHalfAngle = previewCamera.fieldOfView * .5f * Mathf.Deg2Rad;
        float horizontalHalfAngle = Mathf.Atan(Mathf.Tan(verticalHalfAngle) * aspect);
        float boundsRadius = Mathf.Max(bounds.extents.magnitude, .001f);
        float limitingHalfAngle = Mathf.Min(verticalHalfAngle, horizontalHalfAngle);
        float cameraDistance = boundsRadius / Mathf.Sin(limitingHalfAngle) * .65f;
        // Caméra fixe dans le monde : Y reste la verticale réelle.
        // Une manette posée à plat apparaît donc couchée en perspective,
        // au lieu d'être artificiellement maintenue en vue de dessus.
        Vector3 cameraDirection = new Vector3(0f, 1.2f, -1f).normalized;
        cameraObject.transform.localPosition = cameraDirection * cameraDistance;
        cameraObject.transform.rotation = Quaternion.LookRotation(
            pivotObject.transform.position - cameraObject.transform.position,
            Vector3.up);
        previewCamera.nearClipPlane = Mathf.Max(.0001f, cameraDistance - boundsRadius * 1.5f);
        previewCamera.farClipPlane = Mathf.Max(1f, cameraDistance + boundsRadius * 3f);

        AddLight(previewRoot.transform, "Éclairage principal", new Vector3(-25f, 30f, 0f), .9f);
        AddLight(previewRoot.transform, "Éclairage secondaire", new Vector3(35f, -20f, 0f), .35f);

        Transform oldFace = gyroCard.transform.Find("Vue face");
        if (oldFace == null)
        {
            Debug.LogError("Objet Vue face introuvable dans la carte du gyroscope.");
            Undo.DestroyObjectImmediate(previewRoot);
            return;
        }

        Image oldImage = oldFace.GetComponent<Image>();
        if (oldImage != null) Undo.DestroyObjectImmediate(oldImage);
        RawImage rawImage = oldFace.GetComponent<RawImage>();
        if (rawImage == null) rawImage = Undo.AddComponent<RawImage>(oldFace.gameObject);
        rawImage.texture = renderTexture;
        rawImage.color = Color.white;
        rawImage.raycastTarget = false;

        DualSenseMotionController controller = motionSensors.GetComponent<DualSenseMotionController>();
        SerializedObject serializedController = new SerializedObject(controller);
        serializedController.FindProperty("gyroscopeModel3D").objectReferenceValue = pivotObject.transform;
        serializedController.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(rawImage);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = gyroCard;
        Debug.Log("Visuel 3D du gyroscope installé sans modifier la position ni la taille de la carte.");
    }

    private static RenderTexture GetOrCreateRenderTexture()
    {
        RenderTexture renderTexture = AssetDatabase.LoadAssetAtPath<RenderTexture>(RenderTexturePath);
        if (renderTexture == null)
        {
            renderTexture = new RenderTexture(2048, 1024, 24, RenderTextureFormat.ARGB32)
            {
                name = "Gyroscope3D"
            };
            AssetDatabase.CreateAsset(renderTexture, RenderTexturePath);
        }

        renderTexture.Release();
        renderTexture.width = 2048;
        renderTexture.height = 1024;
        renderTexture.antiAliasing = 4;
        renderTexture.filterMode = FilterMode.Trilinear;
        renderTexture.wrapMode = TextureWrapMode.Clamp;
        renderTexture.useMipMap = true;
        renderTexture.autoGenerateMips = true;
        EditorUtility.SetDirty(renderTexture);
        return renderTexture;
    }

    private static Bounds CalculateBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = new Bounds(root.transform.position, Vector3.one);
        if (renderers.Length == 0) return bounds;
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void ApplyModelMaterials(GameObject model)
    {
        EnsureFolder(MaterialFolder);
        Dictionary<string, Texture2D> baseColors = FindTextures("_BaseColor");
        Dictionary<string, Texture2D> normalMaps = FindTextures("_Normal");
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Material[] sourceMaterials = renderer.sharedMaterials;
            Material[] targetMaterials = new Material[sourceMaterials.Length];
            for (int i = 0; i < sourceMaterials.Length; i++)
            {
                string sourceName = sourceMaterials[i] != null ? sourceMaterials[i].name : "Default_Material";
                string key = NormalizeMaterialName(sourceName);
                string safeName = string.IsNullOrEmpty(key) ? "default" : key;
                string materialPath = MaterialFolder + "/" + safeName + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    material = new Material(shader) { name = safeName };
                    AssetDatabase.CreateAsset(material, materialPath);
                }

                Texture2D baseColor = FindClosestTexture(baseColors, key);
                if (baseColor != null)
                {
                    if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", baseColor);
                    if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", baseColor);
                }
                Texture2D normalMap = FindClosestTexture(normalMaps, key);
                if (normalMap != null && material.HasProperty("_BumpMap"))
                {
                    material.SetTexture("_BumpMap", normalMap);
                    material.SetFloat("_BumpScale", .7f);
                    material.EnableKeyword("_NORMALMAP");
                }
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
                if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
                if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", .08f);
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .48f);
                EditorUtility.SetDirty(material);
                targetMaterials[i] = material;
            }
            renderer.sharedMaterials = targetMaterials;
        }
    }

    private static Dictionary<string, Texture2D> FindTextures(string suffix)
    {
        Dictionary<string, Texture2D> result = new Dictionary<string, Texture2D>();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TextureFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string stem = Path.GetFileNameWithoutExtension(path);
            if (!stem.EndsWith(suffix, System.StringComparison.OrdinalIgnoreCase)) continue;
            stem = stem.Substring(0, stem.Length - suffix.Length);
            result[NormalizeMaterialName(stem)] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        return result;
    }

    private static Texture2D FindClosestTexture(Dictionary<string, Texture2D> textures, string materialKey)
    {
        if (textures.TryGetValue(materialKey, out Texture2D exact)) return exact;
        foreach (KeyValuePair<string, Texture2D> item in textures)
            if (item.Key.Contains(materialKey) || materialKey.Contains(item.Key)) return item.Value;
        return null;
    }

    private static string NormalizeMaterialName(string value)
    {
        value = value.ToLowerInvariant().Replace("lowpoly_joystick8_", "").Replace("lowpolyjoystick8", "");
        System.Text.StringBuilder result = new System.Text.StringBuilder();
        foreach (char character in value)
            if (char.IsLetterOrDigit(character)) result.Append(character);
        return result.ToString();
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        string name = Path.GetFileName(folder);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static void AddLight(Transform parent, string name, Vector3 eulerAngles, float intensity)
    {
        GameObject lightObject = new GameObject(name, typeof(Light));
        lightObject.transform.SetParent(parent, false);
        lightObject.transform.localRotation = Quaternion.Euler(eulerAngles);
        Light light = lightObject.GetComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(.9f, .95f, 1f, 1f);
        light.intensity = intensity;
    }

    private static GameObject FindInScene(string objectName)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform item in all)
                if (item.name == objectName) return item.gameObject;
        }
        return null;
    }
}
