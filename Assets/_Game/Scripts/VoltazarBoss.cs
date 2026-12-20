using UnityEngine;

// The charge telegraph and hit test share a locked segment. Lightning snapshots
// positions once and resolves one hit per actor, even if several circles overlap.
[DisallowMultipleComponent,RequireComponent(typeof(HealthSystem))]
public sealed class VoltazarBoss : DungeonEnemy
{
    [Header("Voltazar")]
    public float maxHP=2250f, pursuitSpeed=4.65f;
    public float rushDamage=25f, clawDamage=20f, boltDamage=22f;
    public override HealthSystem Health => hp;
    private HealthSystem hp,keeper;
    private DragonCompanion companion;
    private Transform hero,arena,rig,head,tip;
    private readonly Transform[] legs=new Transform[4],paws=new Transform[4],tail=new Transform[5];
    private readonly LineRenderer[] coils=new LineRenderer[5],warning=new LineRenderer[5],strikes=new LineRenderer[5];
    private readonly Vector3[] marks=new Vector3[5];
    private LineRenderer lane;
    private Transform effects;
    private StormArt art;
    private Material armor;
    private Light spark;
    private enum Mode { Chase, Tell, Rush, Flash, Rest, Fallen }
    private enum Attack { Dash, Lightning, Claw }
    private Mode mode;
    private Attack attack;
    private Vector3 from,to;
    private float timer,clock,duration,walk,hitFlash,banner,radius;
    private bool charged,rushHit;
    private int turn,total;

    public static VoltazarBoss Spawn(Transform manager,Transform player)
    {
        var obj=new GameObject("Voltazar | Sovereign of Storms");
        obj.transform.SetParent(manager,false);
        obj.transform.localPosition=new Vector3(0,.055f,16);
        obj.transform.localRotation=Quaternion.Euler(0,180,0);
        var v=obj.AddComponent<VoltazarBoss>();
        v.arena=manager;
        v.hero=player;
        v.companion=manager.GetComponent<DragonCompanion>();
        v.keeper=player.GetComponent<HealthSystem>();
        v.hp=obj.GetComponent<HealthSystem>();
        v.hp.Initialize(v.maxHP);
        v.Build();
        v.hp.OnDamaged+=d=>v.hitFlash=.13f;
        v.hp.OnDeath+=dead=>v.Fall();
        return v;
    }

    private Transform Plate(Transform t,string id,Vector3 p,Vector3 size,Material m,float z=0,float x=0)
        => art.Shape(t,id,p,size,m,PrimitiveType.Cube,z,x);

