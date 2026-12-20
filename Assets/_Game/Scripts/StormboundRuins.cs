using UnityEngine;
using System.Collections.Generic;

// Reusable geometry. All runtime materials belong to the current dungeon.
internal sealed class StormArt
{
    private readonly List<Material> owned=new List<Material>();
    public readonly Material stone, slate, brass, gold, violet, ember, frost, light;
    public StormArt()
    {
        stone=Make(new Color(.115f,.09f,.19f));
        slate=Make(new Color(.29f,.25f,.4f));
        brass=Make(new Color(.72f,.43f,.12f));
        gold=Make(new Color(1,.74f,.12f),1.75f);
        violet=Make(new Color(.47f,.22f,1),1.65f);
        ember=Make(new Color(1,.19f,.023f),2);
        frost=Make(new Color(.16f,.75f,1),.86f);
        light=Make(new Color(1,.94f,.61f),2.4f);
    }
    public Material Make(Color c,float power=0)
    {
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        owned.Add(mat);
        mat.color=c;
        mat.SetFloat("_Smoothness",.34f);
        if(power>0)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",c*power);
        }
        return mat;
    }
    public Transform Pivot(Transform parent,string id,Vector3 at)
    {
        var t=new GameObject(id).transform;
        t.SetParent(parent,false);
        t.localPosition=at;
        return t;
    }
    public Transform Shape(Transform parent,string id,Vector3 at,Vector3 size,Material mat,
        PrimitiveType type=PrimitiveType.Cube,float roll=0,float pitch=0)
    {
        var obj=GameObject.CreatePrimitive(type);
        obj.name=id;
        var t=obj.transform;
        t.SetParent(parent,false);
        t.localPosition=at;
        t.localScale=size;
        t.localRotation=Quaternion.Euler(pitch,0,roll);
        var col=obj.GetComponent<Collider>();
        col.enabled=false;
        Object.Destroy(col);
        var renderer=obj.GetComponent<Renderer>();
        renderer.sharedMaterial=mat;
        if(size.y<.1f) renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }
    public LineRenderer Line(Transform root,string id,Material mat,int n,float width)
    {
        var l=Pivot(root,id,Vector3.zero).gameObject.AddComponent<LineRenderer>();
        l.positionCount=n;
        l.useWorldSpace=false;
        l.widthMultiplier=width;
        l.sharedMaterial=mat;
        l.receiveShadows=false;
        l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return l;
    }
    public LineRenderer Ring(Transform parent,Vector3 center,float radius,Material mat,float width=.06f)
    {
        var l=Line(parent,"Runic ring",mat,48,width);
        l.transform.localPosition=center;
        l.loop=true;
        for(int i=0;i<48;i++)
        {
            float a=i*Mathf.PI/24;
            l.SetPosition(i,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius);
        }
        return l;
    }
    public void Dispose()
    {
        foreach(var m in owned) if(m) Object.Destroy(m);
        owned.Clear();
    }
}

