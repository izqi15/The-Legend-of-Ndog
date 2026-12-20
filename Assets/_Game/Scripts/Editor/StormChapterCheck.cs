#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class StormChapterCheck
{
    private const string Root="Tools/The Legend of Ndog/Chapter 3/";
    private const string Key="Ndog.Preview.Directory", Own="Ndog.Ruins.Sample", Request="Ndog.Ruins.Request";
    static StormChapterCheck()
    {
        EditorApplication.playModeStateChanged+=change=>
        {
            if(change!=PlayModeStateChange.EnteredEditMode) return;
            var path=SessionState.GetString(Own,"");
            if(path.Length>0 && SessionState.GetString(Key,"")==path) SessionState.EraseString(Key);
            SessionState.EraseString(Own);
            SessionState.EraseInt(Request);
        };
    }
    [MenuItem(Root+"11 - Telur Voltra")] static void Egg()=>Launch(11);
    [MenuItem(Root+"12 - Galeri Guntur")] static void Gallery()=>Launch(12);
    [MenuItem(Root+"13 - Tiga Segel Timur")] static void East()=>Launch(13);
    [MenuItem(Root+"14 - Benteng Penangkal Petir")] static void West()=>Launch(14);
    [MenuItem(Root+"15 - Voltazar")] static void Boss()=>Launch(15);
    [MenuItem(Root+"Ember Camp setelah Cryomor")] static void Camp()=>Launch(0);
    internal static NdogProgress Sample(int cleared)
    {
        return new NdogProgress {completed=cleared,keeperLevel=cleared,ignisLevel=8,hasGlacius=true,
            glaciusLevel=6,hasVoltra=cleared>=11,voltraLevel=Math.Max(1,cleared-9),
            activeDragon=cleared>=11?NdogDragon.Voltra:NdogDragon.Glacius,
            blade=2,armor=2,potions=4,materials=5,gold=30};
    }
    internal static void Launch(int level,int cleared=10)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount!=1 ||
            SceneManager.GetActiveScene().path!="Assets/Prototype.unity")
        {
            Debug.LogWarning("Stop Play dan buka hanya Assets/Prototype.unity.");
            return;
        }
        string path=Path.Combine(Application.temporaryCachePath,"NdogStorm-"+Guid.NewGuid().ToString("N"));
        Check(new NdogSave(path).Commit(Sample(level==0?cleared:level-1)),"profil preview");
        SessionState.SetString(Key,path);
        SessionState.SetString(Own,path);
        SessionState.SetInt(Request,level);
        EditorApplication.isPlaying=true;
    }
    static void Check(bool ok,string label)
    {
        if(!ok) throw new InvalidOperationException("[Ndog] Chapter 3 / "+label);
    }
    [MenuItem(Root+"Test Levels 11-15")]
    public static void Run()
    {
        for(int n=10;n<=15;n++)
        {
            Check(ChapterOne.CampLimit(n)==Math.Min(n+1,20),"Camp limit");
            for(int i=0;i<=16;i++)
                Check(ChapterOne.FromCamp(n,i,false)==(i>=1 && i<=Math.Min(n+1,20)?i:0),"route");
        }
        for(int n=11;n<=15;n++)
        {
            var s=ChapterOne.For(n);
            Check(s.Storm && !s.Frozen && s.IsBoss==(n==15),"chapter");
            var types=new HashSet<Foe>();
            bool second=false;
            foreach(var g in s.Guards)
            {
                int x=Math.Abs(g.At.X-(g.Room==1?0:s.NextRoom.X));
                int z=Math.Abs(g.At.Z-(g.Room==1?6:s.NextRoom.Z));
                Check(x<10 && z<10 && x+z<17,"spawn "+n);
                second|=g.Room==2;
                types.Add(g.Kind);
            }
            Check(second==(n==12),"room 2");
            Check(types.Contains(Foe.Orc)==(n>=12 && n<=14),"Orc");
            Check(types.Contains(Foe.Goblin)==(n==11 || n==13 || n==14),"Goblin");
            Check(types.Contains(Foe.CaveBat)==(n==11 || n==12 || n==14),"Cave Bat");
            Check(s.SealCount==(n==11?1:n==13 || n==14?3:0),"seals");
            for(int k=0;k<=s.SealCount;k++)
                for(int id=0;id<3;id++)
                    Check(s.OpensWith(k,(NdogDragon)id)==(k<s.SealCount && id==(n==11?2:k)),"order");
            Check(s.CanExit(0,0,false)==(n!=15) && s.CanExit(0,0,true) && !s.CanExit(1,0,true),"gate");
        }
        Check(StormboundRuins.InCone(Vector3.zero,Vector3.forward,Vector3.forward*4,8,100),"relay");
        Check(!StormboundRuins.InCone(Vector3.zero,Vector3.back,Vector3.forward*4,8,100),"behind");
        Check(!StormboundRuins.InCone(Vector3.zero,Vector3.forward,Vector3.forward*9,8,100),"range");
        Check(VoltazarBoss.InLane(Vector3.forward*4,Vector3.zero,Vector3.forward*9,1.3f),"dash");
        Check(!VoltazarBoss.InLane(new Vector3(3,0,4),Vector3.zero,Vector3.forward*9,1.3f),"evade");
        var tmp=Path.Combine(Application.temporaryCachePath,"NdogStormTest-"+Guid.NewGuid().ToString("N"));
        try
        {
            var save=new NdogSave(tmp);
            Check(save.Commit(Sample(10)),"Cryomor");
            for(int i=11;i<=15;i++)
            {
                Check(save.Load(out var last) && last.completed==i-1 && last.PlayableHere,"restore");
                var next=last.Copy();
                next.completed=i;
                if(i==11) Check(!save.Commit(next),"no egg");
                next.hasVoltra=true;
                next.activeDragon=NdogDragon.Voltra;
                next.voltraXP+=10;
                next.gold+=50;
                Check(save.Load(out var retry) && retry.hasVoltra==(i>11) && retry.gold==last.gold,"rollback");
                Check(save.Commit(next) && save.Commit(next),"clear and Camp");
                Check(new NdogSave(tmp).Load(out var p) && p.PlayableHere && p.hasVoltra &&
                    p.voltraXP==10*(i-10) && p.gold==30+(i-10)*50 && p.completed==i,"round trip");
                Check(!save.Commit(last),"regression");
            }
            Debug.Log("[Ndog] Chapter 3 rules and saves OK");
        }
        finally { if(Directory.Exists(tmp)) Directory.Delete(tmp,true); }
    }

    [MenuItem(Root+"Check Live Spawn")]
    internal static void Live()
    {
        var j=UnityEngine.Object.FindAnyObjectByType<CampJourney>();
        if(!Application.isPlaying || !j || j.InCamp || !j.Stage.RuinsLayout)
        { Debug.LogWarning("Jalankan preview Chapter 3 atau 4 dahulu."); return; }
        var s=j.Stage;
        var combat=j.GetComponent<CombatSystem>();
        var floor=j.transform.Find(s.RootName);
        var map=j.GetComponent<FireDungeonGenerator>();
        Check(floor && combat && map && j.GetComponent<StormboundRuins>(),"scene");
        Check(map.SurfaceCount==(s.IsBoss?1:s.Triple?5:3),"surface count");
        Physics.SyncTransforms();
        for(int i=0;i<map.SurfaceCount;i++)
        {
            Vector2 center=Vector2.zero;
            var poly=map.Outline(i);
            foreach(var point in poly) center+=point;
            center/=poly.Length;
            string name=i==0?(s.IsBoss?ChapterOne.Arena:ChapterOne.FirstRoom):
                i==1?ChapterOne.SecondRoom:i==2?"Causeway":i==3?ChapterOne.ThirdRoom:"Lightning span";
            var obj=floor.Find(name);
            var ray=new Ray(floor.TransformPoint(new Vector3(center.x,6,center.y)),Vector3.down);
            Check(obj && obj.GetComponent<MeshCollider>().Raycast(ray,out _,12),"floor "+name);
        }
        bool waiting=s.Number==11 && !j.Replay && combat.Enemies.Count==0;
        if(!waiting) Check(combat.Enemies.Count==(s.IsBoss?1:s.Guards.Length),"enemy spawn");
        if(s.Malgrath) Check(combat.Enemies[0] is MalgrathBoss,"Malgrath");
        if(s.Voltazar) Check(combat.Enemies[0] is VoltazarBoss,"boss");
        Debug.Log(waiting ? "[Ndog] Floor OK. Ulangi tes setelah Voltra menetas." : "[Ndog] Dungeon spawn OK / "+s.Number);
    }
}
#endif
