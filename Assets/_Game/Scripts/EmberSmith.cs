using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// Camp-only interface. The preview is a copy of the visual hierarchy, never the player.
[DisallowMultipleComponent]
public sealed class EmberSmith : MonoBehaviour
{
    public bool IsOpen { get; private set; }
    CampJourney camp;
    CombatSystem combat;
    Transform hero,copy,studio;
    Camera portrait;
    RenderTexture texture;
    RectTransform frame;
    GameObject root;
    Font font;
    Text wallet,heading,compare,cost,info,actionLabel,caption;
    Button action;
    readonly Button[] tabs=new Button[2],cards=new Button[4];
    readonly Text[] ranks=new Text[4],slots=new Text[2];
    readonly List<Behaviour> paused=new List<Behaviour>();
    readonly List<GameObject> hidden=new List<GameObject>();
    readonly RectTransform[] sparks=new RectTransform[22];
    static Color Hex(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
    readonly Color gold=Hex(0xFFCA71),paper=Hex(0xFFF0D5),muted=Hex(0xCCB4A3),
        ink=Hex(0x1D1824),hot=Hex(0xAC411B),border=Hex(0x996039),dark=Hex(0x15131E);
    bool armor,confirm;
    int selected;
    float speed,lockUntil,impact=-100,spin;
    AudioSource clang;
    AudioClip tone;

    void PausePart(Behaviour b)
    {
        if(!b || !b.enabled)return;
        paused.Add(b);
        b.enabled=false;
    }

    internal void Show(CampJourney owner,CombatSystem battle,Transform player,bool openArmor)
    {
        if(IsOpen || !owner || !owner.InCamp || owner.FirstCamp || owner.Replay || Time.timeScale<=0)return;
        camp=owner;
        combat=battle;
        hero=player;
        var hip=hero.Find("Keeper");
        if(!hip)return;
        speed=Time.timeScale;
        IsOpen=true;
        try
        {
            Time.timeScale=0;
            MobileInput.Reset();
            PausePart(GetComponent<PrototypeSetup>());
            PausePart(combat);
            PausePart(GetComponent<DragonCompanion>());
            PausePart(GetComponent<DungeonInventory>());
            foreach(var c in GetComponentsInChildren<Canvas>())
            {
                if(!c || c.gameObject==gameObject || !c.gameObject.activeInHierarchy)continue;
                hidden.Add(c.gameObject);
                c.gameObject.SetActive(false);
            }
            if(!root) Build();
            root.SetActive(true);
            Preview(hip);
            SelectSlot(openArmor);
            lockUntil=Time.unscaledTime+.3f;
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
        root=new GameObject("Bengkel Bara",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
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
                Fill(frame,544*i,297*j,10,10,hot,45);
            }
        Words(frame,"BENGKEL BARA",-342,256,366,54,35,gold,true);
        wallet=Words(frame,"",170,256,508,48,23,paper);
        var close=Btn(482,256,90,54,Close);
        Words(close.transform,"Tutup",0,0,82,42,19,paper);
        Fill(frame,0,211,1046,2,border);
        Fill(frame,-330,-31,392,436,border);
        var view=Node(frame,"Pratinjau",-330,-31,388,432).gameObject.AddComponent<RawImage>();
        view.raycastTarget=false;
        texture=new RenderTexture(388,432,24,RenderTextureFormat.ARGB32);
        texture.name="Keeper • Bengkel";
        view.texture=texture;
        Words(frame,"PRATINJAU   /   THE NDOG KEEPER",-330,157,372,32,16,muted);
        caption=Words(frame,"",-330,-220,374,36,19,gold);
        Words(frame,"Ketuk slot untuk mengganti perlengkapan",-330,-273,400,34,16,muted);
        for(int i=0;i<2;i++)
        {
            int index=i;
            tabs[i]=Btn(48+i*323,145,310,80,()=>SelectSlot(index==1));
            slots[i]=Words(tabs[i].transform,"",20,0,238,69,22,paper);
            var icon=tabs[i].transform;
            if(i==0)
            {
                Fill(icon,-112,5,9,39,paper,-32);
                Fill(icon,-122,-9,26,5,gold,-32);
                Fill(icon,-126,-16,5,12,gold,-32);
            }
            else
            {
                Fill(icon,-112,1,29,29,gold,45);
                Fill(icon,-112,1,19,19,hot,45);
                Fill(icon,-112,1,8,8,paper,45);
            }
        }
        for(int i=0;i<4;i++)
        {
            int rank=i;
            cards[i]=Btn(-33+162*i,47,148,79,()=>SelectRank(rank));
            ranks[i]=Words(cards[i].transform,"",0,0,142,70,19,paper);
        }
        heading=Words(frame,"",210,-25,632,39,26,gold);
        compare=Words(frame,"",210,-71,634,42,24,paper);
        cost=Words(frame,"",210,-116,630,38,20,muted);
        info=Words(frame,"",210,-157,640,38,18,paper);
        action=Btn(210,-215,620,65,Confirm);
        actionLabel=Words(action.transform,"",0,0,595,54,23,paper);
        Words(frame,"1 / 2  Slot       A / D  Tingkat       F  Pilih       Esc  Kembali",210,-273,642,30,16,muted);
        for(int i=0;i<sparks.Length;i++)
        {
            sparks[i]=Fill(frame,0,0,4+i%3,8,i%3==0?paper:gold,45);
            sparks[i].gameObject.SetActive(false);
        }
    }

    void Preview(Transform hip)
    {
        studio=new GameObject("Pratinjau bengkel").transform;
        studio.position=new Vector3(0,-400,0);
        copy=Instantiate(hip,studio,false);
        copy.localPosition=Vector3.up*.79f;
        var grip=copy.Find("Weapon socket/Keeper Sword");
        if(grip) grip.localRotation=Quaternion.Euler(18,0,-27);
        var cam=new GameObject("Kamera perlengkapan").transform;
        cam.SetParent(studio,false);
        cam.localPosition=new Vector3(0,1.32f,5);
        cam.localRotation=Quaternion.Euler(3,180,0);
        portrait=cam.gameObject.AddComponent<Camera>();
        portrait.orthographic=true;
        portrait.orthographicSize=1.62f;
        portrait.clearFlags=CameraClearFlags.SolidColor;
        portrait.backgroundColor=Hex(0x35202A);
        portrait.nearClipPlane=.15f;
        portrait.farClipPlane=9;
        portrait.allowHDR=false;
        if(!texture.IsCreated())texture.Create();
        portrait.targetTexture=texture;
        var fire=new GameObject("Cahaya tempa").AddComponent<Light>();
        fire.transform.SetParent(studio,false);
        fire.transform.localPosition=new Vector3(1.4f,2.4f,2);
        fire.type=LightType.Point;
        fire.range=5;
        fire.intensity=4;
        fire.color=new Color(1,.81f,.56f);
        var plinth=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        plinth.transform.SetParent(studio,false);
        plinth.transform.localPosition=Vector3.down*.075f;
        plinth.transform.localScale=new Vector3(1.7f,.07f,1.7f);
        plinth.GetComponent<Collider>().enabled=false;
        var belt=copy.Find("Belt");
        if(belt) plinth.GetComponent<Renderer>().sharedMaterial=belt.GetComponent<Renderer>().sharedMaterial;
    }

    void SelectSlot(bool chooseArmor)
    {
        armor=chooseArmor;
        int owned=KeeperGear.Owned(camp.Profile,armor);
        SelectRank(owned<KeeperGear.MaxRank?owned+1:owned);
    }

    void SelectRank(int rank)
    {
        selected=Mathf.Clamp(rank,0,KeeperGear.MaxRank);
        confirm=false;
        Refresh();
    }

    void Refresh(string notice=null)
    {
        var p=camp.Profile;
        int blade=KeeperGear.Worn(p,false),plate=KeeperGear.Worn(p,true);
        int owned=KeeperGear.Owned(p,armor);
        int active=armor?plate:blade;
        bool forge=selected>owned;
        int nextBlade=armor?blade:selected,nextArmor=armor?selected:plate;
        wallet.text=p.gold+" Gold      /      "+p.materials+" Material";
        caption.text="Pedang +"+nextBlade+"      Zirah +"+nextArmor;
        KeeperGear.Dress(copy,nextBlade,nextArmor);
        for(int i=0;i<2;i++)
        {
            slots[i].text=(i==0?"Pedang +"+blade:"Zirah +"+plate)+"  •  Dipakai";
            tabs[i].image.color=(i==1)==armor?hot:dark;
        }
        for(int i=0;i<4;i++)
        {
            cards[i].image.color=i==selected?Hex(0x714125):dark;
            ranks[i].color=i==selected?gold:i>owned+1?muted:paper;
            ranks[i].text="+"+i+"\n"+(i==active?"Terpasang":i<=owned?"Dimiliki":i==owned+1?"Bisa ditempa":"Terkunci");
        }
        heading.text=KeeperGear.Name(armor,selected)+"  +"+selected;
        float current=armor?KeeperGear.Health(combat.playerMaxHealth,active):KeeperGear.Attack(combat.attackDamage,combat.KeeperLevel,active);
        float next=armor?KeeperGear.Health(combat.playerMaxHealth,selected):KeeperGear.Attack(combat.attackDamage,combat.KeeperLevel,selected);
        compare.text=(armor?"HP maksimum":"Serangan")+"    "+current.ToString("0")+"   >   "+next.ToString("0")+
            "     ("+(next-current).ToString("+0;-0;0")+")";
        bool allowed=KeeperGear.Prepare(p,armor,selected,out _,out string reason);
        cost.text=forge ? "Biaya    "+KeeperGear.GoldCost(selected)+" Gold    /    "+KeeperGear.MaterialCost(selected)+" Material"
            : "Sudah dimiliki   /   Bebas biaya";
        info.text=notice??(!allowed?reason:confirm?"Tekan lagi untuk menyetujui biaya. Esc untuk batal.":
            forge?"Setelah ditempa, perlengkapan langsung dipasang.":"Tingkat sebelumnya tetap bisa dipasang lagi.");
        info.color=notice!=null?gold:!allowed && selected!=active?Hex(0xFF9970):muted;
        action.interactable=allowed;
        action.image.color=allowed?hot:dark;
        actionLabel.text=allowed?(confirm?"Konfirmasi tempa":reason):
            selected==active?(active==3?"Tingkat maksimum":"Terpasang"):selected>owned+1?"Terkunci":"Bahan belum cukup";
    }

    void Confirm()
    {
        if(!IsOpen || Time.unscaledTime<lockUntil || !action.interactable)return;
        bool craft=selected>KeeperGear.Owned(camp.Profile,armor);
        lockUntil=Time.unscaledTime+.35f;
        if(craft && !confirm)
        {
            confirm=true;
            Refresh();
            return;
        }
        confirm=false;
        bool ok=camp.CommitGear(armor,selected,out string notice);
        Refresh(notice);
        if(ok && craft)
        {
            impact=Time.unscaledTime;
            Strike();
        }
    }

    void Strike()
    {
        if(!clang)
        {
            clang=gameObject.AddComponent<AudioSource>();
            clang.playOnAwake=false;
            clang.spatialBlend=0;
            const int rate=22050;
            var data=new float[rate/2];
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate;
                data[i]=Mathf.Min(1,t*800)*(.45f*Mathf.Sin(2*Mathf.PI*740*t)*Mathf.Exp(-11*t)+
                    .22f*Mathf.Sin(2*Mathf.PI*1949*t)*Mathf.Exp(-23*t)+
                    .28f*Mathf.Sin(2*Mathf.PI*135*t)*Mathf.Exp(-49*t));
            }
            tone=AudioClip.Create("Denting palu",data.Length,1,rate,false);
            tone.SetData(data,0);
        }
        clang.PlayOneShot(tone,.32f*NdogMainMenu.EffectVolume);
    }

    void Update()
    {
        if(!IsOpen)return;
        if(!camp || !hero){Close();return;}
        float t=Time.unscaledTime-impact;
        spin+=Time.unscaledDeltaTime;
        copy.localRotation=Quaternion.Euler(0,22*Mathf.Sin(spin*.92f)-8,0);
        if(t<.85f)
        {
            for(int i=0;i<sparks.Length;i++)
            {
                float u=t*(1.25f+.09f*(i%6));
                var spark=sparks[i];
                spark.gameObject.SetActive(u<=1);
                float angle=i*2.4f;
                spark.anchoredPosition=new Vector2(-330+Mathf.Cos(angle)*150*u,
                    -22+Mathf.Sin(angle)*135*u+136*u-185*u*u);
                spark.localScale=Vector3.one*Mathf.Max(0,1-u*u);
            }
        }
        else if(sparks[0].gameObject.activeSelf)
            foreach(var spark in sparks)spark.gameObject.SetActive(false);
        var k=Keyboard.current;
        if(k==null)return;
        if(k.escapeKey.wasPressedThisFrame)
        {
            if(confirm) SelectRank(selected);
            else Close();
        }
        else if(k.digit1Key.wasPressedThisFrame) SelectSlot(false);
        else if(k.digit2Key.wasPressedThisFrame) SelectSlot(true);
        else if(k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame)SelectRank(selected-1);
        else if(k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame)SelectRank(selected+1);
        else if(k.fKey.wasPressedThisFrame)Confirm();
    }

    void Close()
    {
        if(!IsOpen)return;
        IsOpen=false;
        confirm=false;
        impact=-100;
        if(root)root.SetActive(false);
        if(portrait){portrait.enabled=false;portrait.targetTexture=null;}
        if(studio){studio.gameObject.SetActive(false);Destroy(studio.gameObject);}
        if(texture)texture.Release();
        foreach(var spark in sparks)if(spark)spark.gameObject.SetActive(false);
        foreach(var b in paused) if(b)b.enabled=true;
        paused.Clear();
        foreach(var go in hidden)if(go)go.SetActive(true);
        hidden.Clear();
        Time.timeScale=speed;
        MobileInput.Reset();
        if(camp && camp.isActiveAndEnabled)camp.LeftForge();
    }
    void OnDisable()=>Close();
    void OnDestroy()
    {
        if(texture)Destroy(texture);
        if(tone)Destroy(tone);
        if(root)Destroy(root);
    }
}
