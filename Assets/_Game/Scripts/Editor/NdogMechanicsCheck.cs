#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

public static class NdogMechanicsCheck
{
    static void Check(bool condition,string message)
    {
        if(!condition) throw new System.Exception("Ndog / "+message);
    }

    [MenuItem("Tools/The Legend of Ndog/Test joystick dan loot")]
    public static void Run()
    {
        foreach(float sensitivity in new[]{.5f,1f,2f})
        {
            float last=0;
            for(int i=0;i<=100;i++)
            {
                float r=i/100f;
                Vector2 stick=VirtualJoystick.Filter(Vector2.right*r,.1f);
                float speed=VirtualJoystick.Speed(stick.magnitude,sensitivity,3,6);
                Check(speed>=last && speed<=6,"kurva analog");
                if(i<=10) Check(speed==0,"dead zone");
                if(i==65) Check(Mathf.Approximately(speed,3),"jalan maksimum");
                if(i==100) Check(Mathf.Approximately(speed,6),"lari maksimum");
                last=speed;
            }
        }
        Check(Mathf.Approximately(VirtualJoystick.Filter(Vector2.one,.1f).magnitude,1),"diagonal");
        for(int n=1;n<=20;n++)
        {
            var p=new NdogProgress{completed=n,hasGlacius=n>=6,hasVoltra=n>=11,
                gold=7,materials=2,potions=1,pendingGold=44,pendingMaterials=6,pendingPotions=1};
            bool boss=ChapterOne.For(n).IsBoss;
            Check(p.Valid()==boss,"validasi level "+n);
            if(!boss) continue;
            var path=Path.Combine(Application.temporaryCachePath,"NdogChest-"+System.Guid.NewGuid().ToString("N"));
            try
            {
                Check(new NdogSave(path).Commit(p),"simpan peti "+n);
                var db=new NdogSave(path);
                Check(db.Load(out var q),"baca peti");
                Check(q.HasPendingLoot && q.gold==7 && q.materials==2 && q.potions==1,"saldo awal");
                Check(ChapterOne.FromCamp(n,n+1,true)==(n==20?0:n+1),"peti opsional");
                var bad=q.Copy();
                bad.pendingGold=int.MaxValue;
                Check(!bad.ClaimBossLoot(),"overflow");
                Check(q.ClaimBossLoot() && !q.ClaimBossLoot() && db.Commit(q),"klaim sekali");
                Check(new NdogSave(path).Load(out var done),"baca saldo");
                Check(!done.HasPendingLoot && done.gold==51 && done.materials==8 &&
                    done.potions==2 && !done.ClaimBossLoot(),"saldo sesudah klaim "+n);
                if(n<20) Check(ChapterOne.FromCamp(n,n+1,done.HasPendingLoot)==n+1,"lanjut");
            }
            finally
            {
                if(Directory.Exists(path)) Directory.Delete(path,true);
            }
        }
        Debug.Log("Ndog OK — joystick, validasi 20 level, simpan dan klaim 4 peti.");
    }
}
#endif
