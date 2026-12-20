using UnityEngine;
using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;

public enum NdogDragon { Ignis=0, Glacius=1, Voltra=2 }

[Serializable]
public sealed class NdogProgress
{
    public const int Version=3, LastLevel=20;
    public int schema=Version;
    public int completed;
    public int keeperLevel=1, keeperXP, ignisLevel=1, ignisXP;
    public int gold, materials, potions, blade, armor;
    public int ignisTraining, glaciusTraining, voltraTraining;
    public int bladeChoice, armorChoice;
    public bool hasGlacius, hasVoltra;
    public int glaciusLevel=1, glaciusXP, voltraLevel=1, voltraXP;
    public NdogDragon activeDragon;
    public int pendingGold, pendingMaterials, pendingPotions;
    // 0 = legacy or not reached, 1 = in progress, 2 = credits finished/skipped.
    public int endingState;
    public bool NeedsEnding => completed==LastLevel &&
        (endingState==1 || (endingState==0 && HasPendingLoot));
    public void ClearPending() { pendingGold=pendingMaterials=pendingPotions=0; }

    // An empty profile is handled by IgnisCare until the first dungeon clear.
    public bool fireCleared => completed>=ChapterOne.Last;
    public bool HasPendingLoot => pendingGold!=0 || pendingMaterials!=0 || pendingPotions!=0;
    public bool PlayableHere => completed>=6 && completed<=ChapterOne.FinalLast ? hasGlacius && (completed<11 || hasVoltra) && Owns(activeDragon) :
        completed<=ChapterOne.Last && activeDragon==NdogDragon.Ignis;
    public int IgnisEvolution => DragonCompanion.StageFor(ignisLevel);
    public NdogProgress Copy() => (NdogProgress)MemberwiseClone();

    public bool Owns(NdogDragon dragon)
    {
        switch(dragon)
        {
            case NdogDragon.Ignis: return completed>0;
            case NdogDragon.Glacius: return hasGlacius;
            case NdogDragon.Voltra: return hasVoltra;
            default: return false;
        }
    }

    public bool Valid()
    {
        if(!DragonTraining.Valid(this))return false;
        if(endingState<0 || endingState>2 || (completed!=LastLevel && endingState!=0)) return false;
        if (schema!=Version || completed<1 || completed>LastLevel || !Owns(activeDragon)) return false;
        if (hasGlacius!=(completed>=6) || hasVoltra!=(completed>=11)) return false;
        if (!hasGlacius && (glaciusLevel!=1 || glaciusXP!=0)) return false;
        if (!hasVoltra && (voltraLevel!=1 || voltraXP!=0)) return false;
        if (!ValidLevel(keeperLevel,keeperXP,100,50) ||
            !ValidLevel(ignisLevel,ignisXP,80,40) ||
            !ValidLevel(glaciusLevel,glaciusXP,80,40) ||
            !ValidLevel(voltraLevel,voltraXP,80,40)) return false;
        if (HasPendingLoot && completed!=ChapterOne.Last && completed!=ChapterOne.IceLast &&
            completed!=ChapterOne.StormLast && completed!=ChapterOne.FinalLast) return false;
        return KeeperGear.ValidChoice(blade,bladeChoice) && KeeperGear.ValidChoice(armor,armorChoice) &&
            CanAdd(gold,pendingGold) && CanAdd(materials,pendingMaterials) && CanAdd(potions,pendingPotions);
    }

    private static bool CanAdd(int value,int extra) =>
        value>=0 && extra>=0 && extra<=int.MaxValue-value;

    private static bool ValidLevel(int level,int xp,int first,int step) =>
        level>=1 && level<=50 && xp>=0 && (level==50 ? xp==0 : xp<first+step*(level-1));

    // Call on a copy. Only publish that copy to the HUD after Commit succeeds.
    public bool ClaimIgnaroth() => ClaimBossLoot();

    public bool ClaimBossLoot()
    {
        if (!HasPendingLoot || !Valid()) return false;
        gold+=pendingGold;
        materials+=pendingMaterials;
        potions+=pendingPotions;
        pendingGold=pendingMaterials=pendingPotions=0;
        return true;
    }

    internal void UpgradeLegacy()
    {
        if (schema!=2 || completed<1 || completed>ChapterOne.Last)
            throw new InvalidDataException("Unknown legacy profile.");
        activeDragon=NdogDragon.Ignis;
        glaciusLevel=voltraLevel=1;
        glaciusXP=voltraXP=0;
        hasGlacius=hasVoltra=false;
        pendingGold=pendingMaterials=pendingPotions=0;
        schema=Version;
    }
}

