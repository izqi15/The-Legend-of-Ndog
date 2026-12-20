#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class IgnisCarePreview
{
    [MenuItem("Tools/The Legend of Ndog/Preview/Gendong Ignis")]
    private static void StartCarrying()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount!=1 ||
            SceneManager.GetActiveScene().path!="Assets/Prototype.unity")
        {
            Debug.LogWarning("Stop Play dan buka hanya Assets/Prototype.unity.");
            return;
        }
        // Reuse ChapterPreview's temporary profile and cleanup mechanism.
        string path=Path.Combine(Application.temporaryCachePath,"NdogBaby-"+Guid.NewGuid().ToString("N"));
        SessionState.SetString("Ndog.Preview.Directory",path);
        SessionState.SetString("Ndog.Ignis.Nursery.v1"+path,"carry");
        EditorApplication.isPlaying=true;
    }

    [MenuItem("Tools/The Legend of Ndog/Test timer Ignis")]
    private static void Timer()
    {
        long start=DateTime.UtcNow.Ticks;
        long second=TimeSpan.TicksPerSecond;
        long end=start+60*second;
        if (IgnisCare.SecondsLeft(end,start)!=60 ||
            IgnisCare.SecondsLeft(end,start+30*second)!=30 ||
            IgnisCare.SecondsLeft(end,end-1)!=1 ||
            IgnisCare.SecondsLeft(end,end)!=0 ||
            IgnisCare.SecondsLeft(end,end+second)!=0)
            throw new InvalidOperationException("Durasi perawatan salah.");
        Debug.Log("[Ignis] Batas hitung mundur 60 detik lolos.");
    }
}
#endif
