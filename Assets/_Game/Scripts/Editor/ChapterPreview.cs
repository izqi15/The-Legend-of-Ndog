#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;

// A preview runs from the active prototype scene. Never open/replace a working scene.
[InitializeOnLoad]
public static class ChapterPreview
{
    private const string Key = "Ndog.Preview.Directory";
    static ChapterPreview()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) SessionState.EraseString(Key);
        };
    }

    [MenuItem("Tools/The Legend of Ndog/Preview/1 - Telur di Antara Bara")]
    private static void One() => StartAt(1);
    [MenuItem("Tools/The Legend of Ndog/Preview/2 - Lorong Basalt")]
    private static void Two() => StartAt(2);
    [MenuItem("Tools/The Legend of Ndog/Preview/3 - Dua Obor")]
    private static void Three() => StartAt(3);
    [MenuItem("Tools/The Legend of Ndog/Preview/4 - Ambang Kawah")]
    private static void Four() => StartAt(4);
    [MenuItem("Tools/The Legend of Ndog/Preview/5 - Ignaroth")]
    private static void Five() => StartAt(5);
    [MenuItem("Tools/The Legend of Ndog/Preview/Ember Camp")]
    private static void Camp() => StartAt(6);

    private static void StartAt(int number)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            SceneManager.GetActiveScene().path != "Assets/Prototype.unity" || SceneManager.sceneCount != 1)
        {
            Debug.LogWarning("Buka hanya Assets/Prototype.unity dan hentikan Play sebelum memilih Preview.");
            return;
        }
        string path = Path.Combine(Application.temporaryCachePath,"NdogPreview-" + Guid.NewGuid().ToString("N"));
        var sample = new NdogProgress {completed=number-1, gold=(number-1)*18, materials=(number-1)*3,
            potions=number-1, keeperLevel=1+number/2, ignisLevel=1+number/2};
        if (number>1 && !new NdogSave(path).Commit(sample)) return;
        SessionState.SetString(Key,path);
        EditorApplication.isPlaying = true;
    }
}
#endif
