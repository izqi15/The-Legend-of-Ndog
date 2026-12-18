#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;
using System;

public static class NdogSaveCheck
{
    private static void Require(bool condition, string detail)
    {
        if (!condition) throw new InvalidOperationException("Camp save test failed: " + detail);
    }

    [MenuItem("Tools/The Legend of Ndog/Test Camp Save")]
    public static void Run()
    {
        string temp = Path.Combine(Application.temporaryCachePath, "NdogTest-" + Guid.NewGuid().ToString("N"));
        try
        {
            var writer = new NdogSave(temp);
            Require(writer.Load(out var fresh) && !fresh.fireCleared, "fresh start");
            Require(!writer.Commit(fresh), "no partial dungeon save");
            var cleared = new NdogProgress {
                fireCleared=true, keeperLevel=4, keeperXP=35, ignisLevel=4, ignisXP=125,
                gold=110, materials=12, potions=3
            };
            Require(writer.Commit(cleared), "gateway");
            Require(writer.Commit(cleared), "Camp arrival");
            var again = new NdogSave(temp);
            Require(again.Load(out var loaded) &&
                JsonUtility.ToJson(loaded)==JsonUtility.ToJson(cleared), "round trip");
            var bad = loaded.Copy();
            bad.gold=-1;
            Require(!again.Commit(bad), "reject negative gold");
            loaded.armor=1;
            loaded.gold-=20;
            loaded.materials-=2;
            Require(again.Commit(loaded), "upgrade");
            var reader = new NdogSave(temp);
            Require(reader.Load(out var upgraded) && upgraded.gold==90 && upgraded.materials==10 &&
                upgraded.armor==1 && upgraded.potions==3, "upgrade restored");
            File.WriteAllText(Path.Combine(temp,"ndog-fire-0.json"),"{}");
            Require(reader.Load(out var backup) && backup.gold==110 && backup.armor==0,
                "recover previous slot");
            File.WriteAllText(Path.Combine(temp,"ndog-fire-1.json"),"{}");
            Require(!reader.Load(out _) && !reader.Commit(cleared), "protect both damaged slots");
            Debug.Log("[Ndog] Camp save tests passed. Two simulated corruption warnings are expected.");
        }
        finally
        {
            if (Directory.Exists(temp)) Directory.Delete(temp,true);
        }
    }
}
#endif
