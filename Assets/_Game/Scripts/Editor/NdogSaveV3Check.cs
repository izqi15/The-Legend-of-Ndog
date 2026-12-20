#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;

public static class NdogSaveV3Check
{
    [Serializable] private sealed class Fixture
    {
        public long revision=1;
        public string json, checksum;
    }

    private static void Check(bool ok, string step)
    {
        if (!ok) throw new InvalidOperationException("[Ndog] Auto Save V3 gagal di "+step);
    }

    [MenuItem("Tools/The Legend of Ndog/Test Auto Save V3")]
    public static void Run()
    {
        string root=Path.Combine(Application.temporaryCachePath,"NdogV3-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var writer=new NdogSave(root);
            Check(writer.Load(out var empty) && empty.completed==0 && !writer.Commit(empty),"profil kosong");
            var old=new Fixture {
                json=@"{""schema"":2,""completed"":5,""keeperLevel"":6,""keeperXP"":140,""ignisLevel"":7,""ignisXP"":60,""gold"":0,""materials"":4,""potions"":1,""blade"":2,""armor"":1}"
            };
            using (var sha=SHA256.Create())
                old.checksum=Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes("1|"+old.json)));
            string slot=Path.Combine(root,"ndog-chapter1-0.json");
            string original=JsonUtility.ToJson(old);
            File.WriteAllText(slot,original);
            Check(writer.Load(out var p) && p.schema==3 && p.completed==5 && p.keeperLevel==6 &&
                p.keeperXP==140 && p.ignisLevel==7 && p.ignisXP==60 && p.IgnisEvolution==3 &&
                p.gold==0 && p.materials==4 && p.potions==1 && p.blade==2 && p.armor==1 &&
                !p.HasPendingLoot && p.PlayableHere,"migrasi");
            p.pendingGold=50;
            p.pendingMaterials=5;
            p.pendingPotions=1;
            Check(writer.Commit(p) && File.ReadAllText(slot+".v2.bak")==original,"salinan V2");
            var camp=new NdogSave(root);
            Check(camp.Load(out var loaded) && loaded.HasPendingLoot,"masuk Camp");
            var claim=loaded.Copy();
            Check(claim.ClaimIgnaroth() && !claim.ClaimIgnaroth() && camp.Commit(claim),"klaim sekali");
            Check(!writer.Commit(p),"penulis lama");
            Check(camp.Load(out var saved) && !saved.HasPendingLoot && saved.gold==50 &&
                saved.materials==9 && saved.potions==2 && !saved.ClaimIgnaroth(),"buka kembali");
            var bad=saved.Copy();
            bad.pendingGold=-1;
            Check(!camp.Commit(bad),"nilai negatif");
            bad.pendingGold=int.MaxValue;
            Check(!camp.Commit(bad),"overflow");
            var future=saved.Copy();
            future.completed=6;
            future.activeDragon=NdogDragon.Glacius;
            Check(!future.Valid(),"naga terkunci");
            future.hasGlacius=true;
            Check(!future.PlayableHere && camp.Commit(future),"penyimpanan Glacius");
            future.completed=20;
            future.hasVoltra=true;
            future.activeDragon=NdogDragon.Voltra;
            Check(camp.Commit(future) && camp.Load(out var last) && last.completed==20 &&
                last.activeDragon==NdogDragon.Voltra && !last.PlayableHere && !camp.Commit(saved),"profil lanjutan");
            Debug.Log("[Ndog] Auto Save V3 OK");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root,true);
        }
    }
}
#endif
