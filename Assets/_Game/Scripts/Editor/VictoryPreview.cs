#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// The instant defeat button is deliberately restricted to this menu's disposable previews.
public static class VictoryPreview
{
    const string Root="Tools/The Legend of Ndog/Victory/";
    const string DirectoryKey="Ndog.Preview.Directory";
    const string Session="Ndog.Victory.Preview";
    [MenuItem(Root+"05 - Ignaroth")] static void Fire()=>Open(5);
    [MenuItem(Root+"10 - Cryomor")] static void Ice()=>Open(10);
    [MenuItem(Root+"15 - Voltazar")] static void Storm()=>Open(15);
    [MenuItem(Root+"20 - Malgrath")] static void Abyss()=>Open(20);
    [MenuItem(Root+"Camp - Catatan lengkap")] static void Journal()=>GuidePreview.Launch(15);

    static void Open(int level)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
        { Debug.LogWarning("Stop Play sebelum memilih preview lain.");return; }
        string old=SessionState.GetString(DirectoryKey,"");
        if(level==5) GuidePreview.Launch(4);
        else StormChapterCheck.Launch(level);
        string path=SessionState.GetString(DirectoryKey,"");
        if(path.Length>0 && path!=old) SessionState.SetString(Session,path);
    }
    [MenuItem(Root+"Kalahkan boss preview")]
    static void Defeat()
    {
        var path=SessionState.GetString(DirectoryKey,"");
        if(!Application.isPlaying || path.Length==0 || path!=SessionState.GetString(Session,""))
        { Debug.LogWarning("Gunakan menu Victory 05, 10, 15 atau 20 dengan save sementara.");return; }
        var trip=Object.FindAnyObjectByType<CampJourney>();
        if(!trip || !trip.enabled || trip.InCamp || trip.Replay || trip.Stage==null ||
            !trip.Stage.IsBoss || Time.timeScale<=0 ||
            trip.Profile.completed!=trip.Stage.Number-1)
        { Debug.LogWarning("Selesaikan intro dan tutup pause atau inventaris dahulu.");return; }
        var battle=trip.GetComponent<CombatSystem>();
        if(!battle || !battle.enabled) return;
        foreach(var foe in battle.Enemies)
        {
            if(!(foe is IgnarothBoss || foe is CryomorBoss || foe is VoltazarBoss || foe is MalgrathBoss)) continue;
            if(!foe || !foe.Health || foe.Health.IsDead) continue;
            foe.Health.TakeDamage(foe.Health.CurrentHealth);
            return;
        }
    }

    [MenuItem(Root+"Test story progression")]
    static void Verify()
    {
        for(int completed=0;completed<=20;completed++)
        {
            int expected=completed>=15?3:completed>=10?2:completed>=5?1:0;
            if(ChapterStory.Count(completed)!=expected ||
                ChapterStory.Page(completed,0)!=5*expected) throw new System.Exception("Journal "+completed);
            if(completed>=5 && string.IsNullOrEmpty(ChapterStory.Goal(completed)))
                throw new System.Exception("Goal "+completed);
            for(int i=1;i<=expected;i++)
            {
                int level=ChapterStory.Page(completed,i);
                if(level!=5*i || level>completed || !ChapterOne.For(level).IsBoss ||
                   !ChapterStory.HasScene(level) || ChapterStory.Next(level).Length==0 ||
                   ChapterStory.Clue(level).Length==0 || KeeperLines.Boss(level,true).Words.Length!=3)
                    throw new System.Exception("Chapter "+i);
            }
        }
        if(ChapterStory.HasScene(20)) throw new System.Exception("Malgrath uses the epilogue");
        Debug.Log("[Ndog] Story progression 0-20 OK");
    }
}
#endif
