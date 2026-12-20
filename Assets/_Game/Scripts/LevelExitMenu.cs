using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// Dedicated overlay after SaveClear. All buttons use the existing UI event system.
[DisallowMultipleComponent]
public sealed class LevelExitMenu : MonoBehaviour
{
    public bool Chosen {get; private set;}
    public bool Advance {get; private set;}
    private bool retryOnly;
    private float acceptAt;
    private GameObject root;
    private Font font;
    private readonly Color gold=new Color32(255,202,112,255);
    private readonly Color ink=new Color32(26,18,29,255);

    RectTransform Rect(Transform parent,string id,float x,float y,float width,float height)
    {
        var r=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;
        r.anchoredPosition=new Vector2(x,y);
        r.sizeDelta=new Vector2(width,height);
        return r;
    }

    RectTransform Plate(Transform parent,string id,float x,float y,float w,float h,Color color)
    {
        var r=Rect(parent,id,x,y,w,h);
        r.gameObject.AddComponent<Image>().color=color;
        return r;
    }

    void Line(Transform parent,string words,float y,float w,float h,int size,Color color)
    {
        var t=Rect(parent,"Teks",0,y,w,h).gameObject.AddComponent<Text>();
        t.font=font;
        t.fontStyle=FontStyle.Bold;
        t.text=words;
        t.alignment=TextAnchor.MiddleCenter;
        t.fontSize=size;
        t.resizeTextForBestFit=true;
        t.resizeTextMinSize=13;
        t.resizeTextMaxSize=size;
        t.color=color;
        t.raycastTarget=false;
    }

    void Option(Transform parent,string caption,float x,bool next)
    {
        var r=Plate(parent,"Pilihan",x,-118,310,72,gold);
        var face=Plate(r,"Tombol",0,0,306,68,next?new Color32(165,61,24,255):new Color32(58,42,53,255));
        var b=face.gameObject.AddComponent<Button>();
        b.targetGraphic=face.GetComponent<Image>();
        b.onClick.AddListener(()=>Choose(next));
        Line(face,caption,0,292,54,24,Color.white);
    }

    RectTransform Open(bool retry)
    {
        Chosen=Advance=false;
        retryOnly=retry;
        acceptAt=Time.unscaledTime+.35f;
        if(root) Destroy(root);
        font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        root=new GameObject("Hasil perjalanan",typeof(RectTransform),typeof(Canvas),
            typeof(CanvasScaler),typeof(GraphicRaycaster));
        root.transform.SetParent(transform,false);
        var canvas=root.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=31000;
        var scaler=root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1120,640);
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var veil=Plate(root.transform,"Latar",0,0,0,0,new Color(0.025f,.012f,.035f,.86f));
        veil.anchorMin=Vector2.zero;
        veil.anchorMax=Vector2.one;
        var edge=Plate(veil,"Bingkai",0,0,766,394,gold);
        return Plate(edge,"Panel",0,0,758,386,ink);
    }

    public void Show(ChapterOne stage,bool pending)
    {
        var card=Open(false);
        var next=ChapterOne.For(stage.Number+1);
        Line(card,"PROGRES TERSIMPAN",147,680,36,20,gold);
        Line(card,"LEVEL "+stage.Number+" SELESAI",84,684,74,49,Color.white);
        Line(card,"Berikutnya   /   "+next.Name,20,692,50,26,gold);
        Line(card,pending?"Peti bisa diambil di api unggun sampai level baru selesai."
            :"Kamu bisa menyiapkan perlengkapan di Ember Camp.",-34,685,48,20,Color.white);
        Option(card,"[F] Lanjut ke level "+next.Number,-166,true);
        Option(card,"[G] Ke Ember Camp",166,false);
    }

    public void ShowRetry()
    {
        var card=Open(true);
        Line(card,"Gagal menyimpan akhir cerita",74,680,68,36,gold);
        Line(card,"Periksa ruang penyimpanan, lalu coba lagi.",0,690,60,22,Color.white);
        Option(card,"[F] Coba lagi",0,true);
    }

    void Update()
    {
        var k=Keyboard.current;
        if(!root || Chosen || k==null) return;
        if(k.fKey.wasPressedThisFrame) Choose(true);
        else if(!retryOnly && k.gKey.wasPressedThisFrame) Choose(false);
    }

    void Choose(bool next)
    {
        if(Chosen || Time.unscaledTime<acceptAt) return;
        Chosen=true;
        Advance=next;
        root.SetActive(false);
    }
}