[DisallowMultipleComponent]
public sealed class StormboundRuins : MonoBehaviour
{
    private StormArt art;
    private ChapterOne stage;
    private Transform world,hero,egg,torch,orb,water,fence;
    private CombatSystem combat;
    private DragonCompanion ally;
    private HealthSystem hp;
    private DungeonPuzzleSystem puzzle;
    private readonly Transform[] ice=new Transform[8];
    private readonly LineRenderer[] arcs=new LineRenderer[4];
    private readonly Vector3[] ends=new Vector3[4];
    private readonly Vector3 nest=new Vector3(0,0,5);
    private Vector3 flameAt,bank,socket;
    private bool acquired,hatching,freezing;
    private int seals;
    private float time,until,crack,freezeStart;
    private string caption;
    private Light pulse;
    private LineRenderer targetRing;
    private Material wet;
    private bool NeedsFire => stage.OpensWith(seals,NdogDragon.Ignis);
    private bool NeedsFrost => stage.OpensWith(seals,NdogDragon.Glacius);
    private bool NeedsBolt => stage.OpensWith(seals,NdogDragon.Voltra);
    public bool Solved => seals==stage.SealCount;
    public bool MarkTarget => !acquired || (!Solved && combat.Remaining==0 && !freezing);
    public Color Marker => !acquired ? Color.yellow : NeedsFire ? new Color(1,.27f,.04f) :
        NeedsFrost ? Color.cyan : Color.yellow;
    public Vector3 Target => world.TransformPoint(!acquired ? nest : NeedsFire ? flameAt :
        NeedsFrost ? bank : socket);
    public string Goal
    {
        get
        {
            if(stage.Malgrath) return puzzle.Victory ? "Malgrath kalah" : "Kalahkan Malgrath";
            if(stage.IsBoss) return puzzle.Victory?"Voltazar kalah":"Kalahkan Voltazar";
            if(!acquired) return "Dekati telur emas di utara";
            if(hatching) return "Voltra menetas";
            if(combat.FirstRoomLeft>0) return "Kalahkan penjaga ruang 1";
            if(combat.Remaining>0) return "Bersihkan ruang "+stage.Heading;
            if(Solved) return "Masuki gerbang "+stage.Heading;
            if(freezing) return "Air mulai membeku";
            if(NeedsFire) return "1 / Nyalakan obor";
            if(NeedsFrost) return "2 / Bekukan genangan";
            if(stage.Triple && Mathf.Abs(hero.position.x)<21) return "Seberangi jembatan "+stage.Heading;
            return "Aktifkan inti petir";
        }
    }
    public string Detail
    {
        get
        {
            if(!acquired) return "Ikuti penanda emas";
            if(hatching) return "Voltra / Naga Petir";
            if(combat.Remaining>0) return "Musuh tersisa   "+combat.Remaining;
            if(Solved) return combat.HasLoot ? "Ambil loot sebelum keluar" : "Jalur terbuka";
            if(freezing) return "Tunggu hingga es terbentuk";
            var id=NeedsFire?NdogDragon.Ignis:NeedsFrost?NdogDragon.Glacius:NdogDragon.Voltra;
            if(ally.Active!=id) return ((int)id+1)+" / GANTI   Pilih "+id;
            if(id==NdogDragon.Voltra) return "Tahan E / VOLTRA, bidik, lepas";
            return "Hadap sasaran   E / "+id.ToString().ToUpperInvariant();
        }
    }