    private void Build()
    {
        art=new StormArt();
        armor=art.Make(new Color(.2f,.12f,.35f),.22f);
        rig=art.Pivot(transform,"Armoured prowler",Vector3.up*1.34f);
        effects=art.Pivot(arena,"Voltazar marks",Vector3.zero);
        Plate(rig,"Chest",new Vector3(0,.07f,.36f),new Vector3(1.52f,1.18f,1.7f),art.stone);
        Plate(rig,"Flank",new Vector3(0,-.01f,-.77f),new Vector3(1.16f,.9f,1.3f),armor);
        head=art.Pivot(rig,"Visor",new Vector3(0,.36f,1.1f));
        Plate(head,"Crown",Vector3.zero,new Vector3(1.36f,1.12f,1.05f),armor,0,-9);
        Plate(head,"Muzzle",new Vector3(0,-.19f,.62f),new Vector3(.86f,.48f,.73f),art.stone);
        Plate(head,"Nose",new Vector3(0,-.04f,.95f),new Vector3(.5f,.16f,.18f),art.brass);
        Plate(head,"Third eye",new Vector3(0,.39f,.51f),new Vector3(.29f,.29f,.16f),art.gold,45);
        for(int s=-1;s<=1;s+=2)
        {
            Plate(head,"Eye",new Vector3(s*.39f,.14f,.54f),new Vector3(.45f,.102f,.11f),art.light,22*s);
            Plate(head,"Fang",new Vector3(s*.38f,-.42f,.86f),new Vector3(.135f,.43f,.14f),art.gold,-s*8);
            Plate(head,"Horn",new Vector3(s*.66f,.68f,-.16f),new Vector3(.29f,.96f,.34f),art.brass,-s*36,-22);
            Plate(head,"Charged tip",new Vector3(s*.94f,1.1f,-.37f),new Vector3(.14f,.55f,.17f),art.gold,-s*17,-30);
            for(int j=0;j<4;j++)
            {
                float z=.86f-.51f*j;
                Plate(rig,"Lamellar guard",new Vector3(s*.72f,.19f,z),new Vector3(.33f,.94f,.48f),armor,s*21,19);
                Plate(rig,"Conductive trim",new Vector3(s*.89f,.24f,z),new Vector3(.075f,.75f,.11f),art.gold,s*21,19);
                Plate(rig,"Mane",new Vector3(s*.5f,.86f-j*.085f,z),new Vector3(.27f,1.17f-j*.1f,.33f),j%2==0?art.brass:art.violet,-s*37,-43);
            }
        }
        for(int i=0;i<4;i++)
        {
            int side=i%2==0?-1:1;
            var limb=legs[i]=art.Pivot(rig,"Leg",new Vector3(side*.67f,0,i<2 ? .82f:-1));
            Plate(limb,"Shoulder",new Vector3(0,-.09f,0),new Vector3(.57f,.82f,.72f),armor);
            Plate(limb,"Knee",new Vector3(0,-.56f,-.1f),new Vector3(.43f,.8f,.42f),art.stone,0,19);
            var paw=paws[i]=art.Pivot(limb,"Ankle",new Vector3(0,-.8f,-.12f));
            Plate(paw,"Shin",new Vector3(0,-.16f,.06f),new Vector3(.44f,.44f,.44f),art.brass,0,-12);
            Plate(paw,"Paw",new Vector3(0,-.39f,.21f),new Vector3(.62f,.3f,.84f),armor);
            for(int j=-1;j<=1;j++)
                Plate(paw,"Talon",new Vector3(j*.19f,-.44f,.63f),new Vector3(.095f,.131f,.23f),art.gold,0,20);
        }
        for(int i=0;i<5;i++)
        {
            var joint=tail[i]=art.Pivot(i==0?rig:tail[i-1],"Tail joint",i==0?new Vector3(0,.14f,-1.25f):Vector3.back*.4f);
            Plate(joint,"Tail plate",Vector3.back*.2f,new Vector3(.32f-i*.03f,.32f-i*.03f,.42f),i%2==0?armor:art.brass);
            coils[i]=art.Line(rig,"Corona",i%2==0?art.light:art.violet,8,.035f);
            warning[i]=art.Ring(effects,Vector3.zero,1,art.gold);
            strikes[i]=art.Line(effects,"Thunderbolt",art.light,15,.2f);
        }
        tip=Plate(tail[4],"Tail spark",Vector3.back*.54f,Vector3.one*.4f,art.gold,45,45);
        lane=art.Line(effects,"Rush path",art.ember,4,.12f);
        lane.loop=true;
        spark=art.Pivot(effects,"Flash",Vector3.zero).gameObject.AddComponent<Light>();
        spark.type=LightType.Point;
        spark.range=6;
        spark.shadows=LightShadows.None;
        spark.color=new Color(1,.79f,.32f);
        Clear();
        AnimateBody(false);
    }

    private static Vector3 Ground(Vector3 point){ point.y=0; return point; }
    public static Vector3 ClampArena(Vector3 p)
    {
        p.x=Mathf.Clamp(p.x,-13.4f,13.4f);
        p.z=Mathf.Clamp(p.z,-3.4f,18.3f);
        float edge=Mathf.Abs(p.x)+Mathf.Abs(p.z-10);
        if(edge>20.6f)
        {
            float scale=20.6f/edge;
            p.x*=scale;
            p.z=10+(p.z-10)*scale;
        }
        p.y=.055f;
        return p;
    }

    public static bool InLane(Vector3 pos,Vector3 a,Vector3 b,float halfWidth)
    {
        var ab=Ground(b-a);
        var ap=Ground(pos-a);
        float u=Mathf.Clamp01(Vector3.Dot(ap,ab)/Mathf.Max(.00001f,ab.sqrMagnitude));
        return (ap-ab*u).sqrMagnitude<=halfWidth*halfWidth;
    }