// Alternating verified snapshots. Only the inactive slot may be replaced.
public sealed class NdogSave
{
    [Serializable] private sealed class Record
    {
        public long revision;
        public string json, checksum;
    }

    private long revision;
    private int active=-1, cleared;
    private bool locked, loaded;
    private readonly string testRoot;
    private string Root => testRoot ?? Application.persistentDataPath;
    public bool Recovered { get; private set; }
    public string Message { get; private set; }
    public NdogSave() { }
#if UNITY_EDITOR
    public NdogSave(string scratch) { testRoot=scratch; }
#endif
    private string PathFor(int slot) => Path.Combine(Root,"ndog-chapter1-"+slot+".json");

    private static string Digest(long rev,string json)
    {
        using (var sha=SHA256.Create())
        {
            string value=rev.ToString(System.Globalization.CultureInfo.InvariantCulture)+"|"+json;
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
        }
    }

    private static NdogProgress Parse(string file,out long sequence,out bool legacy)
    {
        var record=JsonUtility.FromJson<Record>(File.ReadAllText(file));
        if (record==null || record.revision<1 || string.IsNullOrEmpty(record.json) ||
            record.checksum!=Digest(record.revision,record.json))
            throw new InvalidDataException("Invalid save checksum");
        var p=JsonUtility.FromJson<NdogProgress>(record.json);
        if (p==null) throw new InvalidDataException("Missing profile");
        if (p.schema>NdogProgress.Version) throw new NotSupportedException("Newer game version required.");
        legacy=p.schema==2;
        if (legacy) p.UpgradeLegacy();
        if (!p.Valid()) throw new InvalidDataException("Invalid profile fields.");
        sequence=record.revision;
        return p;
    }

    public bool Load(out NdogProgress profile)
    {
        profile=new NdogProgress();
        active=-1; revision=0; cleared=0;
        loaded=true; locked=false; Recovered=false; Message="";
        bool damaged=false;
        for(int i=0;i<2;i++)
        {
            string file=PathFor(i);
            if (!File.Exists(file)) continue;
            try
            {
                var p=Parse(file,out long id,out _);
                if (id<=revision) continue;
                active=i; revision=id; profile=p; cleared=p.completed;
            }
            catch(NotSupportedException)
            {
                locked=true;
                Message="Simpanan berasal dari versi game yang lebih baru.";
                return false;
            }
            catch(Exception ex)
            {
                damaged=true;
                Debug.LogWarning("[Ndog] "+file+" "+ex.Message);
            }
        }
        if (damaged && active<0)
        {
            locked=true;
            Message="Simpanan tidak terbaca. File asli tetap disimpan.";
            return false;
        }
        Recovered=damaged;
        if (Recovered) Message="Progres dipulihkan dari cadangan.";
        return true;
    }

    public bool Commit(NdogProgress p)
    {
        if (p==null || !p.Valid() || locked) return false;
        if (!loaded && !Load(out _)) return false;
        if (p.completed<cleared) return false;
        int slot=active==0 ? 1 : 0;
        string file=PathFor(slot), tmp=file+".tmp";
        try
        {
            Directory.CreateDirectory(Root);
            // Validate again in case another reader has since written a newer snapshot.
            for(int i=0;i<2;i++)
            {
                string path=PathFor(i);
                if (!File.Exists(path)) continue;
                try
                {
                    Parse(path,out long id,out bool old);
                    if (id>revision) return false;
                    if (old)
                    {
                        string backup=path+".v2.bak";
                        if (!File.Exists(backup))
                        {
                            File.Copy(path,backup);
                            Parse(backup,out _,out _);
                        }
                    }
                }
                catch(Exception ex) when ((ex is InvalidDataException || ex is ArgumentException)
                    && i!=active && Recovered)
                {
                    // Keep damaged bytes for inspection before reusing this slot.
                    File.Copy(path,path+".bad-"+Guid.NewGuid().ToString("N"));
                }
            }
            var record=new Record { revision=checked(revision+1),json=JsonUtility.ToJson(p) };
            record.checksum=Digest(record.revision,record.json);
            var bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(record));
            using(var stream=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None))
            {
                stream.Write(bytes,0,bytes.Length);
                stream.Flush(true);
            }
            var check=Parse(tmp,out long verified,out _);
            if (verified!=record.revision || JsonUtility.ToJson(check)!=record.json) return false;
            if (File.Exists(file)) File.Delete(file);
            File.Move(tmp,file);
            active=slot; revision=verified; cleared=p.completed;
            Recovered=false;
            return true;
        }
        catch(Exception ex)
        {
            Debug.LogError("[Ndog] Save failed at "+file+" "+ex.Message);
            return false;
        }
    }
}
