#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Read-only preview. No scene changes and no runtime debug controls.
public sealed class RelicGallery : EditorWindow
{
    const string Path="Tools/The Legend of Ndog/Easter Eggs/";
    int level;
    Texture2D art;

    [MenuItem(Path+"Galeri dan lokasi")]
    static void OpenGallery()
    {
        var window=GetWindow<RelicGallery>("Jejak lama");
        window.minSize=new Vector2(455,448);
        window.Show();
    }
    void OnDisable()
    {
        if(art)DestroyImmediate(art);
        art=null;
    }
    void OnGUI()
    {
        GUILayout.Space(10);
        GUILayout.Label("THE LEGEND OF NDOG   /   JEJAK LAMA",EditorStyles.boldLabel);
        int choice=EditorGUILayout.IntSlider("Camp 0   /   Level",level,0,20);
        if(!art || choice!=level)
        {
            if(art)DestroyImmediate(art);
            level=choice;
            art=NdogRelics.Preview(level);
            art.hideFlags=HideFlags.HideAndDontSave;
        }
        var site=NdogRelics.Locate(level);
        GUILayout.Label(level==0?"Ember Camp":ChapterOne.For(level).Name,EditorStyles.boldLabel);
        var box=GUILayoutUtility.GetRect(384,224,GUILayout.ExpandWidth(true));
        GUI.DrawTexture(box,art,ScaleMode.ScaleToFit);
        GUILayout.Space(8);
        GUILayout.Label(site.Line,EditorStyles.wordWrappedLabel);
        var read=site.At;
        read.y=0;
        read.z-=level==0?1.1f:2f;
        GUILayout.Label($"Titik baca    X {read.x:F2}     Z {read.z:F2}",EditorStyles.boldLabel);
        GUILayout.Label("Berhenti sejenak di titik baca dalam Play Mode.");
        if(GUILayout.Button("Periksa 21 lokasi"))CheckSites();
    }

    [MenuItem(Path+"Tes 21 lokasi")]
    public static void CheckSites()
    {
        var unique=new HashSet<string>();
        var types=new HashSet<NdogRelics.Kind>();
        for(int i=0;i<=20;i++)
        {
            var site=NdogRelics.Locate(i);
            if(string.IsNullOrWhiteSpace(site.Line) || !unique.Add(site.Line))
                throw new System.InvalidOperationException("Teks kosong atau berulang di lokasi "+i);
            types.Add(site.Art);
            if(i==0)continue;
            var stage=ChapterOne.For(i);
            var p=site.At-2*Vector3.forward;
            float r=stage.HalfWidth;
            float cut=i==3?5:stage.IsBoss?7:3;
            bool Inside(float x,float z)
            {
                float dx=Mathf.Abs(p.x-x),dz=Mathf.Abs(p.z-z);
                return dx<r-.55f && dz<r-.55f && dx+dz<2*r-cut-.8f;
            }
            if(!Inside(0,stage.CenterZ) && (stage.IsBoss || !Inside(stage.NextRoom.X,stage.NextRoom.Z)))
                throw new System.InvalidOperationException("Titik baca di luar lantai level "+i);
        }
        if(types.Count!=3)throw new System.InvalidOperationException("Periksa ragam ukiran.");
        Debug.Log("Jejak lama • 21 pesan unik, 3 jenis ukiran dan 20 titik baca di dalam poligon dungeon. Cek tampilan di Play Mode.");
    }
}
#endif
