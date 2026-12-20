#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System;
using System.IO;

public static class ForgeCheck
{
    const string Root="Tools/The Legend of Ndog/Bengkel/";
    [MenuItem(Root+"Preview Camp - 240 Gold dan 24 Material")]
    static void Preview()=>GuidePreview.Launch(1,false,true);

    static void Require(bool ok,string what)
    {
        if(!ok)throw new InvalidOperationException("Bengkel / "+what);
    }

    [MenuItem(Root+"Tes transaksi dan save lama")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Hentikan Play sebelum tes.");
            return;
        }
        var old=JsonUtility.FromJson<NdogProgress>(
            "{\"schema\":3,\"completed\":5,\"keeperLevel\":6,\"ignisLevel\":4,\"glaciusLevel\":1,\"voltraLevel\":1,\"blade\":2,\"armor\":1}");
        Require(old.Valid() && KeeperGear.Worn(old,false)==2 && KeeperGear.Worn(old,true)==1,"migrasi otomatis");
        var bad=old.Copy();
        bad.armorChoice=4;
        Require(!bad.Valid(),"tingkat yang belum dimiliki");
        string path=Path.Combine(Application.temporaryCachePath,"NdogForge-"+Guid.NewGuid().ToString("N"));
        try
        {
            var p=new NdogProgress{completed=5,gold=240,materials=24,pendingGold=53,pendingMaterials=4,potions=3};
            var db=new NdogSave(path);
            Require(db.Commit(p),"profil awal");
            foreach(bool armor in new[]{false,true})
            {
                for(int rank=1;rank<=3;rank++)
                {
                    var poor=p.Copy();
                    poor.gold=20*rank-1;
                    Require(!KeeperGear.Prepare(poor,armor,rank,out _,out _),"Gold kurang");
                    poor.gold=20*rank;
                    poor.materials=2*rank-1;
                    Require(!KeeperGear.Prepare(poor,armor,rank,out _,out _),"Material kurang");
                    Require(!KeeperGear.Prepare(p,armor,rank+1,out _,out _),"lompat tingkat");
                    var previous=JsonUtility.ToJson(p);
                    Require(KeeperGear.Prepare(p,armor,rank,out var next,out _),"persiapan");
                    Require(JsonUtility.ToJson(p)==previous,"pratinjau mengubah saldo");
                    Require(next.gold==p.gold-20*rank && next.materials==p.materials-2*rank,"harga");
                    Require(KeeperGear.Worn(next,armor)==rank,"otomatis terpasang");
                    Require(!KeeperGear.Prepare(next,armor,rank,out _,out _),"transaksi ganda");
                    Require(db.Commit(next),"simpan");
                    Require(db.Load(out p),"muat");
                    Require(p.pendingGold==53 && p.pendingMaterials==4 && p.potions==3,"peti dan potion");
                }
                Require(!KeeperGear.Prepare(p,armor,4,out _,out _),"batas +3");
            }
            Require(p.gold==0 && p.materials==0,"total biaya");
            Require(KeeperGear.Prepare(p,false,0,out var lower,out _),"pasang pedang +0");
            Require(KeeperGear.Prepare(lower,true,1,out var equipped,out _),"pasang zirah +1");
            Require(db.Commit(equipped),"simpan pilihan");
            Require(new NdogSave(path).Load(out var q),"buka ulang");
            Require(q.blade==3 && q.armor==3 && KeeperGear.Worn(q,false)==0 && KeeperGear.Worn(q,true)==1,"koleksi tetap");
            Require(KeeperGear.Prepare(q,false,3,out var again,out _) && again.gold==0 && again.materials==0,"pasang gratis");
            Require(KeeperGear.Attack(25,6,3)==55 && KeeperGear.Health(100,3)==130,"bonus");
            Debug.Log("Bengkel OK — harga, batas, pilihan, profil lama, dan autosave.");
        }
        finally
        {
            if(Directory.Exists(path))Directory.Delete(path,true);
        }
    }
}
#endif
