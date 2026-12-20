using UnityEngine;

[RequireComponent(typeof(HealthSystem)), DisallowMultipleComponent]
public sealed class MalgrathBoss : DungeonEnemy
{
    public float maxHP=3200f, speed=4.8f;
    public float smashDamage=31, voidDamage=23;
    public override HealthSystem Health => hp;
    public enum Pattern { Hammer, Crown, Rift, Meteors }
    enum Mode { Seek, Windup, Impact, Rest, Dead }
    HealthSystem hp,keeper;
    DragonCompanion ally;
    Transform hero,arena,body,arm,head,fx;
    Transform[] feet=new Transform[2], blades=new Transform[6];
    LineRenderer[] lines=new LineRenderer[6];
    Vector3[] points=new Vector3[6];
    StormArt art;
    Material plate,scar,red;
    Pattern pattern;
    Mode mode;
    int turn, count;
    float clock, timer=1.3f, age, flash, gait, duration;
    bool rage;
    const float Inner=3.3f, Outer=8.8f, Width=1.15f;
    static Vector3 Flat(Vector3 p) { p.y=0; return p; }

    public static MalgrathBoss Spawn(Transform parent, Transform player)
    {
        var go=new GameObject("Malgrath | Warden of the Abyss");
        go.transform.SetParent(parent,false);
        go.transform.localPosition=new Vector3(0,.055f,16);
        go.transform.localRotation=Quaternion.Euler(0,180,0);
        var b=go.AddComponent<MalgrathBoss>();
        b.arena=parent;
        b.hero=player;
        b.keeper=player.GetComponent<HealthSystem>();
        b.ally=parent.GetComponent<DragonCompanion>();
        b.hp=go.GetComponent<HealthSystem>();
        b.hp.Initialize(b.maxHP);
        b.Build();
        b.hp.OnDamaged+=d=>b.flash=.11f;
        b.hp.OnDeath+=d=>b.Fall();
        return b;
    }

    Transform Box(Transform t,string name,float x,float y,float z,float w,float h,float d,Material m,float a=0)
        => art.Shape(t,name,new Vector3(x,y,z),new Vector3(w,h,d),m,PrimitiveType.Cube,a);

