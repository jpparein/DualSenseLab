#if UNITY_EDITOR
using HidSharp.Utility;
using UnityEditor;

[InitializeOnLoad]
internal static class HidSharpEditorLifecycle
{
    static HidSharpEditorLifecycle()
    {
        AssemblyReloadEvents.beforeAssemblyReload -= Shutdown;
        AssemblyReloadEvents.beforeAssemblyReload += Shutdown;
        EditorApplication.quitting -= Shutdown;
        EditorApplication.quitting += Shutdown;
    }

    private static void Shutdown()
    {
        try
        {
            HidSharpLibrary.ManualShutdown();
        }
        catch
        {
            // Unity doit toujours pouvoir terminer son rechargement de domaine.
        }
    }
}
#endif
