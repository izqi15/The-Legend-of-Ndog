#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class StageOneCheck
{
    const string Root="Tools/The Legend of Ndog/Tahap 1/";
    [MenuItem(Root+"Camp setelah level 1")]
    static void Camp()=>GuidePreview.Launch(1);
    [MenuItem(Root+"Pulihkan ending Malgrath")]
    static void Ending()=>GuidePreview.Launch(20,true);
    static void Check(bool ok,string issue)
    {
        if(!ok) throw new InvalidOperationException("Tahap 1 / "+issue);
    }

    [MenuItem(Root+"Tes rute dan simpanan")]
    static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Hentikan Play sebelum menjalankan tes.");
            return;
        }
        string dir=Path.Combine(Application.temporaryCachePath,"NdogStageOne-"+Guid.NewGuid().ToString("N"));
        try
        {
            var db=new NdogSave(dir);
            for(int n=1;n<=20;n++)
            {
                var stage=ChapterOne.For(n);
                Check(stage.ChapterNumber==(n+4)/5 && stage.ChapterLabel.Contains("CHAPTER "+stage.ChapterNumber),"judul "+n);
                for(int request=-1;request<=21;request++)
                {
                    int allowed=request>=1 && request<=Math.Min(n+1,20)?request:0;
                    Check(ChapterOne.FromCamp(n,request,false)==allowed,"rute "+n);
                    Check(ChapterOne.FromCamp(n,request,true)==allowed,"peti mengunci "+n);
                }
                var p=new NdogProgress{completed=n,hasGlacius=n>=6,hasVoltra=n>=11,gold=11,materials=4};
                if(stage.IsBoss) {p.pendingGold=43;p.pendingMaterials=6;}
                Check(db.Commit(p),"simpan "+n);
                Check(db.Load(out var fromDisk),"baca "+n);
                Check(fromDisk.NeedsEnding==(n==20),"save lama "+n);
                if(!stage.IsBoss) continue;
                var claim=fromDisk.Copy();
                Check(claim.ClaimBossLoot() && claim.gold==54 && claim.materials==10 && !claim.ClaimBossLoot(),"klaim "+n);
                var skipped=fromDisk.Copy();
                skipped.ClearPending();
                Check(!skipped.HasPendingLoot && skipped.gold==11 && skipped.materials==4,"lewati peti");
                Check(fromDisk.HasPendingLoot,"salinan mengubah sumber");
                if(n!=20) continue;
                skipped.endingState=1;
                Check(db.Commit(skipped) && db.Load(out var resume) && resume.NeedsEnding,"lanjut setelah membuka peti");
                fromDisk.endingState=2;
                Check(db.Commit(fromDisk) && db.Load(out var finished) && !finished.NeedsEnding && finished.HasPendingLoot,
                    "kredit selesai tanpa peti");
                Check(fromDisk.ClaimBossLoot() && db.Commit(fromDisk) && !fromDisk.NeedsEnding,"klaim di Camp");
            }
            Debug.Log("Tahap 1 OK — 20 level, rute Camp, peti opsional dan status akhir.");
        }
        finally
        {
            if(Directory.Exists(dir)) Directory.Delete(dir,true);
        }
    }
}
#endif