    private void Update()
    {
        if(!keeper || keeper.IsDead || Time.timeScale<=0) return;
        float dt=Time.deltaTime;
        clock+=dt;
        timer-=dt*(mode==Mode.Rush ? MoveFactor : 1f);
        if(mode==Mode.Fallen)
        {
            float t=Mathf.Clamp01(1-timer/1.35f);
            rig.localRotation=Quaternion.Euler(0,0,t*92);
            rig.localPosition=Vector3.up*(1.34f-3.8f*t*t);
            if(timer<=0) rig.gameObject.SetActive(false);
            return;
        }
        hitFlash-=dt;
        banner-=dt;
        if(!charged && hp.HealthPercent<=.5f)
        {
            charged=true;
            banner=2;
            armor.color=new Color(.38f,.18f,.56f);
        }
        armor.SetColor("_EmissionColor",hitFlash>0 ? new Color(1,.69f,.32f) :
            new Color(.21f,.075f,.46f)*(charged?1.25f:.25f));
        bool moving=false;
        Vector3 at=transform.localPosition;
        Vector3 target=arena.InverseTransformPoint(hero.position);
        Vector3 offset=Ground(target-at);
        switch(mode)
        {
            case Mode.Chase:
                if(offset.sqrMagnitude>.001f) transform.localRotation=Quaternion.LookRotation(offset);
                if(offset.magnitude>1.94f)
                {
                    float stride=Mathf.Min(offset.magnitude-1.94f,pursuitSpeed*MoveFactor*(charged?1.22f:1f)*dt);
                    transform.localPosition=ClampArena(at+offset.normalized*stride);
                    moving=true;
                }
                if(timer<=0 && clock>1.1f && offset.magnitude<12) Prepare(target,offset);
                break;
            case Mode.Tell:
                float pulse=.09f+.035f*Mathf.Sin(28*clock);
                lane.widthMultiplier=pulse;
                for(int i=0;i<total;i++) warning[i].widthMultiplier=pulse;
                if(timer<=0) Execute();
                break;
            case Mode.Rush:
                Vector3 next=Vector3.Lerp(from,to,Mathf.Clamp01(1-timer/duration));
                if(!rushHit && InLane(target,at,next,radius))
                {
                    rushHit=true;
                    keeper.TakeDamage(rushDamage);
                }
                transform.localPosition=next;
                moving=true;
                if(timer<=0) Rest();
                break;
            case Mode.Flash:
                spark.intensity=8*Mathf.Clamp01(timer/.24f);
                for(int i=0;i<total;i++) strikes[i].widthMultiplier=.26f*Mathf.Clamp01(timer/.26f);
                if(timer<=0) Rest();
                break;
            case Mode.Rest:
                if(timer<=0){mode=Mode.Chase;timer=charged ? .55f:.82f;}
                break;
        }
        if(moving) walk+=dt*(mode==Mode.Rush?22:11);
        AnimateBody(moving);
    }

    private void Prepare(Vector3 target,Vector3 offset)
    {
        Clear();
        attack=turn%2==1 ? Attack.Lightning : offset.magnitude<2.8f ? Attack.Claw : Attack.Dash;
        turn++;
        mode=Mode.Tell;
        duration=(attack==Attack.Lightning?1.28f:attack==Attack.Claw ? .75f:.91f)*(charged ? .85f:1f);
        timer=duration;
        from=transform.localPosition;
        Vector3 forward=offset.sqrMagnitude>.01f ? offset.normalized : transform.localRotation*Vector3.forward;
        Vector3 side=Vector3.Cross(Vector3.up,forward);
        if(attack==Attack.Dash)
        {
            radius=1.3f;
            to=ClampArena(target+forward*2.35f);
            if((to-from).sqrMagnitude>1)
            {
                var across=Vector3.Cross(Vector3.up,(to-from).normalized)*radius;
                Vector3 lift=Vector3.up*.11f;
                lane.SetPosition(0,from+across+lift);
                lane.SetPosition(1,to+across+lift);
                lane.SetPosition(2,to-across+lift);
                lane.SetPosition(3,from-across+lift);
                lane.enabled=true;
                return;
            }
            attack=Attack.Lightning;
        }
        if(attack==Attack.Claw)
        {
            total=1;
            radius=2.32f;
            marks[0]=from+forward*1.3f;
        }
        else
        {
            total=charged?5:3;
            radius=1.78f;
            marks[0]=target;
            marks[1]=target+side*3.1f;
            marks[2]=target-side*3.1f;
            marks[3]=target+forward*3.1f;
            marks[4]=target-forward*3.1f;
        }
        for(int i=0;i<total;i++)
        {
            marks[i].y=.14f;
            var l=warning[i];
            l.enabled=true;
            l.sharedMaterial=attack==Attack.Claw?art.ember:art.gold;
            l.transform.localScale=Vector3.one*radius;
            l.transform.localPosition=marks[i];
        }
    }

    private void Execute()
    {
        if(attack==Attack.Dash)
        {
            mode=Mode.Rush;
            timer=duration=.39f;
            rushHit=false;
            return;
        }
        bool shock=attack==Attack.Lightning;
        bool hit=false,wingHit=false;
        for(int i=0;i<total;i++)
        {
            var point=arena.TransformPoint(marks[i]);
            hit |= Ground(hero.position-point).sqrMagnitude<=radius*radius;
            if(!shock) continue;
            if(companion && companion.ModelRoot)
                wingHit |= Ground(companion.ModelRoot.position-point).sqrMagnitude<=radius*radius;
            strikes[i].enabled=true;
            for(int j=0;j<15;j++)
            {
                float t=j/14f;
                var jitter=new Vector3(Mathf.Sin(j*11+i),0,Mathf.Cos(j*18+i*4));
                strikes[i].SetPosition(j,marks[i]+Vector3.up*(11*t)+jitter*(.61f*Mathf.Sin(t*Mathf.PI)));
            }
        }
        if(hit) keeper.TakeDamage(shock?boltDamage:clawDamage);
        if(wingHit && companion.DragonHealth && !keeper.IsDead) companion.DragonHealth.TakeDamage(19);
        spark.enabled=true;
        // Keep the effect root fixed. Only the independent flash light moves.
        spark.transform.localPosition=marks[0]+Vector3.up*1.4f;
        spark.intensity=8;
        timer=.3f;
        mode=Mode.Flash;
    }

