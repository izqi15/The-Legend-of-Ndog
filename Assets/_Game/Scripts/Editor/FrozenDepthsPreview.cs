#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class FrozenDepthsPreview
{
    private const string Preview="Ndog.Preview.Directory", Owner="Ndog.Frozen.Sample";
    static FrozenDepthsPreview()
    {
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state!=PlayModeStateChange.EnteredEditMode) return;
            string own=SessionState.GetString(Owner,"");
            if(own.Length>0 && SessionState.GetString(Preview,"")==own) SessionState.EraseString(Preview);
            SessionState.EraseString(Owner);
            SessionState.EraseInt("Ndog.Frozen.Request");
        };
    }
    [MenuItem("Tools/The Legend of Ndog/Chapter 2/7 - Lorong Gema")]
    private static void Seven()=>Launch(7);
    [MenuItem("Tools/The Legend of Ndog/Chapter 2/8 - Bara di Balik Salju")]
    private static void Eight()=>Launch(8);
    [MenuItem("Tools/The Legend of Ndog/Chapter 2/9 - Ambang Takhta Beku")]
    private static void Nine()=>Launch(9);
    [MenuItem("Tools/The Legend of Ndog/Chapter 2/10 - Cryomor")]
    private static void Ten()=>Launch(10);
    [MenuItem("Tools/The Legend of Ndog/Chapter 2/Preview Level 6 dari Camp")]
    private static void StartPreview()=>Launch(6);
    private static void Launch(int level)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount!=1 ||
           SceneManager.GetActiveScene().path!="Assets/Prototype.unity")
        {
            Debug.LogWarning("Hentikan Play dan buka hanya Assets/Prototype.unity.");
            return;
        }
        string folder=Path.Combine(Application.temporaryCachePath,"NdogIce-"+Guid.NewGuid().ToString("N"));
        var profile=new NdogProgress {completed=5,keeperLevel=6,ignisLevel=7,potions=3};
        if(level>6)
        {
            profile.completed=level-1;
            profile.hasGlacius=true;
            profile.keeperLevel=level;
            profile.glaciusLevel=level-5;
            profile.blade=1;
            profile.armor=1;
        }
        if(!new NdogSave(folder).Commit(profile)) throw new IOException("Profil uji tidak dapat disimpan.");
        SessionState.SetString(Owner,folder);
        SessionState.SetInt("Ndog.Frozen.Request",level==6 ? 0 : level);
        SessionState.SetString(Preview,folder);
        EditorApplication.isPlaying=true;
    }

    [MenuItem("Tools/The Legend of Ndog/Chapter 2/Test Level 6 Save")]
    private static void Test()
    {
        string folder=Path.Combine(Application.temporaryCachePath,"NdogIceTest-"+Guid.NewGuid().ToString("N"));
        try
        {
            var save=new NdogSave(folder);
            var five=new NdogProgress {completed=5,ignisLevel=6,gold=10};
            if(!save.Commit(five)) throw new IOException("Level 5");
            var six=five.Copy();
            six.completed=6;
            if(save.Commit(six)) throw new InvalidOperationException("Glacius wajib dimiliki.");
            six.hasGlacius=true;
            six.activeDragon=NdogDragon.Glacius;
            six.glaciusXP=30;
            if(!save.Load(out var retry) || retry.hasGlacius || retry.completed!=5)
                throw new InvalidOperationException("Retry");
            if(!save.Commit(six) || !new NdogSave(folder).Load(out var p) || !p.PlayableHere ||
               p.completed!=6 || !p.Owns(NdogDragon.Glacius) || p.activeDragon!=NdogDragon.Glacius ||
               p.glaciusXP!=30 || p.gold!=10 || p.hasVoltra || save.Commit(five))
                throw new InvalidOperationException("Level 6 round trip");
            Debug.Log("[Ndog] Level 6 save OK");
        }
        finally { if(Directory.Exists(folder)) Directory.Delete(folder,true); }
    }
}
#endif
