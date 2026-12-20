using UnityEngine;
using System.Collections.Generic;

// One arena-local encounter. Every damaging footprint is locked at the start of its tell.
[DisallowMultipleComponent, RequireComponent(typeof(HealthSystem))]
public sealed class CryomorBoss : DungeonEnemy
{
    [Header("Cryomor")]
    [Min(1)] public float maxHP=1650f;
    public float speed=3.55f, fistDamage=22, iceDamage=17;
    public override HealthSystem Health => hp;
    private HealthSystem hp,keeper;
    private Transform player,model,chest,head,arenaRoot;
    private DragonCompanion ally;
    private CharacterController body;
    private readonly Transform[] fists=new Transform[2],boots=new Transform[2];
    private readonly List<Material> owned=new List<Material>();
    private Material rock,plate,ice,snow,core,amber;
    private enum Phase { Pursue, Aim, Impact, Recover, Fallen }
    private Phase phase;
    private float remaining,elapsed,step,hitPulse,phaseBanner;
    private int cycle,count;
    private bool enraged,melee;
    private Vector3 facing;
    private readonly Vector3[] zones=new Vector3[6];
    private readonly LineRenderer[] borders=new LineRenderer[6];
    private readonly Transform[] crystals=new Transform[6];
    private float radius,windup;
    private const float BreakTime=.45f;

    public static CryomorBoss Spawn(Transform manager,Transform hero)
    {
        var go=new GameObject("Cryomor | Warden of the Deep");
        go.transform.SetParent(manager,false);
        go.transform.localPosition=new Vector3(0,.04f,16);
        go.transform.localRotation=Quaternion.Euler(0,180,0);
        var boss=go.AddComponent<CryomorBoss>();
        boss.arenaRoot=manager;
        boss.player=hero;
        boss.keeper=hero.GetComponent<HealthSystem>();
        boss.ally=manager.GetComponent<DragonCompanion>();
        boss.hp=go.GetComponent<HealthSystem>();
        boss.hp.Initialize(boss.maxHP);
        boss.body=go.AddComponent<CharacterController>();
        boss.body.height=3.5f;
        boss.body.center=Vector3.up*1.77f;
        boss.body.radius=.91f;
        boss.body.stepOffset=.18f;
        boss.body.minMoveDistance=0;
        boss.Build();
        boss.hp.OnDamaged+=amount=>boss.hitPulse=.14f;
        boss.hp.OnDeath+=_=>boss.Fall();
        return boss;
    }

