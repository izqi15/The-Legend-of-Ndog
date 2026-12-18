using UnityEngine;
using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;

// One local profile. Each successful write contains a whole snapshot, never a reward delta.
[Serializable]
public sealed class NdogProgress
{
    public int schema = 2;
    public int completed;
    public bool fireCleared => completed == ChapterOne.Last;
    public int keeperLevel = 1, keeperXP, ignisLevel = 1, ignisXP;
    public int gold, materials, potions, blade, armor;

    public NdogProgress Copy() => (NdogProgress)MemberwiseClone();

    public bool Valid()
    {
        return schema == 2 && completed >= 1 && completed <= ChapterOne.Last &&
            ValidLevel(keeperLevel, keeperXP, 100, 50) &&
            ValidLevel(ignisLevel, ignisXP, 80, 40) &&
            gold >= 0 && materials >= 0 && potions >= 0 &&
            blade >= 0 && blade <= 3 && armor >= 0 && armor <= 3;
    }

    private static bool ValidLevel(int lv, int xp, int start, int step)
    {
        return lv >= 1 && lv <= 50 && xp >= 0 &&
            (lv == 50 ? xp == 0 : xp < start + step * (lv - 1));
    }
}

public sealed class NdogSave
{
    [Serializable]
    private sealed class Record
    {
        public long revision;
        public string json, checksum;
    }

    private long revision;
    private int active = -1;
    private bool locked;
    private readonly string testRoot;
    private string Root => testRoot ?? Application.persistentDataPath;
    public NdogSave() { }
#if UNITY_EDITOR
    public NdogSave(string scratch) { testRoot = scratch; }
#endif
    private string PathFor(int slot) => Path.Combine(Root,
        "ndog-chapter1-" + slot + ".json");

    private static string Digest(long rev, string json)
    {
        using (var sha = SHA256.Create())
        {
            string value = rev.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + json;
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
        }
    }

    private static NdogProgress Parse(string file, out long sequence)
    {
        var record = JsonUtility.FromJson<Record>(File.ReadAllText(file));
        if (record == null || record.revision < 1 || string.IsNullOrEmpty(record.json) ||
            record.checksum != Digest(record.revision, record.json))
            throw new InvalidDataException("Invalid save checksum");
        NdogProgress p = JsonUtility.FromJson<NdogProgress>(record.json);
        if (p == null || !p.Valid()) throw new InvalidDataException("Invalid profile or version");
        sequence = record.revision;
        return p;
    }

    public bool Load(out NdogProgress profile)
    {
        profile = new NdogProgress();
        bool found = false;
        active = -1;
        revision = 0;
        for (int slot = 0; slot < 2; slot++)
        {
            string path = PathFor(slot);
            if (!File.Exists(path)) continue;
            found = true;
            try
            {
                NdogProgress candidate = Parse(path, out long id);
                if (id <= revision) continue;
                active = slot;
                revision = id;
                profile = candidate;
            }
            catch (Exception e) { Debug.LogWarning("[Ndog] " + path + " " + e.Message); }
        }
        locked = found && active < 0;
        return !locked;
    }

    public bool Commit(NdogProgress p)
    {
        if (locked || !p.Valid()) return false;
        int slot = active == 0 ? 1 : 0;
        string path = PathFor(slot);
        string temp = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Root);
            var record = new Record { revision = checked(revision + 1), json = JsonUtility.ToJson(p) };
            record.checksum = Digest(record.revision, record.json);
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(record));
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            Parse(temp, out long id);
            if (id != record.revision) return false;
            // Only replace the older slot. The latest valid file stays readable throughout.
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
            active = slot;
            revision = id;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("[Ndog] Save failed at " + path + " " + e.Message);
            return false;
        }
    }
}
