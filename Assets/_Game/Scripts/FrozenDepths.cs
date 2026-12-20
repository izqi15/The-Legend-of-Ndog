using UnityEngine;
using System.Collections.Generic;

[DisallowMultipleComponent]
public sealed class FrozenDepths : MonoBehaviour
{
    private Transform world, hero, egg, seal, water, ripple;
    private HealthSystem hp;
    private CombatSystem combat;
    private DragonCompanion dragon;
    private DungeonPuzzleSystem puzzle;
    private readonly List<Material> materials=new List<Material>();
    private Material deep, cyan, white, glacier;
    private readonly Transform[] sheets=new Transform[10];
    private readonly Transform[] snow=new Transform[80];
    private bool found, hatch, freezing;
    private float clock, messageUntil, hatchAt, freezeAt;
    private string message;
    private ChapterOne stage;
    private float Shore => stage.Shore;
    private bool lakeReady,lit;
    private Transform flame,beacon;
    private Vector3 torchAt;
    private bool FireStep => stage.NeedsTorch && !lit && stage.ReadyForTorch(lakeReady);
    private bool Guardian => stage.Number==7;
    public bool HasObjective => !found || (!Solved && !freezing && combat.Remaining==0);
    public Color Marker => FireStep ? new Color(1,.65f,.12f) : Color.cyan;
    private Vector3 nest=new Vector3(0,0,5);
    public bool Solved => stage.ElementsComplete(lakeReady,lit);
    public Vector3 Objective => world.TransformPoint(!found ? nest :
        FireStep ? torchAt : new Vector3(0,0,Shore));
    public string Goal
    {
        get
        {
            if(stage.Cryomor) return puzzle.Victory ? "Cryomor kalah" : "Kalahkan Cryomor";
            if(!found) return "Dekati telur biru di utara";
            if(hatch) return "Glacius menetas";
            if(combat.FirstRoomLeft>0) return "Kalahkan penjaga ruang 1";
            if(combat.Remaining>0) return "Bersihkan ruang 2 di timur";
            if(Solved) return "Masuki gerbang "+stage.Heading;
            if(hero.position.z<stage.NextRoom.Z-10) return "Seberangi jembatan utara";
            if(freezing) return "Air mulai membeku...";
            return FireStep ? "Nyalakan obor dengan Ignis" : "Bekukan air dengan Glacius";
        }
    }
    public string Detail
    {
        get
        {
            if(!found) return "Ikuti penanda biru";
            if(combat.Remaining>0) return "Musuh tersisa  "+combat.Remaining;
            if(Solved) return combat.HasLoot ? "Ambil loot sebelum keluar" : "Jalur terbuka";
            if(FireStep) return dragon.Active==NdogDragon.Ignis ? "Hadap obor lalu E / IGNIS" : "1 / GANTI  -  pilih Ignis";
            return dragon.Active==NdogDragon.Glacius ? "Hadap air lalu E / GLACIUS" : "2 / GANTI  -  pilih Glacius";
        }
    }

