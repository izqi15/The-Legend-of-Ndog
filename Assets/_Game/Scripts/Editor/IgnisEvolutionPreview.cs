#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Reuse the ChapterPreview sandbox consumed by CampJourney.Begin and NdogMainMenu.
public static class IgnisEvolutionPreview
{
    private const string Menu = "Tools/The Legend of Ndog/Ignis/";
    private const string Key = "Ndog.Preview.Directory";

    [MenuItem(Menu + "1 - Baby Ignis (Camp)")]
    private static void Baby() => Preview(5,1,0);
    [MenuItem(Menu + "2 - Young Ignis (Camp)")]
    private static void Young() => Preview(5,DragonCompanion.YoungLevel,0);
    [MenuItem(Menu + "3 - Ancient Ignis (Camp)")]
    private static void Ancient() => Preview(5,DragonCompanion.AncientLevel,0);
    [MenuItem(Menu + "4 - Evolusi I ke II (Dungeon)")]
    private static void First() => Near(DragonCompanion.YoungLevel);
    [MenuItem(Menu + "5 - Evolusi II ke III (Dungeon)")]
    private static void Second() => Near(DragonCompanion.AncientLevel);

    private static void Near(int threshold)
    {
        int level=threshold-1;
        Preview(1,level,80+40*(level-1)-1);
    }

    private static void Preview(int cleared,int level,int xp)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount!=1 ||
            SceneManager.GetActiveScene().path!="Assets/Prototype.unity")
        {
            Debug.LogWarning("Stop Play dan buka hanya Assets/Prototype.unity.");
            return;
        }
        string path=Path.Combine(Application.temporaryCachePath,"IgnisPreview-"+Guid.NewGuid().ToString("N"));
        var p=new NdogProgress {completed=cleared,keeperLevel=3,ignisLevel=level,ignisXP=xp};
        if (!new NdogSave(path).Commit(p))
        {
            Debug.LogError("Gagal membuat save uji. Preview dibatalkan.");
            return;
        }
        SessionState.SetString(Key,path);
        EditorApplication.isPlaying=true;
    }

    [MenuItem(Menu + "6 - Test aturan evolusi")]
    private static void TestRules()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        int[] levels={1,3,4,5,6,7,50};
        int[] stages={1,1,2,2,3,3,3};
        for (int i=0;i<levels.Length;i++)
            if (DragonCompanion.StageFor(levels[i])!=stages[i])
                throw new InvalidOperationException("Tahap tidak sesuai di Lv. "+levels[i]);
        var obj=new GameObject("Ignis HP Test") {hideFlags=HideFlags.HideAndDontSave};
        try
        {
            var health=obj.AddComponent<HealthSystem>();
            health.Initialize(80f);
            health.TakeDamage(20f);
            health.ResizeKeepingPercent(100f);
            if (!Mathf.Approximately(health.CurrentHealth,75f)) throw new InvalidOperationException("Rasio HP salah.");
            health.TakeDamage(100f);
            health.ResizeKeepingPercent(120f);
            if (!health.IsDead) throw new InvalidOperationException("Evolusi membatalkan recovery.");
            Debug.Log("[Ignis] Tahap dan rasio HP lolos.");
        }
        finally { UnityEngine.Object.DestroyImmediate(obj); }
    }
}
#endif
