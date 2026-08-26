using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class BarkingDogPlayerSetup
{
    private const string TargetScene = "Assets/Barking_Dog/3D Free Modular Kit/Test_Map.unity";
    private const string MainGameScene = "Assets/Scenes/SCENE DE JEU.unity";
    private const string PlayerPrefab = "Assets/StarterAssets/ThirdPersonController/Prefabs/PlayerArmature.prefab";
    private const string FollowCameraPrefab = "Assets/StarterAssets/ThirdPersonController/Prefabs/PlayerFollowCamera.prefab";
    private const string MainCameraPrefab = "Assets/StarterAssets/ThirdPersonController/Prefabs/MainCamera.prefab";

    static BarkingDogPlayerSetup()
    {
        EditorApplication.update += TryAutomaticSetup;
    }

    [MenuItem("Tools/DualSenseLab/Installer le robot dans Test Map")]
    public static void SetupFromMenu()
    {
        Setup(EditorSceneManager.GetActiveScene());
    }

    private static void TryAutomaticSetup()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        Scene scene = EditorSceneManager.GetActiveScene();
        if (!IsTargetScene(scene))
            return;

        EditorApplication.update -= TryAutomaticSetup;
        Setup(scene);
    }

    private static void Setup(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded || !IsTargetScene(scene))
            return;

        GameObject existingPlayer = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Select(transform => transform.gameObject)
            .FirstOrDefault(go => go.name == "PlayerArmature");

        bool playerWasCreated = existingPlayer == null;

        GameObject existingMainCamera = FindSceneObject(scene, "MainCamera");
        GameObject existingFollowCamera = FindSceneObject(scene, "PlayerFollowCamera");

        Camera[] oldCameras = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
            .Where(camera => camera.gameObject.scene == scene &&
                             (existingMainCamera == null || camera.gameObject != existingMainCamera))
            .ToArray();

        Vector3 spawnPosition = new Vector3(-3f, 0.08f, 0f);
        Quaternion spawnRotation = Quaternion.identity;
        Camera referenceCamera = oldCameras.FirstOrDefault(camera => camera.CompareTag("MainCamera"))
            ?? oldCameras.FirstOrDefault();

        if (referenceCamera != null)
        {
            spawnPosition.x = referenceCamera.transform.position.x;
            spawnPosition.z = referenceCamera.transform.position.z;
            Vector3 forward = Vector3.ProjectOnPlane(referenceCamera.transform.forward, Vector3.up);
            if (forward.sqrMagnitude > 0.001f)
                spawnRotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
        }

        foreach (Camera oldCamera in oldCameras)
        {
            Undo.RecordObject(oldCamera.gameObject, "Désactiver ancienne caméra");
            oldCamera.gameObject.SetActive(false);
        }

        foreach (MonoBehaviour behaviour in scene.GetRootGameObjects()
                     .SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)))
        {
            if (behaviour == null) continue;
            string typeName = behaviour.GetType().Name;
            if (typeName.IndexOf("MouseLook", StringComparison.OrdinalIgnoreCase) < 0 &&
                typeName.IndexOf("FirstPerson", StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            Undo.RecordObject(behaviour, "Désactiver ancien contrôleur caméra");
            behaviour.enabled = false;
        }

        GameObject player = existingPlayer ?? InstantiatePrefab(PlayerPrefab, scene);
        GameObject mainCamera = existingMainCamera ?? InstantiatePrefab(MainCameraPrefab, scene);
        GameObject followCamera = existingFollowCamera ?? InstantiatePrefab(FollowCameraPrefab, scene);
        if (player == null || mainCamera == null || followCamera == null)
            return;

        player.name = "PlayerArmature";
        if (playerWasCreated)
            player.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        mainCamera.name = "MainCamera";
        followCamera.name = "PlayerFollowCamera";
        mainCamera.tag = "MainCamera";
        mainCamera.SetActive(true);
        followCamera.SetActive(true);
        ConfigureCameraCollision(followCamera);

        foreach (Camera camera in mainCamera.GetComponentsInChildren<Camera>(true))
            camera.enabled = true;

        foreach (MonoBehaviour component in player.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (component == null) continue;
            string typeName = component.GetType().Name;
            if (typeName == "ThirdPersonController" || typeName == "StarterAssetsInputs" || typeName == "PlayerInput")
                component.enabled = true;

            if (typeName != "StarterAssetsInputs") continue;
            SerializedObject serializedInputs = new SerializedObject(component);
            SerializedProperty cursorInput = serializedInputs.FindProperty("cursorInputForLook");
            if (cursorInput != null) cursorInput.boolValue = true;
            serializedInputs.ApplyModifiedPropertiesWithoutUndo();
        }

        Transform target = player.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(transform => transform.CompareTag("CinemachineTarget"))
            ?? player.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(transform => transform.name == "PlayerCameraRoot" ||
                                             transform.name == "CinemachineCameraTarget");

        if (target != null)
        {
            foreach (MonoBehaviour component in followCamera.GetComponents<MonoBehaviour>())
            {
                if (component == null) continue;
                SerializedObject serializedCamera = new SerializedObject(component);
                SerializedProperty follow = serializedCamera.FindProperty("m_Follow");
                SerializedProperty lookAt = serializedCamera.FindProperty("m_LookAt");
                if (follow == null && lookAt == null) continue;
                if (follow != null) follow.objectReferenceValue = target;
                if (lookAt != null) lookAt.objectReferenceValue = null;
                serializedCamera.ApplyModifiedPropertiesWithoutUndo();
            }

            Vector3 cameraPosition = target.position - player.transform.forward * 4f + player.transform.right * 0.2f;
            Quaternion cameraRotation = Quaternion.Euler(0f, player.transform.eulerAngles.y, 0f);
            followCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
            mainCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);

            ThirdPersonCameraSafety safety = mainCamera.GetComponent<ThirdPersonCameraSafety>()
                ?? Undo.AddComponent<ThirdPersonCameraSafety>(mainCamera);
            int obstacleMask = ~0;
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0)
                obstacleMask &= ~(1 << playerLayer);
            safety.Configure(player.transform, target, obstacleMask);
            EditorUtility.SetDirty(safety);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        string savePath = scene.path;
        if (savePath.StartsWith("Temp/", StringComparison.OrdinalIgnoreCase))
            savePath = scene.name == "SCENE DE JEU" ? MainGameScene : TargetScene;
        EditorSceneManager.SaveScene(scene, savePath);
        Selection.activeGameObject = player;
        Debug.Log("Robot Starter Assets et cadrage caméra configurés.", player);
    }

    private static void ConfigureCameraCollision(GameObject followCamera)
    {
        int collisionMask = ~0;
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0)
            collisionMask &= ~(1 << playerLayer);

        RemoveSmartDeoccluder(followCamera);

        foreach (MonoBehaviour component in followCamera.GetComponents<MonoBehaviour>())
        {
            if (component == null) continue;

            SerializedObject serializedCamera = new SerializedObject(component);
            SerializedProperty avoidObstacles = serializedCamera.FindProperty("AvoidObstacles");
            if (avoidObstacles != null)
            {
                SerializedProperty enabled = avoidObstacles.FindPropertyRelative("Enabled");
                SerializedProperty obstacleFilter = avoidObstacles.FindPropertyRelative("CollisionFilter");
                SerializedProperty obstacleIgnoreTag = avoidObstacles.FindPropertyRelative("IgnoreTag");
                SerializedProperty obstacleRadius = avoidObstacles.FindPropertyRelative("CameraRadius");

                if (enabled != null) enabled.boolValue = true;
                if (obstacleFilter != null) obstacleFilter.intValue = collisionMask;
                if (obstacleIgnoreTag != null) obstacleIgnoreTag.stringValue = "Player";
                if (obstacleRadius != null) obstacleRadius.floatValue = 0.15f;

                serializedCamera.ApplyModifiedPropertiesWithoutUndo();
                continue;
            }

            SerializedProperty collisionFilter = serializedCamera.FindProperty("CameraCollisionFilter");
            SerializedProperty cameraRadius = serializedCamera.FindProperty("CameraRadius");
            if (collisionFilter == null || cameraRadius == null) continue;

            collisionFilter.intValue = collisionMask;
            cameraRadius.floatValue = 0.15f;

            SerializedProperty ignoreTag = serializedCamera.FindProperty("IgnoreTag");
            if (ignoreTag != null)
                ignoreTag.stringValue = "Player";

            serializedCamera.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void RemoveSmartDeoccluder(GameObject followCamera)
    {
        Type deoccluderType = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("Unity.Cinemachine.CinemachineDeoccluder"))
            .FirstOrDefault(type => type != null);
        if (deoccluderType == null)
            return;

        Component deoccluder = followCamera.GetComponent(deoccluderType);
        if (deoccluder != null)
            Undo.DestroyObjectImmediate(deoccluder);
    }

    private static bool IsTargetScene(Scene scene)
    {
        if (scene.path == TargetScene || scene.path == MainGameScene ||
            scene.name == "Test_Map" || scene.name == "SCENE DE JEU")
            return true;

        return FindSceneObject(scene, "PlayerArmature") != null &&
               FindSceneObject(scene, "PlayerFollowCamera") != null;
    }

    private static GameObject FindSceneObject(Scene scene, string objectName)
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Select(transform => transform.gameObject)
            .FirstOrDefault(go => go.name == objectName);
    }

    private static GameObject InstantiatePrefab(string path, Scene scene)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogError($"Prefab introuvable : {path}");
            return null;
        }

        GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (instance != null)
            Undo.RegisterCreatedObjectUndo(instance, "Installer le robot Starter Assets");
        return instance;
    }
}
