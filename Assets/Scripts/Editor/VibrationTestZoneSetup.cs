using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class VibrationTestZoneSetup
{
    static VibrationTestZoneSetup()
    {
        EditorApplication.update += Configure;
    }

    private static void Configure()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || scene.name != "SCENE DE JEU")
            return;

        GameObject zone = GameObject.Find("VibrationZone");
        if (zone == null)
            return;

        MeshCollider meshCollider = zone.GetComponent<MeshCollider>();
        if (meshCollider != null)
            Undo.DestroyObjectImmediate(meshCollider);

        BoxCollider collider = zone.GetComponent<BoxCollider>() ?? Undo.AddComponent<BoxCollider>(zone);
        collider.isTrigger = true;
        collider.center = Vector3.zero;
        collider.size = new Vector3(1f, 1f, 0.12f);

        Rigidbody body = zone.GetComponent<Rigidbody>() ?? Undo.AddComponent<Rigidbody>(zone);
        body.isKinematic = true;
        body.useGravity = false;

        if (zone.GetComponent<VibrationTestZone>() == null)
            Undo.AddComponent<VibrationTestZone>(zone);

        EditorUtility.SetDirty(zone);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorApplication.update -= Configure;
    }
}
