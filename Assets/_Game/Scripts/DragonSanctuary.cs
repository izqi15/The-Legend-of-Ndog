using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections.Generic;

[DisallowMultipleComponent]
public sealed class DragonSanctuary : MonoBehaviour
{
    public bool IsOpen {get; private set;}
    CampJourney camp;
    DragonCompanion ally,display;
    NdogDragon selected;
    int stage,expected;
    bool confirm;
    float prior,ready,burst=-20;
    int lastTick=-1;
    Transform studio;
    Camera lens;
    GameObject root;
    RenderTexture texture;
    Font font;
    RectTransform frame,progress;
    Text wallet,caption,stats,level,skill,training,feedback,chooseText,trainText,subtitle;
    Button choose,train;
    readonly Button[] tabs=new Button[3],forms=new Button[3];
    readonly Text[] names=new Text[3],labels=new Text[3];
    readonly List<Behaviour> paused=new List<Behaviour>();
    readonly List<GameObject> hidden=new List<GameObject>();
    readonly RectTransform[] stars=new RectTransform[18];
    static Color Hex(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
    readonly Color gold=Hex(0xFFD393),paper=Hex(0xFFF4E1),muted=Hex(0xB7CAD1),
        ink=Hex(0x131D30),border=Hex(0x906942),dark=Hex(0x091424);
    static Color Hue(NdogDragon id)=>Hex(id==NdogDragon.Ignis?0xFF9E66:id==NdogDragon.Glacius?0x7DEBFF:0xFFE062);
    static int Unlock(int form)=>form==1?1:form==2?DragonCompanion.YoungLevel:DragonCompanion.AncientLevel;
    NdogProgress Data=>camp.Profile;
    int Actual=>DragonCompanion.StageFor(DragonTraining.Level(Data,selected));

    void Suspend(Behaviour b)
    {
        if(!b || !b.enabled)return;
        paused.Add(b);
        b.enabled=false;
    }

    internal void Open(CampJourney owner,DragonCompanion dragon)
    {
        if(IsOpen || !owner || !owner.InCamp || owner.FirstCamp || owner.Replay ||
            !dragon || !dragon.CanVisitSanctuary || Time.timeScale<=0)return;
        camp=owner;
        ally=dragon;
        prior=Time.timeScale;
        IsOpen=true;
        try
        {
            Time.timeScale=0;
            MobileInput.Reset();
            Suspend(GetComponent<PrototypeSetup>());
            Suspend(GetComponent<CombatSystem>());
            Suspend(GetComponent<DungeonInventory>());
            foreach(var c in GetComponentsInChildren<Canvas>())
            {
                if(!c || c.gameObject==gameObject || !c.gameObject.activeInHierarchy)continue;
                hidden.Add(c.gameObject);
                c.gameObject.SetActive(false);
            }
            if(!root) Build();
            root.SetActive(true);
            Studio();
            Select(ally.Active);
            ready=Time.unscaledTime+.32f;
        }
        catch(System.Exception e)
        {
            Debug.LogException(e);
            Close();
        }
    }
    RectTransform Node(Transform parent,string id,float x,float y,float w,float h)
    {
        var t=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
        t.SetParent(parent,false);
        t.anchorMin=t.anchorMax=t.pivot=new Vector2(.5f,.5f);
        t.anchoredPosition=new Vector2(x,y);
        t.sizeDelta=new Vector2(w,h);
        return t;
    }

    RectTransform Fill(Transform p,float x,float y,float w,float h,Color color,float roll=0)
    {
        var t=Node(p,"Panel",x,y,w,h);
        var img=t.gameObject.AddComponent<Image>();
        img.color=color;
        img.raycastTarget=false;
        t.localRotation=Quaternion.Euler(0,0,roll);
        return t;
    }

    Text Words(Transform p,string value,float x,float y,float w,float h,int size,Color c,bool left=false)
    {
        var t=Node(p,"Teks",x,y,w,h).gameObject.AddComponent<Text>();
        t.font=font;
        t.text=value;
        t.fontStyle=FontStyle.Bold;
        t.color=c;
        t.fontSize=size;
        t.resizeTextForBestFit=true;
        t.resizeTextMinSize=12;
        t.resizeTextMaxSize=size;
        t.alignment=left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
        t.raycastTarget=false;
        return t;
    }

    Button Btn(float x,float y,float w,float h,UnityEngine.Events.UnityAction callback)
    {
        var rim=Fill(frame,x,y,w,h,border);
        var t=Fill(rim,0,0,w-4,h-4,ink);
        var image=t.GetComponent<Image>();
        image.raycastTarget=true;
        var b=t.gameObject.AddComponent<Button>();
        b.navigation=new Navigation{mode=Navigation.Mode.None};
        b.targetGraphic=image;
        b.onClick.AddListener(callback);
        return b;
    }

    void Build()
    {
        font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        root=new GameObject("Suaka Naga",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        root.transform.SetParent(transform,false);
        var canvas=root.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=29000;
        var scale=root.GetComponent<CanvasScaler>();
        scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new Vector2(1200,710);
        scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var veil=Fill(root.transform,0,0,0,0,new Color(.025f,.012f,.045f,.89f));
        veil.anchorMin=Vector2.zero;
        veil.anchorMax=Vector2.one;
        veil.GetComponent<Image>().raycastTarget=true;
        var rim=Fill(veil,0,0,1112,618,border);
        frame=Fill(rim,0,0,1106,612,ink);
        for(int i=-1;i<=1;i+=2)
            for(int j=-1;j<=1;j+=2)
            {
                Fill(frame,544*i,297*j,18,18,gold,45);
                Fill(frame,544*i,297*j,10,10,Hex(0xCD562D),45);
            }
        Words(frame,"SUAKA NAGA",-345,255,350,48,34,gold,true);
        wallet=Words(frame,"",125,255,544,44,21,paper);
        var close=Btn(465,255,115,52,Close);
        Words(close.transform,"Tutup",0,0,105,40,19,paper);
        Fill(frame,0,216,1048,2,border);
        for(int i=0;i<3;i++)
        {
            int index=i;
            tabs[i]=Btn(-351+i*351,166,339,68,()=>Select((NdogDragon)index));
            names[i]=Words(tabs[i].transform,"",0,0,323,55,21,Hue((NdogDragon)i));
            forms[i]=Btn(-444+165*i,-206,155,70,()=>Preview(index+1));
            labels[i]=Words(forms[i].transform,"",0,0,146,58,18,paper);
        }
        Fill(frame,-279,-20,484,268,border);
        var view=Node(frame,"Ruang naga",-279,-20,480,264).gameObject.AddComponent<RawImage>();
        view.raycastTarget=false;
        texture=new RenderTexture(600,330,24,RenderTextureFormat.ARGB32);
        texture.name="Suaka • Pratinjau";
        view.texture=texture;
        caption=Words(frame,"",-279,92,452,32,17,paper);
        subtitle=Words(frame,"",-279,-130,460,32,17,muted);
        for(int i=0;i<stars.Length;i++)
            stars[i]=Fill(frame,-279,-40,4,4,gold,45);
        level=Words(frame,"",246,98,546,38,22,paper);
        Fill(frame,246,66,536,9,dark);
        progress=Fill(frame,-22,66,536,9,gold);
        progress.pivot=new Vector2(0,.5f);
        stats=Words(frame,"",246,34,542,38,21,paper);
        skill=Words(frame,"",246,-6,542,38,20,paper);
        Fill(frame,246,-33,536,1,border);
        training=Words(frame,"",246,-64,542,45,20,gold);
        feedback=Words(frame,"",246,-122,542,64,18,muted);
        choose=Btn(107,-206,257,70,Activate);
        chooseText=Words(choose.transform,"",0,0,239,58,19,paper);
        train=Btn(384,-206,266,70,Train);
        trainText=Words(train.transform,"",0,0,250,58,19,paper);
        Words(frame,"1–3  Naga      A / D  Lihat wujud      G  Jadikan aktif      F  Latih      Esc  Kembali",0,-273,1030,34,18,muted);
    }

    void Studio()
    {
        studio=new GameObject("Suaka • Studio").transform;
        studio.position=new Vector3(0,-450,0);
        var cam=new GameObject("Kamera suaka").transform;
        cam.SetParent(studio,false);
        cam.localPosition=new Vector3(0,1.6f,5);
        cam.LookAt(studio.position);
        lens=cam.gameObject.AddComponent<Camera>();
        lens.orthographic=true;
        lens.orthographicSize=1.52f;
        lens.clearFlags=CameraClearFlags.SolidColor;
        lens.nearClipPlane=.1f;
        lens.farClipPlane=9;
        lens.allowHDR=false;
        if(!texture.IsCreated())texture.Create();
        lens.targetTexture=texture;
        var key=new GameObject("Cahaya suaka").AddComponent<Light>();
        key.transform.SetParent(studio,false);
        key.transform.localPosition=new Vector3(-1.3f,2,2);
        key.type=LightType.Point;
        key.range=6;
        key.intensity=4;
    }

    void Select(NdogDragon id)
    {
        if(!IsOpen || !Data.Owns(id))return;
        selected=id;
        Preview(Actual);
    }

    void Preview(int form)
    {
        if(!IsOpen)return;
        stage=Mathf.Clamp(form,1,3);
        confirm=false;
        expected=DragonTraining.Rank(Data,selected);
        if(display)
        {
            display.gameObject.SetActive(false);
            Destroy(display.gameObject);
        }
        var obj=new GameObject("Pratinjau "+selected);
        obj.transform.SetParent(studio,false);
        display=obj.AddComponent<DragonCompanion>();
        display.CreateDisplay(selected,stage==Actual?DragonTraining.Level(Data,selected):Unlock(stage));
        lens.backgroundColor=selected==NdogDragon.Ignis?Hex(0x341C29):
            selected==NdogDragon.Glacius?Hex(0x0C3047):Hex(0x292241);
        Refresh();
    }

    void Refresh(string notice=null)
    {
        var p=Data;
        int lv=DragonTraining.Level(p,selected);
        int rank=DragonTraining.Rank(p,selected);
        int cost=DragonTraining.Cost(rank);
        bool real=Actual==stage;
        bool max=rank==DragonTraining.Limit;
        int exp=DragonTraining.XP(p,selected),need=80+(lv-1)*40;
        var color=Hue(selected);
        wallet.text="Pendamping   "+ally.Active+"     /     "+p.materials+" Material";
        for(int i=0;i<3;i++)
        {
            var id=(NdogDragon)i;
            bool owned=p.Owns(id);
            tabs[i].interactable=owned;
            tabs[i].image.color=id==selected?Hex(0x344762):dark;
            names[i].text=id+"    "+(owned?(id==ally.Active?"• Aktif":"Lv. "+DragonTraining.Level(p,id)):
                "Terkunci • Level "+(i==1?6:11));
            names[i].color=owned?Hue(id):muted;
            forms[i].image.color=i+1==stage?Hex(0x354761):dark;
            labels[i].color=i+1==stage?color:muted;
            labels[i].text=DragonTraining.Form(i+1)+"\n"+(i+1==Actual?"Saat ini":"Lv. "+Unlock(i+1));
        }
        caption.color=color;
        foreach(var star in stars)star.GetComponent<Image>().color=color;
        caption.text=(real?"WUJUD SAAT INI":"PRATINJAU")+"    /    "+DragonTraining.Form(stage)+" "+selected;
        subtitle.text=Actual==3?"Evolusi terakhir":"Evolusi otomatis pada Lv. "+Unlock(Actual+1);
        level.text=selected+"    Lv. "+lv+"    /    "+(lv>=50?"Level maksimum":"EXP "+exp+" / "+need);
        progress.localScale=new Vector3(lv>=50?1f:Mathf.Clamp01((float)exp/need),1,1);
        progress.GetComponent<Image>().color=color;
        float hp=DragonTraining.HP(Actual,rank);
        float shot=DragonTraining.Shot(ally.fireballDamage,lv,Actual,rank);
        float power=DragonTraining.Skill(ally.skillDamage,lv,Actual,rank);
        stats.text="HP maks "+hp.ToString("0")+"      /      Serangan "+shot.ToString("0.#");
        skill.text=DragonTraining.Ability(selected)+"   "+power.ToString("0.#")+"     /     Jeda "+
            DragonTraining.Cooldown(ally.skillCooldown,Actual).ToString("0.0")+" dtk";
        training.text="Latihan "+rank+" / 3    •    "+(max?"Maksimum":"Biaya "+cost+" Material");
        feedback.color=notice!=null?gold:muted;
        feedback.text=notice??(!real?"Hanya tampilan. Statistik tetap sesuai level asli.\nPilih wujud saat ini untuk melatih atau mengganti.":
            max?"Latihan selesai. Evolusi tetap mengikuti level naga.":
            p.materials<cost?"Perlu "+(cost-p.materials)+" Material lagi. Cari di dungeon.":
            confirm?"Gunakan "+cost+" Material untuk melatih "+selected+"?\nTekan lagi untuk konfirmasi atau pilih wujud untuk batal.":
            "HP maks +5    /    Serangan +1    /    Skill +2\nLatihan tidak mengubah EXP atau evolusi.");
        train.interactable=real && !max && p.materials>=cost;
        train.image.color=Hex(0xA14423);
        trainText.text=!real?"Pratinjau":max?"Latihan maksimal":p.materials<cost?"Material kurang":
            confirm?"Konfirmasi latihan":"Latih "+selected;
        lastTick=-1;
        SyncChoice();
    }

    void SyncChoice()
    {
        int tick=Mathf.CeilToInt(ally.SwitchRemaining*10f);
        if(tick==lastTick)return;
        lastTick=tick;
        bool active=selected==ally.Active;
        choose.interactable=!active && tick==0 && stage==Actual;
        choose.image.color=Hex(0x21635F);
        chooseText.text=active?"Pendamping aktif":tick>0?"Jeda "+(tick*.1f).ToString("0.0")+" dtk":"Jadikan aktif";
    }

    void Activate()
    {
        if(!IsOpen || !choose.interactable || Time.unscaledTime<ready)return;
        confirm=false;
        ready=Time.unscaledTime+.32f;
        Refresh(ally.ChooseAtSanctuary(selected)?selected+" sekarang mendampingimu.":"Belum bisa berganti. Periksa jeda dan penyimpanan.");
    }

    void Train()
    {
        if(!IsOpen || !train.interactable || Time.unscaledTime<ready)return;
        ready=Time.unscaledTime+.35f;
        if(!confirm){confirm=true;Refresh();return;}
        confirm=false;
        if(camp.Train(selected,expected,out string message))burst=Time.unscaledTime;
        expected=DragonTraining.Rank(Data,selected);
        Refresh(message);
    }

    void Update()
    {
        if(!IsOpen)return;
        if(!ally || !camp){Close();return;}
        float t=Time.unscaledTime;
        if(display)display.DisplayFrame(t);
        SyncChoice();
        float pulse=Mathf.Clamp01(1-(t-burst)/.9f);
        for(int i=0;i<stars.Length;i++)
        {
            float a=i*2.4f+t*.4f;
            float u=Mathf.Repeat(i*.618f+t*.18f,1);
            var point=stars[i];
            point.anchoredPosition=new Vector2(-279+Mathf.Cos(a)*(164+40*u),-114+u*184);
            point.localScale=Vector3.one*Mathf.Sin(u*Mathf.PI)*(.8f+pulse*2);
        }
        var k=Keyboard.current;
        if(k==null)return;
        if(k.escapeKey.wasPressedThisFrame)
        {
            if(confirm){confirm=false;Refresh();}
            else Close();
        }
        else if(k.digit1Key.wasPressedThisFrame)Select(NdogDragon.Ignis);
        else if(k.digit2Key.wasPressedThisFrame)Select(NdogDragon.Glacius);
        else if(k.digit3Key.wasPressedThisFrame)Select(NdogDragon.Voltra);
        else if(k.aKey.wasPressedThisFrame)Preview(stage==1?3:stage-1);
        else if(k.dKey.wasPressedThisFrame)Preview(stage==3?1:stage+1);
        else if(k.fKey.wasPressedThisFrame)Train();
        else if(k.gKey.wasPressedThisFrame)Activate();
    }

    void Close()
    {
        if(!IsOpen)return;
        IsOpen=false;
        if(root)root.SetActive(false);
        if(lens){lens.enabled=false;lens.targetTexture=null;}
        if(studio){studio.gameObject.SetActive(false);Destroy(studio.gameObject);}
        display=null;
        if(texture)texture.Release();
        foreach(var b in paused)if(b)b.enabled=true;
        paused.Clear();
        foreach(var go in hidden)if(go)go.SetActive(true);
        hidden.Clear();
        Time.timeScale=prior;
        MobileInput.Reset();
        if(camp && camp.isActiveAndEnabled)camp.LeftCampPanel();
    }
    void OnDisable()=>Close();
    void OnDestroy()
    {
        if(texture)Destroy(texture);
        if(root)Destroy(root);
    }
}
