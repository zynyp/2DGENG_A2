#if UNITY_EDITOR

using UnityEditor;
using UnityEditor.Compilation;

[InitializeOnLoad]
public static class EditModeReloadSkip
{
    private static bool needsReload;

    static EditModeReloadSkip()
    {
        CompilationPipeline.compilationStarted += OnCompilationStarted;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

        needsReload = true;
    }

    private static void OnCompilationStarted(object _)
    {
        EditorApplication.LockReloadAssemblies();
        needsReload = true;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingEditMode) return;

        if (!needsReload) return;
        needsReload = false;
        
        EditorApplication.UnlockReloadAssemblies();
        AssetDatabase.Refresh();
    }

    [MenuItem("Tools/EditModeReloadSkip/Force Reload")]
    private static void ForceReload()
    {
        needsReload = false;

        EditorApplication.UnlockReloadAssemblies();

        AssetDatabase.Refresh();
        CompilationPipeline.RequestScriptCompilation();
    }
}

#endif
