#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SanctuaryCheck
{
    const string Root="Tools/The Legend of Ndog/Suaka Naga/";
    [MenuItem(Root+"01 Camp - hanya Ignis")]
    static void First()=>GuidePreview.Launch(1,false,false,true);
    [MenuItem(Root+"02 Camp - tiga naga dan 36 Material")]
    static void All()=>GuidePreview.Launch(11,false,false,true);

    static void Check(bool ok,string reason)
    {
        if(!ok)throw new InvalidOperationException("Suaka Naga / "+reason);
    }

    [MenuItem(Root+"03 Tes latihan dan save")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Hentikan Play sebelum tes.");
            return;
        }
        string dir=Path.Combine(Application.temporaryCachePath,"NdogSanctuary-"+Guid.NewGuid().ToString("N"));
        try
        {
            var old=JsonUtility.FromJson<NdogProgress>(
                "{\"schema\":3,\"completed\":1,\"keeperLevel\":1,\"ignisLevel\":1,\"glaciusLevel\":1,\"voltraLevel\":1,\"materials\":36}");
            Check(old.Valid() && old.ignisTraining==0,"profil lama");
            Check(!DragonTraining.Prepare(old,NdogDragon.Glacius,0,out _,out _),"naga terkunci");
            old.voltraTraining=1;
            Check(!old.Valid(),"latihan naga terkunci");
            var p=new NdogProgress{completed=11,keeperLevel=8,ignisLevel=6,glaciusLevel=4,
                ignisXP=10,glaciusXP=20,voltraXP=30,hasGlacius=true,hasVoltra=true,
                activeDragon=NdogDragon.Glacius,materials=36,gold=75,blade=2,armor=1,bladeChoice=1};
            var store=new NdogSave(dir);
            for(int i=0;i<3;i++)
            {
                var id=(NdogDragon)i;
                for(int r=0;r<3;r++)
                {
                    int cost=2*(r+1),balance=p.materials;
                    var poor=p.Copy();
                    poor.materials=cost-1;
                    Check(!DragonTraining.Prepare(poor,id,r,out _,out _),"material kurang");
                    Check(DragonTraining.Prepare(p,id,r,out var next,out string message),message);
                    Check(p.materials==balance && DragonTraining.Rank(p,id)==r,"sumber berubah");
                    Check(next.materials==balance-cost && DragonTraining.Rank(next,id)==r+1,"biaya");
                    Check(!DragonTraining.Prepare(next,id,r,out _,out _),"konfirmasi ganda");
                    Check(store.Commit(next),"simpan");
                    store=new NdogSave(dir);
                    Check(store.Load(out var saved) && saved!=null,"baca");
                    Check(JsonUtility.ToJson(saved)==JsonUtility.ToJson(next),"profil berbeda");
                    p=saved;
                }
                var rich=p.Copy();
                rich.materials=100;
                Check(!DragonTraining.Prepare(rich,id,3,out _,out _),"batas latihan");
            }
            Check(p.ignisTraining==3 && p.glaciusTraining==3 && p.voltraTraining==3 &&
                p.materials==0 && p.gold==75 && p.blade==2 && p.armor==1 && p.bladeChoice==1 &&
                p.activeDragon==NdogDragon.Glacius && p.ignisLevel==6 && p.glaciusLevel==4 &&
                p.voltraLevel==1 && p.ignisXP==10 && p.glaciusXP==20 && p.voltraXP==30,"isolasi progres");
            Check(DragonTraining.HP(3,3)==135 && DragonTraining.Shot(15,6,3,3)==34 &&
                DragonTraining.Skill(35,6,3,3)==73,"statistik");
            Debug.Log("Suaka Naga • Tes latihan dan save lulus.");
        }
        finally
        {
            if(Directory.Exists(dir))Directory.Delete(dir,true);
        }
    }
}
#endif
