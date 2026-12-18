#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ChapterOneCheck
{
    [MenuItem("Tools/The Legend of Ndog/Test Chapter 1")]
    public static void Run()
    {
        var scenes = EditorBuildSettings.scenes;
        Check(scenes.Length > 0 && scenes[0].enabled && scenes[0].path == "Assets/Prototype.unity",
            "Prototype must be the startup scene");
        Check(File.Exists(scenes[0].path), "Scene not found");
        CheckRules();
        NdogSaveCheck.Run();
        CheckJourney();
        Debug.Log("[Ndog] Chapter 1 rules, checkpoints, corruption recovery and spawn checks passed.");
    }

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    private static bool Inside(ChapterOne stage, ChapterOne.Point at, int room)
    {
        int x = Math.Abs(at.X - (room == 1 ? 0 : stage.NextRoom.X));
        int z = Math.Abs(at.Z - (room == 1 ? stage.CenterZ : stage.NextRoom.Z));
        int cut = stage.Number == 3 ? 5 : stage.IsBoss ? 7 : 3;
        int r = stage.HalfWidth;
        return x < r && z < r && x+z < 2*r-cut;
    }

    private static int DistanceSquared(ChapterOne.Point a, ChapterOne.Point b)
    {
        int dx = a.X - b.X, dz = a.Z - b.Z;
        return dx * dx + dz * dz;
    }

    private static void CheckEncounter(ChapterOne stage, int roomOne, int goblins, int bats, int orcs)
    {
        int first = 0;
        for (int i = 0; i < stage.Guards.Length; i++)
        {
            var guard = stage.Guards[i];
            Check(guard.Room == 1 || guard.Room == 2, "Unknown room");
            if (guard.Room == 1) first++;
            if (guard.Kind == Foe.Goblin) goblins--;
            if (guard.Kind == Foe.CaveBat) bats--;
            if (guard.Kind == Foe.Orc) orcs--;
            Check(Inside(stage,guard.At,guard.Room),"Enemy outside room");
            int range = guard.Kind == Foe.CaveBat ? 9 : 8;
            Check(DistanceSquared(guard.At,new ChapterOne.Point(0,0)) > range * range,
                "Enemy starts within aggro range");
            Check(DistanceSquared(guard.At,stage.Exit) >= 16, "Enemy too close to gate");
            foreach (var altar in stage.Altars)
                Check(DistanceSquared(guard.At,altar) >= 9, "Enemy too close to altar");
            for (int j=0; j<i; j++)
                Check(DistanceSquared(guard.At,stage.Guards[j].At) >= 16, "Crowded enemy spawns");
        }
        Check(first == roomOne && goblins == 0 && bats == 0 && orcs == 0,
            "Unexpected enemy mix in level " + stage.Number);
    }

    public static void CheckRules()
    {
        int[] count = {0,3,5,8,12,0};
        int[] roomOne = {0,3,2,4,6,0};
        int[] goblins = {0,3,3,6,4,0};
        int[] bats = {0,0,2,0,4,0};
        int[] orcs = {0,0,0,2,4,0};
        int[] torches = {0,1,0,2,3,0};
        for (int level=1; level<=5; level++)
        {
            var stage = ChapterOne.For(level);
            Check(stage.Guards.Length == count[level] && stage.Altars.Length == torches[level],
                "Unexpected objective counts in level " + level);
            Check(Inside(stage,new ChapterOne.Point(0,0),1),"Spawn outside room");
            Check(Inside(stage,stage.Exit,stage.IsBoss ? 1 : 2),"Exit outside room");
            CheckEncounter(stage,roomOne[level],goblins[level],bats[level],orcs[level]);
            if (level > 1 && !stage.IsBoss)
                Check(stage.Guards.Length > ChapterOne.For(level-1).Guards.Length,
                    "Enemy count must increase through level four");
            foreach (var altar in stage.Altars)
                Check(Inside(stage,altar,2),"Altar outside room");
            if (stage.IsBoss)
                Check(Inside(stage,new ChapterOne.Point(0,stage.Exit.Z-6),1),"Boss outside arena");
            else Check(stage.RoomDistance > 20 && stage.BridgeHalfWidth >= 2,"Invalid bridge");
            for (int left=0; left<=count[level]+1; left++)
            for (int lit=0; lit<=torches[level]; lit++)
            for (int b=0; b<=1; b++)
                Check(stage.CanExit(left,lit,b==1) ==
                    (left==0 && lit==torches[level] && (level<5 || b==1)), "Gate rule failed");
        }
        for (int cleared=0; cleared<=5; cleared++)
        for (int replay=0; replay<=6; replay++)
        {
            int expected = replay>=1 && replay<=cleared ? replay : (cleared+1)%6;
            Check(ChapterOne.Resolve(cleared,replay) == expected,"Invalid route");
        }
    }

    public static void CheckJourney()
    {
        string root = Path.Combine(Application.temporaryCachePath, "NdogStages-" + Guid.NewGuid().ToString("N"));
        try
        {
            var data = new NdogProgress();
            for (int level=1; level<=5; level++)
            {
                var store = new NdogSave(root);
                Check(store.Load(out var current) && current.completed == level-1, "Resume");
                Check(current.gold == data.gold && current.ignisXP == data.ignisXP, "Rewards lost");
                var failed = current.Copy();
                failed.gold += 9999;
                Check(store.Load(out var retry) && retry.gold == current.gold &&
                    ChapterOne.Resolve(retry.completed,0) == level,"Retry must roll back the attempt");
                data = current.Copy();
                data.completed = level;
                data.gold += 10;
                data.ignisXP += 7;
                Check(store.Commit(data), "Save stage " + level);
            }
            var reader = new NdogSave(root);
            Check(reader.Load(out var camp) && camp.fireCleared && camp.gold == 50, "Camp arrival");
            var invalid = camp.Copy();
            invalid.completed = 6;
            Check(!reader.Commit(invalid), "Invalid level number");
            Check(ChapterOne.Resolve(camp.completed,0) == 0, "Camp route");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root,true);
        }
    }
}
#endif