    public void Build(Transform root,ChapterOne data)
    {
        world=root;
        stage=data;
        art=new StormArt();
        if(stage.Abyss) gameObject.AddComponent<AbyssScenery>().Build(root,stage,art);
        art.Shape(world,"Cloud sea",new Vector3(0,-9,20),new Vector3(210,.1f,205),
            art.Make(new Color(.042f,.024f,.085f),.18f));
        if(stage.IsBoss)
        {
            for(int i=0;i<18;i++)
            {
                float a=i*Mathf.PI/9;
                Vector3 at=new Vector3(Mathf.Cos(a)*18,0,10+Mathf.Sin(a)*18);
                Pillar(at,at.z<2?1.1f:3.5f+i%4,i%3==0);
            }
            for(int i=0;i<3;i++)
                art.Ring(world,new Vector3(0,.084f,10),4.3f+i*4,art.brass,.082f);
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI/8;
                art.Shape(world,"Compass tooth",new Vector3(11*Mathf.Sin(a),.078f,10+11*Mathf.Cos(a)),
                    new Vector3(.25f,.04f,1.8f),art.brass).localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
            }
            return;
        }
        Ruin(new Vector3(0,0,6));
        Ruin(new Vector3(stage.NextRoom.X,0,stage.NextRoom.Z));
        if(stage.Triple) Ruin(new Vector3(stage.Spire.X,0,stage.Spire.Z));
        if(stage.Number==11)
        {
            art.Ring(world,nest+Vector3.up*.11f,1.65f,art.gold);
            art.Shape(world,"Nest",nest+Vector3.up*.16f,new Vector3(2,.14f,2),art.stone,PrimitiveType.Cylinder);
            egg=art.Shape(world,"Voltra egg",nest+Vector3.up*1.15f,new Vector3(1.15f,1.55f,1.15f),art.brass,PrimitiveType.Sphere);
            for(int i=-1;i<=1;i++)
                art.Shape(egg,"Charge band",Vector3.up*i*.17f,new Vector3(i==0?1.03f:.96f,.027f,i==0?1.03f:.96f),
                    i==0?art.gold:art.violet,PrimitiveType.Cylinder);
            art.Shape(egg,"Seal",new Vector3(0,0,-.51f),new Vector3(.22f,.16f,.09f),art.light,PrimitiveType.Cube,45);
        }
        if(stage.Triple) BuildTrial();
        if(stage.SealCount>0) BuildRelay();
    }

    private void Ruin(Vector3 center)
    {
        for(int i=0;i<4;i++)
        {
            float sx=i%2==0?-1:1,sz=i<2?-1:1;
            var at=center+new Vector3(sx*9.4f,0,sz*9.4f);
            Pillar(at,sz<0?1.45f:4.3f+i*.4f,true);
            var block=art.Shape(world,"Fallen arch",at+new Vector3(-sx*2,-1.4f,sz*1.2f),
                new Vector3(3.5f,2.4f,1.35f),art.slate);
            block.localRotation=Quaternion.Euler(12,i*23,sx*19);
            for(int j=0;j<3;j++)
                art.Shape(world,"Floating rubble",at+new Vector3(sx*(j+1),-2+j,sz*2),
                    Vector3.one*(.55f+j*.21f),art.stone,PrimitiveType.Cube,30*j,40);
        }
        art.Ring(world,center+Vector3.up*.085f,6.7f,art.brass,.085f);
        art.Ring(world,center+Vector3.up*.087f,6.3f,art.slate,.14f);
    }

    private void Pillar(Vector3 at,float h,bool energized)
    {
        art.Shape(world,"Broken basalt",at+Vector3.up*(h*.5f-2.5f),new Vector3(1.65f,h+5,1.65f),art.stone);
        art.Shape(world,"Gilded cap",at+Vector3.up*h,new Vector3(1.97f,.32f,1.97f),art.brass);
        art.Shape(world,"Inscription",at+new Vector3(0,h*.48f,-.84f),new Vector3(.18f,h*.74f,.04f),
            energized?art.violet:art.brass);
        if(energized)
            art.Shape(world,"Charged stone",at+Vector3.up*(h+1.05f),Vector3.one*.88f,art.violet,PrimitiveType.Cube,45,32);
    }

    private void BuildTrial()
    {
        int z=stage.NextRoom.Z;
        flameAt=new Vector3(-stage.Turn*3,0,z-6.5f);
        bank=new Vector3(0,0,z-4);
        art.Ring(world,flameAt+Vector3.up*.1f,1.22f,art.ember,.11f);
        art.Shape(world,"Torch",flameAt+Vector3.up*.77f,new Vector3(.66f,1.5f,.66f),art.brass);
        art.Shape(world,"Basin",flameAt+Vector3.up*1.54f,new Vector3(1.52f,.19f,1.52f),art.stone,PrimitiveType.Cylinder);
        torch=art.Shape(world,"Flame",flameAt+Vector3.up*2.17f,new Vector3(.81f,1.4f,.81f),art.ember,PrimitiveType.Sphere);
        torch.gameObject.SetActive(false);
        wet=art.Make(new Color(.08f,.31f,.5f),.2f);
        water=art.Shape(world,"Flooded gallery",bank+new Vector3(0,.09f,2.5f),new Vector3(20,.055f,5),wet);
        fence=art.Pivot(world,"Flood barrier",bank);
        var stop=fence.gameObject.AddComponent<BoxCollider>();
        stop.center=Vector3.up*3;
        stop.size=new Vector3(26,7,.22f);
        for(int i=-9;i<=9;i++)
            art.Shape(fence,"Surge",new Vector3(i,.16f,0),new Vector3(.86f,.18f,.22f),art.frost);
        for(int i=0;i<ice.Length;i++)
        {
            ice[i]=art.Shape(world,"Ice sheet",bank+new Vector3(0,.11f,(i+.5f)*5f/8),
                new Vector3(20,.09f,.617f),i%2==0?art.frost:art.light);
            ice[i].gameObject.SetActive(false);
        }
    }

    private void BuildRelay()
    {
        socket=stage.Triple ? new Vector3(stage.Spire.X,0,stage.Spire.Z) :
            new Vector3(0,0,stage.NextRoom.Z);
        art.Shape(world,"Induction dais",socket+Vector3.up*.15f,new Vector3(3,.11f,3),art.stone,PrimitiveType.Cylinder);
        art.Ring(world,socket+Vector3.up*.31f,1.26f,art.gold,.11f);
        orb=art.Shape(world,"Storm core",socket+Vector3.up*1.35f,Vector3.one*.86f,art.gold,PrimitiveType.Cube,45);
        pulse=orb.gameObject.AddComponent<Light>();
        pulse.range=5;
        pulse.shadows=LightShadows.None;
        pulse.color=new Color(1,.69f,.19f);
        for(int i=0;i<4;i++)
        {
            float a=i*Mathf.PI*.5f;
            Vector3 at=socket+new Vector3(Mathf.Sin(a)*1.88f,0,Mathf.Cos(a)*1.88f);
            art.Shape(world,"Conductor",at+Vector3.up*.53f,new Vector3(.41f,1.08f,.41f),art.brass);
            ends[i]=at+Vector3.up*1.18f;
            art.Shape(world,"Terminal",ends[i],Vector3.one*.33f,art.violet,PrimitiveType.Cube,45);
            arcs[i]=art.Line(world,"Static",art.light,7,.032f);
        }
        targetRing=art.Ring(world,socket,1.9f,art.light);
    }

    public void Bind(Transform target)
    {
        hero=target;
        hp=hero.GetComponent<HealthSystem>();
        combat=GetComponent<CombatSystem>();
        ally=GetComponent<DragonCompanion>();
        puzzle=GetComponent<DungeonPuzzleSystem>();
        acquired=combat.HasDragon(NdogDragon.Voltra);
        if(egg) egg.gameObject.SetActive(!acquired);
        ally.ElementCast+=Cast;
        if(Camera.main)
        {
            Camera.main.clearFlags=CameraClearFlags.SolidColor;
            Camera.main.backgroundColor=stage.Abyss ? new Color(.034f,.008f,.052f) : new Color(.05f,.03f,.12f);
        }
        if(stage.Number==11) Say(acquired?"Kalahkan penjaga, lalu aktifkan inti emas.":"Cari telur emas di tengah reruntuhan.",4);
        if(stage.Abyss && !stage.IsBoss && !stage.Triple) Say(stage.Name+"  /  Bersihkan dua ruang menuju "+stage.Heading+".",4);
        if(stage.Number==12) Say("Galeri Guntur  /  Bersihkan dua ruangan. Jembatan menuju barat.",4);
        if(stage.Triple) Say(stage.Name+"  /  Kalahkan penjaga. Buka segel Api, Es, lalu Petir.",4);
    }

    private bool Playing => hero && hp && !hp.IsDead && puzzle && puzzle.isActiveAndEnabled &&
        !puzzle.LevelCompleted && Time.timeScale>0;
    private bool CanSolve => Playing && acquired && !hatching && combat.Remaining==0 && !Solved && !freezing;
    private void Say(string words,float duration=2.6f){caption=words;until=time+duration;}

    public static bool InCone(Vector3 from,Vector3 forward,Vector3 target,float reach,float angle)
    {
        var delta=target-from;
        if(Mathf.Abs(delta.y)>2.5f) return false;
        delta.y=forward.y=0;
        return delta.sqrMagnitude<=reach*reach && (delta.sqrMagnitude<.16f ||
            (forward.sqrMagnitude>.01f && Vector3.Angle(forward,delta)<=angle*.5f));
    }
    public bool CanAim(Vector3 from,Vector3 forward,float reach,float angle) =>
        CanSolve && NeedsBolt && InCone(from,forward,Target,reach,angle);

    public void LightningHit(Vector3 point,Vector3 from,Vector3 forward,float reach,float angle)
    {
        if(!CanAim(from,forward,reach,angle) || ally.Active!=NdogDragon.Voltra) return;
        var d=point-Target;
        d.y=0;
        if(d.sqrMagnitude>1.9f*1.9f) return;
        seals++;
        orb.GetComponent<Renderer>().sharedMaterial=art.light;
        Say("Inti terisi. Gerbang "+stage.Heading+" terbuka.");
    }

    private void Cast(NdogDragon id,Vector3 origin,Vector3 forward,float reach,float angle)
    {
        if(!CanSolve) return;
        if(!stage.OpensWith(seals,id)) {Say(Detail);return;}
        if(NeedsBolt)
        {
            if(!CanAim(origin,forward,reach,angle)) Say("Dekati inti emas dan hadap ke arahnya.");
            return;
        }
        if(NeedsFire)
        {
            if(!InCone(origin,forward,Target,reach,angle)) {Say("Dekati obor merah dan arahkan api ke mangkuk.");return;}
            seals++;
            torch.gameObject.SetActive(true);
            Say("Api menyala. Pilih Glacius dan bekukan air di utara.");
            return;
        }
        var p=world.InverseTransformPoint(origin);
        var dir=world.InverseTransformDirection(forward);
        if(p.z>bank.z+.3f || Mathf.Abs(p.x)>10 ||
            !InCone(p,dir,new Vector3(p.x,0,bank.z),reach,angle))
        {Say("Dekati tepi air dan hadap utara.");return;}
        freezing=true;
        freezeStart=time;
    }

    private void Update()
    {
        if(!Playing) return;
        time+=Time.deltaTime;
        if(!acquired && egg)
        {
            egg.localPosition=nest+Vector3.up*(1.17f+.14f*Mathf.Sin(time*3));
            egg.localRotation=Quaternion.Euler(0,0,6*Mathf.Sin(time*5));
            if((hero.position-world.TransformPoint(nest)).sqrMagnitude<6.25f && combat.ReceiveDragonEgg(NdogDragon.Voltra))
            {
                acquired=hatching=true;
                crack=time;
                Say("Keeper — Ada kilat di balik cangkang ini… Voltra, kau dengar aku?",3);
            }
        }
        if(hatching)
        {
            float t=Mathf.Clamp01((time-crack)/1.15f);
            egg.localRotation=Quaternion.Euler(0,0,20*Mathf.Sin(t*33));
            egg.localScale=new Vector3(1.15f,1.55f,1.15f)*(1-t*t);
            if(t>=1)
            {
                egg.gameObject.SetActive(false);
                if(ally.Active!=NdogDragon.Voltra) ally.TrySwitch(NdogDragon.Voltra);
                if(time-crack>=3.2f && ally.Active==NdogDragon.Voltra)
                {
                    hatching=false;
                    combat.BeginEncounter();
                    lesson.Begin(ally,NdogDragon.Voltra);
                }
            }
        }
        if(torch && torch.gameObject.activeSelf)
            torch.localScale=new Vector3(.81f,1.43f+.16f*Mathf.Sin(13*time),.81f);
        if(freezing)
        {
            float edge=(time-freezeStart)*9;
            for(int i=0;i<8;i++)
            {
                float t=Mathf.Clamp01(edge-i);
                ice[i].gameObject.SetActive(t>0);
                ice[i].localScale=new Vector3(t*20,.09f,.614f);
            }
            if(edge>=8)
            {
                seals++;
                freezing=false;
                fence.gameObject.SetActive(false);
                water.gameObject.SetActive(false);
                Say("Jalur terbuka. Pergi ke "+stage.Heading+" dan cari inti emas.",3);
            }
        }
        if(!orb) return;
        orb.localRotation=Quaternion.Euler(35,time*75,45);
        orb.localPosition=socket+Vector3.up*(1.42f+.16f*Mathf.Sin(time*3));
        pulse.intensity=Solved?4:1.7f+.5f*Mathf.Sin(time*7);
        targetRing.enabled=MarkTarget;
        if(MarkTarget) targetRing.transform.position=Target+Vector3.up*.14f;
        int tick=Mathf.FloorToInt(time*16);
        for(int i=0;i<4;i++)
        {
            for(int j=0;j<=6;j++)
            {
                Vector3 point=Vector3.Lerp(orb.localPosition,ends[i],j/6f);
                if(j>0 && j<6) point.y+=Mathf.Sin(i*31+tick*7+j*12.3f)*.17f;
                arcs[i].SetPosition(j,point);
            }
        }
    }

    private readonly SwitchLesson lesson=new SwitchLesson();
    private void OnGUI()
    {
        if(!Playing) return;
        if(time>=until || string.IsNullOrEmpty(caption))
        {
            if(!Solved) lesson.Draw(combat.Remaining==0);
            return;
        }
        Color old=GUI.color;
        float w=Mathf.Min(680,Screen.width*.6f);
        var box=new Rect((Screen.width-w)*.5f,Screen.height*.23f,w,66);
        GUI.color=new Color(.065f,.043f,.14f,.94f);
        GUI.DrawTexture(box,Texture2D.whiteTexture);
        GUI.color=Color.white;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true,
            fontStyle=FontStyle.Bold,fontSize=Mathf.Clamp((int)(w/34),12,19)};
        style.normal.textColor=new Color(1,.84f,.43f);
        GUI.Label(box,caption,style);
        GUI.color=old;
    }
    private void OnDestroy()
    {
        if(ally) ally.ElementCast-=Cast;
        art?.Dispose();
    }
}