    private Material Mat(Color c,float glow=0)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color=c;
        m.SetFloat("_Smoothness",.68f);
        if(glow>0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",c*glow);
        }
        materials.Add(m);
        return m;
    }

    private Transform Piece(string id,Vector3 at,Vector3 size,Material mat,
        PrimitiveType type=PrimitiveType.Cube, Transform parent=null)
    {
        var g=GameObject.CreatePrimitive(type);
        g.name=id;
        g.transform.SetParent(parent ? parent : world,false);
        g.transform.localPosition=at;
        g.transform.localScale=size;
        var col=g.GetComponent<Collider>();
        if(col){ col.enabled=false; Destroy(col); }
        g.GetComponent<Renderer>().sharedMaterial=mat;
        return g.transform;
    }

    private void Prism(float x,float z,float height,float lean)
    {
        var p=Piece("Glacier",new Vector3(x,height*.37f,z),
            new Vector3(.65f,height,.65f),glacier);
        p.localRotation=Quaternion.Euler(8,45,lean);
        Piece("Ice tip",new Vector3(0,.5f,0),new Vector3(.75f,.09f,.75f),
            cyan,PrimitiveType.Cube,p).localRotation=Quaternion.Euler(0,45,0);
    }

    public void Build(Transform root)
    {
        world=root;
        stage=GetComponent<CampJourney>().Stage;
        deep=Mat(new Color(.055f,.18f,.31f));
        cyan=Mat(new Color(.14f,.8f,1f),1.1f);
        white=Mat(new Color(.8f,.95f,1f),.32f);
        glacier=Mat(new Color(.23f,.68f,.92f),.21f);
        var abyss=Mat(new Color(.035f,.087f,.19f),.12f);
        Piece("Abyss",new Vector3(0,-5,22),new Vector3(130,.2f,125),abyss);
        var rnd=new System.Random(601);
        if(stage.Cryomor) BuildArena();
        else if(Guardian) BuildCanyon();
        else BuildPass(rnd);
        BuildSnow();
        if(stage.Number==6) BuildNest();
        if(stage.NeedsTorch)
        {
            BuildBrazier();
            for(int z=17;z<stage.NextRoom.Z-10;z+=3)
            {
                float x=stage.BridgeHalfWidth-.18f;
                foreach(int sign in new[]{-1,1})
                {
                    Piece("Bridge beacon",new Vector3(sign*x,.55f,z),new Vector3(.35f,1.1f,.35f),deep);
                    Piece("Guide crystal",new Vector3(sign*x,1.34f,z),Vector3.one*.41f,
                        stage.Number==8 ? flame.GetComponent<Renderer>().sharedMaterial : cyan)
                        .localRotation=Quaternion.Euler(45,0,45);
                }
            }
        }
        if(stage.HasLake) BuildLake();
    }

    private void BuildArena()
    {
        // Leave the full combat floor free of obstacles.
        for(int i=0;i<32;i++)
        {
            float a=Mathf.PI*i/16f;
            float x=18.3f*Mathf.Sin(a),z=10+18.3f*Mathf.Cos(a);
            float h=z<1 ? 1.15f : 4+i%4;
            Piece("Basalt fang",new Vector3(x,(h-5)*.5f,z),new Vector3(3.35f,h+5,3.35f),deep)
                .localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
            Prism(x,z,h*1.4f,Mathf.Sin(a)*12);
            var mark=Piece("Crown rune",new Vector3(10*Mathf.Sin(a),.06f,10+10*Mathf.Cos(a)),
                new Vector3(i%4==0?1.45f:.78f,.018f,.105f),i%4==0?cyan:glacier);
            mark.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
        }
    }

    private void BuildCanyon()
    {
        foreach(int side in new[]{-1,1})
        {
            for(int i=-3;i<=15;i++)
            {
                float x=i*3;
                float z=6+side*(x>10 && x<24 ? 5.5f : 12.5f);
                float h=side<0 ? 1 : 4+i%3;
                Piece("Ravine",new Vector3(x,(h-5)*.5f,z),new Vector3(3,h+5,3),deep)
                    .localRotation=Quaternion.Euler(0,i*17,0);
                Prism(x,z,h*1.45f,side*12);
            }
            for(int i=0;i<6;i++)
                Prism(11+i*2.35f,6+side*3.45f,1.2f,side*12);
        }
    }

    private void BuildPass(System.Random rnd)
    {
        for(int sign=-1;sign<=1;sign+=2)
        {
            for(int i=0;i<19;i++)
            {
                float z=-4+i*2.85f;
                float x=(z>16 && z<stage.NextRoom.Z-10 ? 6 : 12)+(float)rnd.NextDouble()*3;
                float h=4.5f+(float)rnd.NextDouble()*5;
                var spire=Piece("Glacial cliff",new Vector3(sign*x,h*.5f-5,z),
                    new Vector3(3.5f,h,3.5f),deep);
                spire.localRotation=Quaternion.Euler(0,i*23,sign*5);
                Piece("Snow cap",new Vector3(0,.5f,0),new Vector3(1.02f,.035f,1.02f),
                    white,PrimitiveType.Cube,spire);
            }
            foreach(float z in new float[]{0,7,12,29,36,42})
            {
                Prism(sign*9,z,3.2f,sign*14);
                Prism(sign*8.5f,z+.5f,1.8f,-sign*16);
            }
            for(int i=0;i<4;i++) Prism(sign*3.1f,17+i*2.6f,1.1f,sign*7);
        }
    }

    private void BuildSnow()
    {
        for(int i=0;i<snow.Length;i++)
        {
            snow[i]=Piece("Snow",new Vector3(0,0,0),Vector3.one*(.025f+.009f*(i%4)),white);
            snow[i].localRotation=Quaternion.Euler(0,i*6,45);
        }
    }

    private void BuildNest()
    {
        Piece("Nest",nest+Vector3.up*.12f,new Vector3(2,.1f,2),deep,PrimitiveType.Cylinder);
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4;
            Piece("Shell shard",nest+new Vector3(.86f*Mathf.Sin(a),.27f,.86f*Mathf.Cos(a)),
                new Vector3(.2f,.36f,.2f),cyan).localRotation=Quaternion.Euler(0,i*45,22);
        }
        egg=Piece("Glacius egg",nest+Vector3.up,new Vector3(1.03f,1.42f,1.03f),glacier,PrimitiveType.Sphere);
        for(int i=-1;i<=1;i++)
            Piece("Ice band",Vector3.up*i*.155f,new Vector3(i==0?1.03f:.97f,.026f,i==0?1.03f:.97f),
                i==0?white:cyan,PrimitiveType.Cylinder,egg);
        Piece("Star",new Vector3(0,0,-.5f),new Vector3(.22f,.16f,.08f),cyan,PrimitiveType.Cube,egg)
            .localRotation=Quaternion.Euler(0,0,45);
        var beacon=egg.gameObject.AddComponent<Light>();
        beacon.range=4; beacon.color=Color.cyan; beacon.intensity=2.7f; beacon.shadows=LightShadows.None;
    }

    private void BuildBrazier()
    {
        torchAt=new Vector3(stage.Number==8 ? 3.6f : -4.2f,0,stage.NextRoom.Z+(stage.Number==8 ? -6 : 5.25f));
        var bronze=Mat(new Color(.62f,.29f,.085f));
        var fire=Mat(new Color(1,.42f,.045f),2.8f);
        Piece("Brazier base",torchAt+Vector3.up*.22f,new Vector3(1.45f,.2f,1.45f),deep,PrimitiveType.Cylinder);
        Piece("Brazier shaft",torchAt+Vector3.up*.78f,new Vector3(.54f,.62f,.54f),bronze,PrimitiveType.Cylinder);
        Piece("Bowl",torchAt+Vector3.up*1.42f,new Vector3(1.26f,.16f,1.26f),deep,PrimitiveType.Cylinder);
        Piece("Golden rim",torchAt+Vector3.up*1.57f,new Vector3(1.34f,.055f,1.34f),bronze,PrimitiveType.Cylinder);
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.PI/6;
            Piece("Sun sigil",torchAt+new Vector3(1.16f*Mathf.Sin(a),.07f,1.16f*Mathf.Cos(a)),
                new Vector3(.1f,.026f,.39f),fire).localRotation=Quaternion.Euler(0,i*30,0);
        }
        beacon=Piece("Fire seal",torchAt+Vector3.up*2.1f,Vector3.one*.36f,fire);
        flame=Piece("Flame",torchAt+Vector3.up*2,new Vector3(.67f,1.25f,.67f),fire,PrimitiveType.Sphere);
        var lamp=flame.gameObject.AddComponent<Light>();
        lamp.range=6; lamp.color=new Color(1,.46f,.1f); lamp.intensity=5; lamp.shadows=LightShadows.None;
        flame.gameObject.SetActive(false);
    }

    private void BuildLake()
    {
        water=Piece("Dark meltwater",new Vector3(0,.07f,stage.NextRoom.Z),new Vector3(20,.04f,6),
            Mat(new Color(.025f,.32f,.57f),.25f));
        ripple=Piece("Waterline",new Vector3(0,.108f,Shore),new Vector3(19.8f,.015f,.11f),cyan);
        seal=new GameObject("Unstable ice").transform;
        seal.SetParent(world,false);
        seal.localPosition=new Vector3(0,0,Shore);
        var stop=seal.gameObject.AddComponent<BoxCollider>();
        stop.size=new Vector3(26,7,.25f);
        stop.center=Vector3.up*3;
        for(int i=-9;i<=9;i++)
            Piece("Rime",new Vector3(i,.27f,0),new Vector3(.83f,.75f,.4f),glacier,
                PrimitiveType.Cube,seal).localRotation=Quaternion.Euler(0,0,i*31);
        for(int i=0;i<sheets.Length;i++)
        {
            sheets[i]=Piece("Frozen path",new Vector3(0,.102f,Shore+.3f+i*.6f),new Vector3(20,.08f,.594f),
                i%3==0?white:glacier);
            sheets[i].gameObject.SetActive(false);
        }
    }

    public void Bind(Transform target)
    {
        hero=target;
        hp=hero.GetComponent<HealthSystem>();
        combat=GetComponent<CombatSystem>();
        dragon=GetComponent<DragonCompanion>();
        puzzle=GetComponent<DungeonPuzzleSystem>();
        dragon.ElementCast+=Cast;
        found=combat.HasDragon(NdogDragon.Glacius);
        if(egg) egg.gameObject.SetActive(!found);
        if(Guardian) Say("Lorong Gema  /  Kalahkan Orc dan Cave Bat di kedua ruangan.",4);
        if(stage.Number==8) Say("Bara di Balik Salju  /  Bersihkan ruang pertama. Api dahulu, lalu Es.",4);
        if(stage.Number==9) Say("Ambang Takhta Beku  /  Taklukkan penjaga. Es dahulu, lalu Api.",4);
        if(Camera.main)
        {
            Camera.main.clearFlags=CameraClearFlags.SolidColor;
            Camera.main.backgroundColor=new Color(.04f,.095f,.18f);
        }
    }

    private void Say(string value,float seconds)
    {
        message=value;
        messageUntil=clock+seconds;
    }

    private void Cast(NdogDragon id,Vector3 origin,Vector3 facing,float reach,float angle)
    {
        if(Solved || freezing || !found || combat.Remaining!=0 || puzzle.LevelCompleted) return;
        var p=world.InverseTransformPoint(origin);
        if(!stage.HasLake) return;
        if(FireStep)
        {
            Vector3 delta=torchAt-p;
            delta.y=0;
            if(delta.magnitude>reach) { Say("Dekati penanda emas di ruang kedua.",2); return; }
            if(id!=NdogDragon.Ignis) { Say("Pilih Ignis dan arahkan Fire Breath ke obor.",2); return; }
            if(Vector3.Angle(world.InverseTransformDirection(facing),delta)>angle*.5f)
            { Say("Hadap ke mangkuk perunggu.",2); return; }
            lit=true;
            beacon.gameObject.SetActive(false);
            flame.gameObject.SetActive(true);
            Say(Solved ? "Kedua segel terbuka." : "Obor menyala. Gunakan Glacius di tepi air.",3);
            return;
        }
        if(!stage.ReadyForIce(lit) || lakeReady) return;
        if(p.z<Shore-reach || p.z>Shore+.3f || Mathf.Abs(p.x)>10) return;
        if(id!=NdogDragon.Glacius) { Say("Pilih Glacius dengan 2 atau GANTI.",2); return; }
        var dir=world.InverseTransformDirection(facing);
        dir.y=0;
        if(dir.sqrMagnitude<.01f || Vector3.Angle(dir,Vector3.forward)>angle*.5f)
        { Say("Hadap utara ke arah air sebelum memakai Frost Wave.",2); return; }
        freezing=true;
        freezeAt=clock;
        ripple.gameObject.SetActive(false);
    }

    private bool Playing => hero && hp && !hp.IsDead && puzzle && puzzle.isActiveAndEnabled &&
        !puzzle.LevelCompleted && Time.timeScale>0;
    private void Update()
    {
        if(!Playing) return;
        clock+=Time.deltaTime;
        var local=world.InverseTransformPoint(hero.position);
        for(int i=0;i<snow.Length;i++)
            snow[i].localPosition=local+new Vector3((i*17.35f)%28-14+Mathf.Sin(clock*.8f+i),
                7-Mathf.Repeat(i*.643f+clock*(.75f+i%3*.18f),7),i*7.831f%23-10);
        if(!found && egg)
        {
            egg.localPosition=nest+Vector3.up*(1.15f+.1f*Mathf.Sin(clock*3));
            if((local-nest).sqrMagnitude<6.25f && combat.ReceiveDragonEgg(NdogDragon.Glacius))
            {
                found=hatch=true;
                hatchAt=clock;
                Say("Keeper  —  Glacius! Aku bisa merasakan dinginnya es di sayapmu.",3);
            }
        }
        if(hatch)
        {
            float u=Mathf.Clamp01((clock-hatchAt)/.85f);
            egg.localRotation=Quaternion.Euler(0,0,Mathf.Sin(u*30)*15);
            egg.localScale=new Vector3(1,1.4f,1)*(1-u*u);
            if(u>=1 && egg.gameObject.activeSelf)
            {
                egg.gameObject.SetActive(false);
                if(dragon.Active==NdogDragon.Ignis) dragon.TrySwitch(NdogDragon.Glacius);
            }
            if(clock-hatchAt>=3.1f)
            {
                hatch=false;
                combat.BeginEncounter();
                lesson.Begin(dragon,NdogDragon.Glacius);
            }
        }
        if(beacon && !lit)
        {
            beacon.localRotation=Quaternion.Euler(45,clock*90,45);
            beacon.localPosition=torchAt+Vector3.up*(2.16f+.12f*Mathf.Sin(clock*3));
        }
        if(lit) flame.localScale=new Vector3(.69f,1.28f+.15f*Mathf.Sin(clock*12),.69f);
        if(!stage.HasLake || lakeReady) return;
        if(!freezing)
            ripple.localPosition=new Vector3(0,.11f,Shore+Mathf.Repeat(clock,2)*3);
        if(!freezing) return;
        float front=(clock-freezeAt)*10;
        for(int i=0;i<sheets.Length;i++)
        {
            float k=Mathf.Clamp01(front-i);
            sheets[i].gameObject.SetActive(k>0);
            sheets[i].localScale=new Vector3(20*k,.08f,.594f);
        }
        if(front>=10)
        {
            freezing=false;
            lakeReady=true;
            seal.gameObject.SetActive(false);
            water.gameObject.SetActive(false);
            Say(Solved ? "Jalur es terbuka. Masuki gerbang utara." : "Seberangi es dan nyalakan obor dengan Ignis.",3);
        }
    }

    private readonly SwitchLesson lesson=new SwitchLesson();
    private void OnGUI()
    {
        if(!Playing) return;
        if(clock>=messageUntil || string.IsNullOrEmpty(message))
        {
            if(!Solved) lesson.Draw(combat.Remaining==0);
            return;
        }
        var old=GUI.color;
        float w=Mathf.Min(650,Screen.width*.63f);
        Rect box=new Rect((Screen.width-w)/2,Screen.height*.24f,w,68);
        GUI.color=new Color(.03f,.1f,.2f,.93f);
        GUI.DrawTexture(box,Texture2D.whiteTexture);
        GUI.color=Color.white;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true,
            fontStyle=FontStyle.Bold,fontSize=Mathf.Clamp((int)(w/34),12,19)};
        style.normal.textColor=new Color(.73f,.97f,1);
        GUI.Label(box,message,style);
        GUI.color=old;
    }

    private void OnDestroy()
    {
        if(dragon) dragon.ElementCast-=Cast;
        foreach(var mat in materials) if(mat) Destroy(mat);
    }
}