    private void AnimateBody(bool moving)
    {
        float loaded=mode==Mode.Tell ? 1-Mathf.Clamp01(timer/duration) : 0;
        float stride=moving?Mathf.Sin(walk):0;
        rig.localPosition=Vector3.up*(1.34f+.055f*Mathf.Sin(clock*4)+.1f*Mathf.Abs(stride)-.23f*loaded);
        rig.localRotation=Quaternion.Euler(mode==Mode.Rush?-10f:loaded*8,0,4*stride);
        head.localRotation=Quaternion.Euler(-14*loaded,5*Mathf.Sin(clock*2),0);
        for(int i=0;i<4;i++)
        {
            float phase=(i==0 || i==3)?stride:-stride;
            legs[i].localRotation=Quaternion.Euler(phase*32,0,0);
            paws[i].localRotation=Quaternion.Euler(-phase*22,0,0);
            paws[i].localPosition=new Vector3(0,-.8f+.19f*Mathf.Max(0,phase),-.12f);
        }
        int tick=Mathf.FloorToInt(clock*23);
        for(int i=0;i<5;i++)
        {
            tail[i].localRotation=Quaternion.Euler(7+5*Mathf.Cos(clock*4-i),13*Mathf.Sin(clock*4-i*.5f),0);
            var a=new Vector3(i%2==0 ? .88f:-.88f,.38f,.94f-i*.43f);
            var b=i==4?rig.InverseTransformPoint(tip.position):new Vector3(-a.x,.73f,a.z-.36f);
            var l=coils[i];
            l.widthMultiplier=.021f+.032f*loaded;
            for(int j=0;j<8;j++)
            {
                float t=j/7f;
                var p=Vector3.Lerp(a,b,t);
                p.y+=Mathf.Sin(Mathf.PI*t)*(.53f+.19f*Mathf.Sin(tick*6+j*7+i));
                l.SetPosition(j,p);
            }
        }
    }

    private void Clear()
    {
        lane.enabled=false;
        spark.enabled=false;
        total=0;
        foreach(var l in warning) l.enabled=false;
        foreach(var l in strikes) l.enabled=false;
    }
    private void Rest()
    {
        Clear();
        mode=Mode.Rest;
        timer=charged ? .68f:1.04f;
    }
    private void Fall()
    {
        Clear();
        mode=Mode.Fallen;
        timer=1.35f;
        foreach(var l in coils) l.enabled=false;
    }
    private void OnGUI()
    {
        if(!hp || hp.IsDead || !keeper || keeper.IsDead || Time.timeScale<=0) return;
        float scale=Mathf.Min(Screen.width/1120f,Screen.height/720f);
        if(scale<=0) return;
        Matrix4x4 original=GUI.matrix;
        var tint=GUI.color;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float x=Screen.width/(2*scale)-182;
        GUI.color=new Color(.068f,.04f,.12f,.95f);
        GUI.DrawTexture(new Rect(x,15,364,70),Texture2D.whiteTexture);
        GUI.color=charged?new Color(.87f,.42f,1):new Color(1,.73f,.14f);
        GUI.DrawTexture(new Rect(x+10,46,344*hp.HealthPercent,8),Texture2D.whiteTexture);
        GUI.color=Color.white;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=16,fontStyle=FontStyle.Bold};
        GUI.Label(new Rect(x,17,364,26),"VOLTAZAR   /   "+Mathf.CeilToInt(hp.CurrentHealth)+" HP",style);
        style.fontSize=13;
        string hint=mode==Mode.Tell ? (attack==Attack.Dash?"Terjangan! Keluar dari jalur merah":attack==Attack.Claw?"Cakar! Mundur!":"Petir! Tinggalkan lingkaran emas") :
            mode==Mode.Rest?"Serang sekarang!":banner>0?"Amukan petir":"Penjaga Reruntuhan";
        GUI.Label(new Rect(x,55,364,24),hint,style);
        GUI.matrix=original;
        GUI.color=tint;
    }
    private void OnDestroy()
    {
        if(effects) Destroy(effects.gameObject);
        art?.Dispose();
    }
}
