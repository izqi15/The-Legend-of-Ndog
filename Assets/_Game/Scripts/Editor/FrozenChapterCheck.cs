#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;

public static class FrozenChapterCheck
{
    static void Check(bool ok,string issue)
    {
        if(!ok) throw new InvalidOperationException("[Chapter 2] "+issue);
    }

    [MenuItem("Tools/The Legend of Ndog/Chapter 2/Test Levels 7-10")]
    public static void Run()
    {
        for(int n=5;n<=10;n++)
        {
            for(int pick=0;pick<=11;pick++)
            {
                int expected=pick>0 && pick<=Math.Min(ChapterOne.StormLast,n+1)?pick:0;
                Check(ChapterOne.FromCamp(n,pick,false)==expected,"route "+n+" / "+pick);
            }
        }
        Check(ChapterOne.FromCamp(5,6,true)==6,"pending Ignaroth loot");
        Check(ChapterOne.FromCamp(5,3,true)==3,"pending loot must allow replay");
        for(int level=7;level<=10;level++)
        {
            var stage=ChapterOne.For(level);
            var foes=new HashSet<Foe>();
            int first=0,second=0;
            foreach(var g in stage.Guards)
            {
                if(g.Room==1) first++; else second++;
                foes.Add(g.Kind);
                int x=Math.Abs(g.At.X-(g.Room==1?0:stage.NextRoom.X));
                int z=Math.Abs(g.At.Z-(g.Room==1?stage.CenterZ:stage.NextRoom.Z));
                Check(x<10 && z<10 && x+z<17,"spawn outside level "+level);
            }
            if(level==7) Check(first>0 && second>0 && foes.SetEquals(new[]{Foe.Orc,Foe.CaveBat}),"two waves");
            if(level==8) Check(first>0 && second==0 && foes.SetEquals(new[]{Foe.Goblin,Foe.Orc}),"fire room");
            if(level==9) Check(first>0 && second==0 && foes.SetEquals(new[]{Foe.Goblin,Foe.Orc,Foe.CaveBat}),"ice room");
            if(level==10) Check(stage.IsBoss && stage.Cryomor && first+second==0,"arena");
            Check(!stage.CanExit(1,0,true),"enemy bypass");
            Check(stage.CanExit(0,0,false)==(level!=10),"boss lock");
            Check(stage.CanExit(0,0,true),"clear failed");
            Check(stage.ElementsComplete(false,false)==(level==7 || level==10),"puzzle requirement");
            if(level==8 || level==9)
            {
                Check(stage.ReadyForTorch(false)==(level==8),"first fire");
                Check(stage.ReadyForIce(false)==(level==9),"first frost");
                Check(stage.ReadyForTorch(true) && stage.ReadyForIce(true),"second cast");
                Check(!stage.ElementsComplete(true,false) && !stage.ElementsComplete(false,true)
                    && stage.ElementsComplete(true,true),"incomplete sequence");
            }
        }
        var path=Path.Combine(Application.temporaryCachePath,"NdogDepthTests-"+Guid.NewGuid().ToString("N"));
        try
        {
            var progress=new NdogProgress{completed=6,hasGlacius=true,activeDragon=NdogDragon.Glacius,glaciusLevel=3,keeperLevel=7,ignisLevel=6};
            var file=new NdogSave(path);
            Check(file.Commit(progress),"create profile");
            for(int level=7;level<=10;level++)
            {
                Check(file.Load(out var p) && p.completed==level-1 && p.PlayableHere,"load "+level);
                var attempt=p.Copy();
                attempt.gold+=50;
                attempt.materials+=5;
                attempt.glaciusXP+=10;
                Check(file.Load(out var retry) && JsonUtility.ToJson(p)==JsonUtility.ToJson(retry),"uncommitted rewards");
                attempt.completed=level;
                Check(file.Commit(attempt) && file.Commit(attempt),"clear and camp");
                Check(new NdogSave(path).Load(out var next) && next.PlayableHere && next.completed==level &&
                    !next.hasVoltra && next.gold==(level-6)*50 && next.materials==(level-6)*5 &&
                    next.glaciusXP==(level-6)*10 && next.activeDragon==NdogDragon.Glacius,"restore "+level);
                Check(!file.Commit(p),"checkpoint rollback");
            }
            Debug.Log("[Ndog] Chapter 2 rules and saves OK");
        }
        finally { if(Directory.Exists(path)) Directory.Delete(path,true); }
    }

    [MenuItem("Tools/The Legend of Ndog/Chapter 2/Check Live Spawn")]
    private static void Live()
    {
        var journey=UnityEngine.Object.FindAnyObjectByType<CampJourney>();
        if (!Application.isPlaying || !journey || journey.InCamp || journey.Stage.Number<7 || !journey.Stage.Frozen)
        {
            Debug.LogWarning("Jalankan preview Level 7–10 lebih dulu.");
            return;
        }
        var level=journey.Stage;
        var battle=journey.GetComponent<CombatSystem>();
        var root=journey.transform.Find(level.RootName);
        Check(root!=null && battle!=null && journey.GetComponent<FrozenDepths>()!=null,"scene setup");
        Check(battle.Enemies.Count==(level.Cryomor?1:level.Guards.Length),"enemy count");
        if(level.Cryomor) Check(battle.Enemies[0] is CryomorBoss,"wrong boss");
        foreach(var g in level.Guards)
        {
            var room=root.Find(g.Room==1?ChapterOne.FirstRoom:ChapterOne.SecondRoom);
            Check(room && room.GetComponent<MeshCollider>().Raycast(
                new Ray(root.TransformPoint(new Vector3(g.At.X,8,g.At.Z)),Vector3.down),out _,16),"missing floor");
        }
        Debug.Log("[Ndog] Live spawn OK / "+level.Number);
    }
}
#endif