    private Material Surface(Color tint,float emission=0)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color=tint;
        m.SetFloat("_Smoothness",emission>0 ? .74f:.28f);
        if(emission>0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",tint*emission);
        }
        owned.Add(m);
        return m;
    }

    private Transform Pivot(Transform parent,string id,Vector3 at)
    {
        var root=new GameObject(id).transform;
        root.SetParent(parent,false);
        root.localPosition=at;
        return root;
    }

    private Transform Block(Transform parent,string id,Vector3 at,Vector3 size,Material surface,
                            float roll=0,float pitch=0)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name=id;
        var col=g.GetComponent<Collider>();
        col.enabled=false;
        Destroy(col);
        var t=g.transform;
        t.SetParent(parent,false);
        t.localPosition=at;
        t.localScale=size;
        t.localRotation=Quaternion.Euler(pitch,0,roll);
        g.GetComponent<Renderer>().sharedMaterial=surface;
        return t;
    }

    private Mesh shardMesh;
    private void Shard(Transform parent,Vector3 at,float width,float height,float tilt,float pitch)
    {
        var t=Pivot(parent,"Prismatic ice",at);
        t.localRotation=Quaternion.Euler(pitch,0,tilt);
        t.localScale=new Vector3(width,height,width);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=shardMesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=ice;
    }

    private void Build()
    {
        rock=Surface(new Color(.045f,.092f,.18f));
        plate=Surface(new Color(.105f,.31f,.55f));
        ice=Surface(new Color(.24f,.76f,1f),.42f);
        snow=Surface(new Color(.82f,.96f,1f));
        core=Surface(new Color(.3f,.97f,1f),2);
        amber=Surface(new Color(1,.33f,.055f),1.6f);
        shardMesh=new Mesh { name="Ice lance" };
        var v=new List<Vector3>();
        var indices=new List<int>();
        for(int i=0;i<5;i++)
        {
            float a=i*Mathf.PI*.4f,b=(i+1)*Mathf.PI*.4f;
            Vector3 p=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            Vector3 q=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
            Vector3 u=.73f*p+Vector3.up*.65f,w=.73f*q+Vector3.up*.65f;
            v.AddRange(new[]{p,u,q,q,u,w,u,Vector3.up,w,p,q,Vector3.zero});
        }
        for(int i=0;i<v.Count;i++) indices.Add(i);
        shardMesh.SetVertices(v);
        shardMesh.SetTriangles(indices,0);
        shardMesh.RecalculateNormals();
        model=Pivot(transform,"Ice colossus",Vector3.zero);
        chest=Pivot(model,"Heart of winter",new Vector3(0,2.04f,0));
        Block(chest,"Torso",Vector3.zero,new Vector3(1.78f,1.6f,1.14f),rock);
        Block(chest,"Breastplate",new Vector3(0,.16f,.28f),new Vector3(2.17f,.85f,.85f),plate,0,8);
        Block(chest,"Heart bezel",new Vector3(0,.11f,.754f),new Vector3(.72f,.72f,.12f),ice,45);
        Block(chest,"Core",new Vector3(0,.11f,.84f),new Vector3(.44f,.44f,.13f),core,45);
        head=Pivot(chest,"Helm",new Vector3(0,1,.24f));
        Block(head,"Mask",Vector3.zero,new Vector3(1.12f,.99f,.92f),plate);
        Block(head,"Jaw",new Vector3(0,-.31f,.32f),new Vector3(.9f,.37f,.57f),rock);
        Block(head,"Face",new Vector3(0,.035f,.47f),new Vector3(1,.45f,.12f),rock);
        Shard(head,new Vector3(0,.38f,-.12f),.28f,.95f,0,-16);
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            Block(head,"Eye",new Vector3(s*.25f,.035f,.55f),new Vector3(.31f,.1f,.07f),core,s*18);
            Block(head,"Brow",new Vector3(s*.28f,.21f,.53f),new Vector3(.65f,.16f,.22f),snow,s*17);
            Shard(head,new Vector3(s*.46f,.22f,0),.235f,1.04f,-s*34,-22);
            Shard(head,new Vector3(s*.33f,-.47f,.54f),.105f,.37f,-s*9,8);
            var arm=fists[i]=Pivot(chest,"Hammer",new Vector3(s*1.26f,.39f,0));
            Block(arm,"Shoulder",Vector3.zero,new Vector3(.95f,.88f,1.26f),plate,s*10);
            Block(arm,"Rime",new Vector3(0,.35f,0),new Vector3(1,.18f,1.29f),snow,s*10);
            Block(arm,"Arm",new Vector3(s*.18f,-.72f,.08f),new Vector3(.72f,1.18f,.8f),rock);
            Block(arm,"Gauntlet",new Vector3(s*.27f,-1.31f,.39f),new Vector3(.98f,.9f,1.03f),plate,-s*9);
            Block(arm,"Cuff",new Vector3(s*.25f,-1,.37f),new Vector3(1,.17f,1.05f),ice,-s*9);
            for(int j=0;j<3;j++)
            {
                Shard(arm,new Vector3(s*(.1f+j*.14f),.32f,.32f-j*.32f),.235f,1.24f-j*.19f,-s*(24+j*17),-14);
                Block(arm,"Claw",new Vector3(s*.29f+(j-1)*.27f,-1.52f,.96f),new Vector3(.18f,.38f,.21f),snow);
            }
            var leg=boots[i]=Pivot(model,"Leg",new Vector3(.53f*s,1.38f,0));
            Block(leg,"Shin",new Vector3(0,-.58f,0),new Vector3(.7f,1.16f,.79f),rock);
            Block(leg,"Knee",new Vector3(0,-.63f,.39f),new Vector3(.55f,.55f,.25f),plate,45);
            Block(leg,"Foot",new Vector3(0,-1.14f,.13f),new Vector3(.92f,.47f,1.27f),plate);
        }
        for(int i=0;i<zones.Length;i++)
        {
            var ring=Pivot(arenaRoot,"Strike boundary",Vector3.zero);
            var line=borders[i]=ring.gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace=false;
            line.loop=true;
            line.positionCount=40;
            line.sharedMaterial=core;
            line.enabled=false;
            for(int k=0;k<40;k++)
            {
                float a=k*Mathf.PI/20;
                line.SetPosition(k,new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)));
            }
            var spike=crystals[i]=Pivot(arenaRoot,"Ice fracture",Vector3.zero);
            Shard(spike,Vector3.zero,.51f,2.55f,0,0);
            Shard(spike,Vector3.right*.38f,.36f,1.85f,-32,17);
            Shard(spike,Vector3.left*.45f,.31f,1.43f,28,-9);
            spike.gameObject.SetActive(false);
        }
    }

    private static Vector3 Flat(Vector3 p) { p.y=0; return p; }
    private Vector3 SafePoint(Vector3 p)
    {
        Vector3 local=arenaRoot.InverseTransformPoint(p);
        local.y=.04f;
        local.x=Mathf.Clamp(local.x,-13.6f,13.6f);
        local.z=Mathf.Clamp(local.z,-3.6f,18.6f);
        float sum=Mathf.Abs(local.x)+Mathf.Abs(local.z-10);
        if(sum>21)
        {
            local.x*=21/sum;
            local.z=10+(local.z-10)*21/sum;
        }
        return arenaRoot.TransformPoint(local);
    }

    private void Update()
    {
        if(Time.timeScale<=0 || !keeper || keeper.IsDead) return;
        float dt=Time.deltaTime;
        remaining-=dt;
        if(phase==Phase.Fallen)
        {
            float u=Mathf.Clamp01(1-remaining/1.3f);
            model.localRotation=Quaternion.Euler(-72*u,0,0);
            model.localPosition=Vector3.down*(u*u*3);
            if(remaining<=0) model.gameObject.SetActive(false);
            return;
        }
        elapsed+=dt;
        phaseBanner-=dt;
        hitPulse-=dt;
        if(!enraged && hp.HealthPercent<=.5f)
        {
            enraged=true;
            phaseBanner=2.2f;
            plate.color=new Color(.16f,.48f,.73f);
        }
        core.SetColor("_EmissionColor",new Color(.22f,.86f,1)*(hitPulse>0 ? 5 : enraged ? 2.6f : 1.6f));
        bool walking=false;
        var delta=Flat(player.position-transform.position);
        if(phase==Phase.Pursue)
        {
            if(delta.sqrMagnitude>.001f) transform.forward=delta.normalized;
            float distance=delta.magnitude;
            if(distance>1.88f)
            {
                float stride=Mathf.Min(distance-1.88f,dt*speed*MoveFactor*(enraged?1.24f:1));
                Vector3 dest=SafePoint(transform.position+delta.normalized*stride);
                body.Move(dest-transform.position);
                walking=true;
                step+=dt*6.3f;
            }
            if(remaining<=0 && (distance<2.65f || distance<11 && elapsed>1.45f))
                Prepare(distance);
        }
        else if(phase==Phase.Aim)
        {
            float t=Mathf.Clamp01(1-remaining/windup);
            for(int i=0;i<count;i++)
                borders[i].widthMultiplier=.068f+.083f*t+.018f*Mathf.Sin(t*27f);
            if(remaining<=0) Strike();
        }
        else if(phase==Phase.Impact)
        {
            float u=Mathf.Clamp01(1-remaining/BreakTime);
            for(int i=0;i<count;i++)
            {
                if(!melee) crystals[i].localScale=Vector3.one*Mathf.Pow(1-u,.45f);
                borders[i].widthMultiplier=.26f*(1-u);
            }
            if(remaining<=0)
            {
                ClearZones();
                phase=Phase.Recover;
                remaining=enraged ? .52f:.82f;
            }
        }
        else if(phase==Phase.Recover && remaining<=0)
        {
            phase=Phase.Pursue;
            remaining=enraged ? .48f:.74f;
        }
        Pose(walking);
    }

    private void Pose(bool walking)
    {
        float gait=walking ? Mathf.Sin(step) : 0;
        float raise=phase==Phase.Aim ? Mathf.SmoothStep(0,1,1-remaining/windup) : 0;
        float slam=phase==Phase.Impact ? remaining/BreakTime : 0;
        chest.localPosition=Vector3.up*(2.04f+.05f*Mathf.Sin(elapsed*3)-.3f*slam);
        chest.localRotation=Quaternion.Euler(-12*raise+23*slam,0,gait*3);
        head.localRotation=Quaternion.Euler(6*Mathf.Sin(elapsed*2),0,0);
        for(int i=0;i<2;i++)
        {
            int s=2*i-1;
            boots[i].localRotation=Quaternion.Euler(gait*24*s,0,0);
            fists[i].localRotation=Quaternion.Euler(-gait*16*s-raise*137-slam*28,0,s*(8+raise*22));
        }
    }

    private void Prepare(float distance)
    {
        phase=Phase.Aim;
        melee=distance<2.65f && cycle%2==0;
        facing=transform.forward;
        windup=melee ? .84f:1.22f;
        if(enraged) windup*=.84f;
        remaining=windup;
        radius=melee?2.9f:1.48f;
        count=melee?1:enraged?6:4;
        if(melee) zones[0]=transform.position+facing*.84f;
        else
        {
            var at=player.position;
            var side=Vector3.Cross(Vector3.up,facing);
            zones[0]=at;
            zones[1]=at+side*2.38f;
            zones[2]=at-side*2.38f;
            zones[3]=at-facing*2.38f;
            zones[4]=at+facing*2.38f;
            zones[5]=at+facing*4.78f;
        }
        cycle++;
        for(int i=0;i<count;i++)
        {
            var p=zones[i];
            p.y=arenaRoot.position.y+.13f;
            zones[i]=p;
            var ring=borders[i];
            ring.transform.position=p;
            ring.transform.localScale=Vector3.one*radius;
            ring.sharedMaterial=melee?amber:core;
            ring.enabled=true;
            crystals[i].position=p;
        }
    }

    private void Strike()
    {
        phase=Phase.Impact;
        remaining=BreakTime;
        bool hit=false,allyHit=false;
        for(int i=0;i<count;i++)
        {
            if(!melee)
            {
                crystals[i].localScale=Vector3.one;
                crystals[i].gameObject.SetActive(true);
            }
            hit |= Flat(player.position-zones[i]).sqrMagnitude<=radius*radius;
            if(!melee && ally && ally.ModelRoot)
                allyHit |= Flat(ally.ModelRoot.position-zones[i]).sqrMagnitude<=radius*radius;
        }
        // Overlapping circles are a single attack. HealthSystem handles dodge invulnerability.
        if(hit) keeper.TakeDamage(melee?fistDamage:iceDamage);
        if(allyHit && ally.DragonHealth && !keeper.IsDead) ally.DragonHealth.TakeDamage(18);
    }

    private void ClearZones()
    {
        foreach(var line in borders) if(line) line.enabled=false;
        foreach(var spike in crystals) if(spike) spike.gameObject.SetActive(false);
    }

    private void Fall()
    {
        ClearZones();
        body.enabled=false;
        phase=Phase.Fallen;
        remaining=1.3f;
    }

    private void OnGUI()
    {
        if(!hp || hp.IsDead || !keeper || keeper.IsDead || Time.timeScale<=0) return;
        var old=GUI.matrix;
        var tint=GUI.color;
        float k=Mathf.Min(Screen.width/1120f,Screen.height/720f);
        if(k<=0) return;
        GUI.matrix=Matrix4x4.Scale(new Vector3(k,k,1));
        float x=Screen.width/(2*k)-185;
        GUI.color=new Color(.024f,.065f,.14f,.93f);
        GUI.DrawTexture(new Rect(x,15,370,69),Texture2D.whiteTexture);
        GUI.color=enraged?new Color(.67f,.55f,1):new Color(.25f,.86f,1);
        GUI.DrawTexture(new Rect(x+10,46,350*hp.HealthPercent,8),Texture2D.whiteTexture);
        GUI.color=Color.white;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=16,fontStyle=FontStyle.Bold};
        GUI.Label(new Rect(x,17,370,26),"CRYOMOR   /   "+Mathf.CeilToInt(hp.CurrentHealth)+" HP",style);
        style.fontSize=13;
        string hint=phase==Phase.Aim ? (melee?"Hantaman fisik  /  Mundur!":"Pilar es  /  Keluar dari lingkaran!") :
            phaseBanner>0 ? "Amukan es  /  Serangan lebih cepat" : phase==Phase.Recover ? "Serang sekarang!" : "Penguasa Kedalaman Es";
        GUI.Label(new Rect(x,55,370,24),hint,style);
        GUI.matrix=old;
        GUI.color=tint;
    }

    private void OnDestroy()
    {
        foreach(var line in borders) if(line) Destroy(line.gameObject);
        foreach(var spike in crystals) if(spike) Destroy(spike.gameObject);
        foreach(var mat in owned) if(mat) Destroy(mat);
        if(shardMesh) Destroy(shardMesh);
    }
}
