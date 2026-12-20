#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class DragonSwitchPreview
{
    private const string PathKey="Ndog.Preview.Directory", Own="Ndog.SwitchPreview",
        Practice="Ndog.SwitchPractice";
    static DragonSwitchPreview()
    {
        EditorApplication.playModeStateChanged+=state=>
        {
            if (state!=PlayModeStateChange.EnteredEditMode) return;
            string path=SessionState.GetString(Own,"");
            if (path.Length==0) return;
            if (SessionState.GetString(PathKey,"")==path) SessionState.EraseString(PathKey);
            SessionState.EraseString(Own);
            SessionState.EraseBool(Practice);
        };
    }

    [MenuItem("Tools/The Legend of Ndog/Dragon Switch/Ember Camp")]
    private static void Camp() => Launch(false);

    [MenuItem("Tools/The Legend of Ndog/Dragon Switch/Latihan Dungeon")]
    private static void Dungeon() => Launch(true);

    private static void Launch(bool combat)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount!=1 ||
            SceneManager.GetActiveScene().path!="Assets/Prototype.unity")
        {
            Debug.LogWarning("Stop Play dan buka hanya Assets/Prototype.unity.");
            return;
        }
        string path=Path.Combine(Application.temporaryCachePath,"NdogSwitch-"+Guid.NewGuid().ToString("N"));
        var sample=new NdogProgress { completed=11,keeperLevel=6,ignisLevel=7,
            glaciusLevel=4,voltraLevel=1,hasGlacius=true,hasVoltra=true,potions=3 };
        if (!new NdogSave(path).Commit(sample))
        {
            Debug.LogError("[Ndog] Profil uji gagal dibuat.");
            return;
        }
        SessionState.SetString(PathKey,path);
        SessionState.SetString(Own,path);
        SessionState.SetBool(Practice,combat);
        EditorApplication.isPlaying=true;
    }

    [MenuItem("Tools/The Legend of Ndog/Dragon Switch/Cek Pergantian di Camp")]
    private static void Test()
    {
        string path=SessionState.GetString(Own,"");
        var d=UnityEngine.Object.FindAnyObjectByType<DragonCompanion>();
        if (!EditorApplication.isPlaying || path.Length==0 || path!=SessionState.GetString(PathKey,"") ||
            !d || !d.GetComponent<CampJourney>().InCamp || !d.CanCycle ||
            d.SwitchRemaining>0 || Time.timeScale<=0)
        {
            Debug.LogWarning("Jalankan preview Dragon Switch > Ember Camp dan tunggu sampai siap.");
            return;
        }
        var previous=d.ModelRoot;
        var health=d.DragonHealth;
        var next=d.NextDragon;
        if (d.TrySwitch(d.Active) || d.TrySwitch((NdogDragon)99) || d.SwitchRemaining>0 ||
            !d.TrySwitch(next) || d.Active!=next || previous.gameObject.activeSelf ||
            !d.ModelRoot.gameObject.activeSelf || health==d.DragonHealth || d.SwitchRemaining<=0 ||
            d.Cycle() || !new NdogSave(path).Load(out var p) || p.activeDragon!=next)
            throw new InvalidOperationException("Dragon Switch test failed.");
        Debug.Log("[Ndog] Dragon Switch OK / "+next);
    }
}
#endif
