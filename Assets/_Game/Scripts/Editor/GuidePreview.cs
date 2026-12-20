#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.IO;

[InitializeOnLoad]
public static class GuidePreview
{
    const string Menu="Tools/The Legend of Ndog/Dialogue/";
    const string Key="Ndog.Preview.Directory",Owner="Ndog.Friends.Preview";
    static GuidePreview()
    {
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state!=PlayModeStateChange.EnteredEditMode) return;
            string dir=SessionState.GetString(Owner,"");
            if(dir.Length==0) return;
            if(SessionState.GetString(Key,"")==dir) SessionState.EraseString(Key);
            SessionState.EraseString(Owner);
        };
    }
    [MenuItem(Menu+"01 Camp sebelum prolog")] static void First()=>Launch(0);
    [MenuItem(Menu+"02 Gendong Ignis")] static void Carry()=>Launch(-1);
    [MenuItem(Menu+"03 Sebelum Ignaroth")] static void Fire()=>Launch(4);
    [MenuItem(Menu+"04 Camp setelah Glacius")] static void Ice()=>Launch(6);
    [MenuItem(Menu+"05 Camp setelah Voltra")] static void Storm()=>Launch(11);
    [MenuItem(Menu+"06 Camp menjelang Malgrath")] static void Last()=>Launch(19);
    [MenuItem(Menu+"07 Camp setelah tamat")] static void Finish()=>Launch(20);
    internal static void Launch(int cleared,bool pendingEnding=false,bool forge=false,bool sanctuary=false)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount!=1 ||
            SceneManager.GetActiveScene().path!="Assets/Prototype.unity")
        { Debug.LogWarning("Stop Play dan buka hanya Assets/Prototype.unity."); return; }
        string dir=Path.Combine(Application.temporaryCachePath,"NdogTalk-"+System.Guid.NewGuid().ToString("N"));
        if(cleared>0)
        {
            var p=new NdogProgress{completed=cleared,keeperLevel=cleared,ignisLevel=4,
                hasGlacius=cleared>=6,hasVoltra=cleared>=11,potions=6,blade=2,armor=2};
            if(pendingEnding){p.endingState=1;p.pendingGold=50;p.pendingMaterials=5;}
            if(forge){p.blade=p.armor=0;p.gold=240;p.materials=24;}
            if(sanctuary){p.materials=36;p.ignisLevel=6;p.glaciusLevel=cleared>=6?4:1;}
            if(!new NdogSave(dir).Commit(p)) throw new System.Exception("Gagal menyiapkan preview.");
        }
        SessionState.SetString(Owner,dir);
        SessionState.SetString(Key,dir);
        if(cleared<0) IgnisCare.Found();
        EditorApplication.isPlaying=true;
    }
    [MenuItem(Menu+"Test semua dialog")]
    static void Test()
    {
        var ids=new HashSet<string>();
        void Check(KeeperLines entry)
        {
            if(!ids.Add(entry.Id) || entry.Words.Length!=3 || entry.Speakers.Length!=3)
                throw new System.Exception("Dialog duplikat atau tidak lengkap "+entry.Id);
            foreach(string line in entry.Words)
                if(string.IsNullOrWhiteSpace(line) || line.Length>170)
                    throw new System.Exception("Periksa panjang dialog "+entry.Id);
        }
        foreach(bool elara in new[]{false,true})
        {
            for(int phase=0;phase<4;phase++) Check(KeeperLines.Camp(elara,0,(IgnisCare.Phase)phase));
            for(int level=1;level<=20;level++) Check(KeeperLines.Camp(elara,level,IgnisCare.Phase.Adventure));
        }
        for(int level=5;level<=20;level+=5)
        {
            Check(KeeperLines.Boss(level,false));
            Check(KeeperLines.Boss(level,true));
        }
        if(ids.Count!=56) throw new System.Exception("Cek jumlah percakapan");
        Debug.Log("[Ndog] 56 percakapan / 168 baris OK");
    }
}
#endif
