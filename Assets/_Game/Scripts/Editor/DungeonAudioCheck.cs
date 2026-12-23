#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System;
using System.Collections.Generic;

public sealed class DungeonAudioCheck : AssetPostprocessor
{
const string Root="Assets/_Game/Resources/NdogDungeon/";

    // Keep long stereo loops out of the decompressed SFX pool on mobile.
    void OnPreprocessAudio()
    {
        if(!assetPath.StartsWith(Root,StringComparison.Ordinal))return;
        var importer=(AudioImporter)assetImporter;
        var settings=importer.defaultSampleSettings;
        string name=System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool music=name=="Siege";
        for(int i=1;i<=4;i++)music|=name==DungeonAudio.Track(i);
        settings.loadType=music?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat=AudioCompressionFormat.Vorbis;
        settings.quality=music ? .75f : .65f;
        importer.defaultSampleSettings=settings;
    }

    [MenuItem("Tools/The Legend of Ndog/Audio/Cek 20 klip dungeon")]
    public static void Run()
    {
        var names=new HashSet<string>();
        for(int i=1;i<=20;i++)
        {
            var stage=ChapterOne.For(i);
            string name=stage.IsBoss?"Siege":DungeonAudio.Track(stage.ChapterNumber);
            if(name!=(i%5==0?"Siege":DungeonAudio.Track((i-1)/5+1)))
                throw new InvalidOperationException("Periksa musik level "+i);
            names.Add(name);
        }
        if(names.Count!=5)throw new InvalidOperationException("Periksa lima tema.");
        foreach(var key in Enum.GetNames(typeof(DungeonCue)))names.Add(key);
        foreach(string name in names)
        {
            var clip=Resources.Load<AudioClip>("NdogDungeon/"+name);
            if(!clip || clip.length<=0 || AssetDatabase.GetAssetPath(clip)!=Root+name+".ogg")
                throw new InvalidOperationException("Periksa "+Root+name+".ogg");
            if(clip.length>30 && clip.loadType!=AudioClipLoadType.Streaming)
                Debug.LogWarning("Reimport untuk mengaktifkan Streaming pada "+name);
        }
        Debug.Log("[Ndog] "+names.Count+" klip ditemukan. Pemetaan level 1–20 lulus.");
    }
}
#endif