    void Build()
    {
        art=new StormArt();
        plate=art.Make(new Color(.13f,.09f,.19f),.2f);
        scar=art.Make(new Color(1,.055f,.22f),2);
        red=art.Make(new Color(1,.045f,.035f),2.4f);
        body=art.Pivot(transform,"Obsidian harness",Vector3.up*2);
        Box(body,"Breastplate",0,.27f,0,1.92f,1.55f,1.16f,plate);
        Box(body,"Belt",0,-.48f,0,1.75f,.24f,1.22f,art.brass);
        Box(body,"Heart",0,.33f,.63f,.63f,.63f,.18f,scar,45);
        Box(body,"Pupil",0,.33f,.75f,.15f,.42f,.09f,plate);
        head=art.Pivot(body,"Crown",new Vector3(0,1.46f,.12f));
        Box(head,"Helm",0,0,0,1.12f,1,1,plate);
        Box(head,"Visor",0,0,.515f,.92f,.13f,.08f,scar);
        Box(head,"Nose guard",0,.07f,.6f,.18f,.87f,.14f,art.brass);
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            Box(head,"Horn",s*.73f,.45f,0,.29f,1.22f,.32f,art.brass,-34*s);
            Box(head,"Horn tip",s*1.04f,1.22f,0,.17f,.68f,.21f,scar,8*s);
            Box(body,"Pauldron",s*1.32f,.8f,0,1.06f,.88f,1.38f,plate,-16*s);
            Box(body,"Spike",s*1.64f,1.36f,0,.3f,.94f,.38f,art.slate,-35*s);
            Box(body,"Trim",s*1.32f,.8f,.7f,1.07f,.105f,.08f,scar,-16*s);
            var limb=art.Pivot(body,"Gauntlet",new Vector3(1.42f*s,.63f,.12f));
            Box(limb,"Arm",0,-.81f,.18f,.76f,1.42f,.78f,art.slate);
            Box(limb,"Fist",0,-1.47f,.43f,.86f,.68f,.85f,plate);
            if(i==1) arm=limb;
            feet[i]=art.Pivot(body,"Greave",new Vector3(.54f*s,-.64f,0));
            Box(feet[i],"Boot",0,-.64f,.1f,.81f,1.32f,1.02f,plate);
            Box(feet[i],"Knee",0,-.44f,.65f,.56f,.56f,.2f,art.brass,45);
        }
        Box(arm,"Haft",0,-1.38f,1,.2f,.2f,3.3f,art.brass);
        Box(arm,"Maul",0,-1.39f,2.31f,1.23f,1.24f,.87f,plate);
        Box(arm,"Rune",0,-1.39f,2.79f,.66f,.66f,.12f,scar,45);
        fx=art.Pivot(arena,"Void warnings",Vector3.zero);
        for(int i=0;i<6;i++)
        {
            lines[i]=art.Ring(fx,Vector3.zero,1,red,.11f);
            blades[i]=art.Shape(fx,"Rupture",Vector3.zero,Vector3.one,scar);
        }
        fx.gameObject.SetActive(false);
    }

    public static bool InsideCrown(float d) => d>=Inner && d<=Outer;
    public static bool InsideCross(Vector3 p) =>
        (Mathf.Abs(p.x)<=Width && Mathf.Abs(p.z)<=12) ||
        (Mathf.Abs(p.z)<=Width && Mathf.Abs(p.x)<=12);
    float Size => pattern==Pattern.Hammer ? 3.05f : 2.18f;
    bool Hits(Vector3 p)
    {
        Vector3 delta=Flat(p-points[0]);
        if(pattern==Pattern.Crown) return InsideCrown(delta.magnitude);
        if(pattern==Pattern.Rift) return InsideCross(delta);
        for(int i=0;i<count;i++) if(Flat(p-points[i]).magnitude<=Size) return true;
        return false;
    }
    void Warn(Vector3 target)
    {
        mode=Mode.Windup;
        pattern=(Pattern)(turn++%4);
        if((pattern==Pattern.Hammer || pattern==Pattern.Crown) &&
            Flat(target-transform.localPosition).magnitude>(pattern==Pattern.Hammer?4:Outer))
            pattern=Pattern.Meteors;
        timer=duration=(pattern==Pattern.Hammer? .88f:1.32f)*(rage? .84f:1);
        fx.gameObject.SetActive(true);
        count=pattern==Pattern.Meteors ? (rage?6:4) : pattern==Pattern.Hammer ? 1:2;
        for(int i=0;i<6;i++)
        {
            var l=lines[i];
            l.enabled=i<count;
            blades[i].gameObject.SetActive(false);
            if(i>=count) continue;
            Vector3 p=target;
            if(pattern==Pattern.Crown) p=transform.localPosition;
            if(pattern==Pattern.Meteors && i>0)
            {
                float a=(i-1)*2*Mathf.PI/(count-1)+turn;
                p=VoltazarBoss.ClampArena(target+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*4.9f);
            }
            p.y=.16f;
            points[i]=p;
            l.transform.localPosition=p;
            bool cross=pattern==Pattern.Rift;
            l.positionCount=cross?4:48;
            float r=pattern==Pattern.Crown?(i==0?Inner:Outer):Size;
            for(int j=0;j<l.positionCount;j++)
            {
                float angle=j*Mathf.PI/24;
                Vector3 dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                if(cross) l.SetPosition(j,Quaternion.Euler(0,i*90,0)*
                    new Vector3(j<2?-Width:Width,0,j==1||j==2?12:-12));
                else l.SetPosition(j,dir*r);
            }
        }
    }
    void Strike()
    {
        mode=Mode.Impact;
        timer=.34f;
        if(Hits(arena.InverseTransformPoint(hero.position)))
            keeper.TakeDamage(pattern==Pattern.Hammer?smashDamage:voidDamage);
        if(!keeper.IsDead && ally && ally.ModelRoot && ally.DragonHealth &&
            Hits(arena.InverseTransformPoint(ally.ModelRoot.position))) ally.DragonHealth.TakeDamage(20);
        for(int i=0;i<count;i++)
        {
            if(pattern==Pattern.Crown) continue;
            var spike=blades[i];
            spike.gameObject.SetActive(true);
            spike.localPosition=points[i];
            spike.localScale=pattern==Pattern.Rift ? new Vector3(Width*2,.48f,24) : new Vector3(.77f,4,.77f);
            spike.localRotation=Quaternion.Euler(0,i*90,0);
        }
    }
    void Update()
    {
        if(!keeper || keeper.IsDead || Time.timeScale<=0) return;
        float dt=Time.deltaTime;
        timer-=dt;
        clock+=dt;
        if(mode==Mode.Dead)
        {
            age+=dt;
            float f=Mathf.SmoothStep(0,1,age/1.5f);
            body.localRotation=Quaternion.Euler(-78*f,0,15*f);
            body.localPosition=Vector3.up*(2-1.48f*f);
            return;
        }
        rage=hp.HealthPercent<=.5f;
        flash-=dt;
        plate.SetColor("_EmissionColor",flash>0?Color.white:new Color(.34f,.016f,.07f)*(rage?1:.16f));
        Vector3 p=arena.InverseTransformPoint(hero.position);
        Vector3 d=Flat(p-transform.localPosition);
        if(mode==Mode.Seek)
        {
            if(d.sqrMagnitude>.001f) transform.localRotation=Quaternion.LookRotation(d);
            if(d.magnitude>2.15f)
            {
                float step=Mathf.Min(d.magnitude-2.15f,speed*MoveFactor*dt*(rage?1.26f:1));
                transform.localPosition=VoltazarBoss.ClampArena(transform.localPosition+d.normalized*step);
                gait+=step*2.6f;
            }
            if(timer<=0 && (d.magnitude<(turn%4==0?3.95f:turn%4==1?7.5f:13f)
                || (timer < -1.4f && d.magnitude<14))) Warn(p);
        }
        else if(mode==Mode.Windup)
        {
            for(int i=0;i<count;i++) lines[i].widthMultiplier=.13f+.048f*Mathf.Sin(clock*24);
            if(timer<=0) Strike();
        }
        else if(mode==Mode.Impact)
        {
            for(int i=0;i<count;i++) lines[i].widthMultiplier=(pattern==Pattern.Crown?1.5f:.42f)*Mathf.Clamp01(timer/.34f);
            if(timer<=0){ fx.gameObject.SetActive(false); mode=Mode.Rest; timer=rage? .55f:.92f; }
        }
        else if(timer<=0){mode=Mode.Seek;timer=rage? .55f:.88f;}
        arm.localRotation=Quaternion.Euler(mode==Mode.Windup?-112*Mathf.Clamp01(1-timer/duration):mode==Mode.Impact?13:0,0,0);
        body.localPosition=Vector3.up*(2+.045f*Mathf.Sin(clock*4));
        for(int i=0;i<2;i++) feet[i].localRotation=Quaternion.Euler((i==0?1:-1)*Mathf.Sin(gait)*17,0,0);
    }
    void Fall()
    {
        mode=Mode.Dead;
        fx.gameObject.SetActive(false);
        scar.SetColor("_EmissionColor",Color.black);
    }
    void OnGUI()
    {
        if(!hp || hp.IsDead || !keeper || keeper.IsDead || Time.timeScale<=0) return;
        float w=Screen.width*.35f, x=(Screen.width-w)*.5f, y=Screen.height*.155f;
        var old=GUI.color;
        GUI.color=new Color(.05f,.012f,.075f,.94f);
        GUI.DrawTexture(new Rect(x,y,w,40),Texture2D.whiteTexture);
        GUI.color=rage?new Color(1,.15f,.12f):new Color(.84f,.15f,.53f);
        GUI.DrawTexture(new Rect(x+4,y+31,(w-8)*hp.HealthPercent,6),Texture2D.whiteTexture);
        GUI.color=Color.white;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=Mathf.Clamp(Screen.height/46,11,20)};
        string hint=mode!=Mode.Windup ? (rage?"Fase II":"Fase I") :
            pattern==Pattern.Crown?"Masuk tengah atau keluar":pattern==Pattern.Rift?"Hindari garis silang":
            pattern==Pattern.Hammer?"Jauhi palu":"Jauhi lingkaran";
        GUI.Label(new Rect(x,y,w,29),"MALGRATH   /   "+Mathf.CeilToInt(hp.CurrentHealth)+"   /   "+hint,style);
        GUI.color=old;
    }
    void OnDestroy() { art?.Dispose(); }
}
