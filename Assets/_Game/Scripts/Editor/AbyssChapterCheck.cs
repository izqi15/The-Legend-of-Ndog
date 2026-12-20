#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class AbyssChapterCheck
{
    const string Root="Tools/The Legend of Ndog/Chapter 4/";
    [MenuItem(Root+"16 - Ambang Kelam")] static void A()=>StormChapterCheck.Launch(16);
    [MenuItem(Root+"17 - Koridor Tanpa Fajar")] static void B()=>StormChapterCheck.Launch(17);
    [MenuItem(Root+"18 - Tiga Bara Terakhir")] static void C()=>StormChapterCheck.Launch(18);
    [MenuItem(Root+"19 - Segel Kehampaan")] static void D()=>StormChapterCheck.Launch(19);
    [MenuItem(Root+"20 - Malgrath")] static void E()=>StormChapterCheck.Launch(20);
    [MenuItem(Root+"Camp setelah Voltazar")] static void Camp()=>StormChapterCheck.Launch(0,15);
    [MenuItem(Root+"Camp setelah ending")] static void Final()=>StormChapterCheck.Launch(0,20);
    [MenuItem(Root+"Check Live Spawn")] static void Live()=>StormChapterCheck.Live();
    static void Require(bool ok,string label)
    {
        if(!ok) throw new InvalidOperationException("[Ndog] Chapter 4 / "+label);
    }

    [MenuItem(Root+"Test Levels 16-20")]
    public static void Run()
    {
        Require(DungeonEnemy.FrostDuration==.8f && DungeonEnemy.FrostSpeed==.4f,"Glacius");
        Require(MalgrathBoss.InsideCrown(5) && !MalgrathBoss.InsideCrown(2)
            && !MalgrathBoss.InsideCrown(10),"safe zones");
        Require(MalgrathBoss.InsideCross(Vector3.right*10) &&
            !MalgrathBoss.InsideCross(new Vector3(2,0,2)),"rift");
        for(int n=15;n<=20;n++)
        for(int i=0;i<=21;i++)
            Require(ChapterOne.FromCamp(n,i,false)==(i>0 && i<=Math.Min(n+1,20)?i:0),"route");
        var dir=Path.Combine(Application.temporaryCachePath,"AbyssTest-"+Guid.NewGuid().ToString("N"));
        try
        {
            var store=new NdogSave(dir);
            Require(store.Commit(StormChapterCheck.Sample(15)),"level 15");
            for(int n=16;n<=20;n++)
            {
                var s=ChapterOne.For(n);
                Require(s.Abyss && !s.Storm && !s.HasEgg && s.IsBoss==(n==20),"chapter");
                var types=new HashSet<Foe>();
                bool second=false;
                foreach(var g in s.Guards)
                {
                    int x=Math.Abs(g.At.X-(g.Room==1?0:s.NextRoom.X));
                    int z=Math.Abs(g.At.Z-(g.Room==1?6:s.NextRoom.Z));
                    Require(x<10 && z<10 && x+z<17,"guard");
                    second|=g.Room==2;
                    types.Add(g.Kind);
                }
                Require(second==(n<=17) && types.Contains(Foe.Goblin)==(n!=18 && n!=20)
                    && types.Contains(Foe.Orc)==(n!=20) && types.Contains(Foe.CaveBat)==(n!=20),"roster");
                Require(s.SealCount==((n==18 || n==19)?3:0),"seals");
                for(int k=0;k<=3;k++)
                for(int j=0;j<3;j++)
                    Require(s.OpensWith(k,(NdogDragon)j)==(k<s.SealCount && j==k),"elements");
                Require(!s.CanExit(1,0,true) && s.CanExit(0,0,false)==(n!=20) && s.CanExit(0,0,true),"exit");
                Require(store.Load(out var last) && last.completed==n-1 && last.PlayableHere,"load");
                var p=last.Copy();
                p.completed=n;
                p.gold+=50;
                p.voltraXP+=5;
                Require(store.Load(out var retry) && retry.gold==last.gold && retry.completed==n-1,"rollback");
                Require(store.Commit(p) && store.Commit(p),"clear");
                Require(new NdogSave(dir).Load(out var loaded) && loaded.PlayableHere &&
                    loaded.gold==30+50*(n-15) && loaded.voltraXP==5*(n-15) && loaded.completed==n,"persist");
                Require(!store.Commit(last),"regression");
            }
            Debug.Log("[Ndog] Chapter 4 rules and saves OK");
        }
        finally { if(Directory.Exists(dir)) Directory.Delete(dir,true); }
    }
}
#endif
