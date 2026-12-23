using UnityEngine.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

[DisallowMultipleComponent]
public class DragonCompanion : MonoBehaviour
{
    [Header("Companion Settings")]
    public string dragonName = "Ignis";
    public float followSpeed = 6f;
    public float hoverHeight = 2.2f;
    public float followDistance = 1.8f;
    public float teleportDistance = 12f;

    [Header("Automatic Fireball")]
    public float detectionRange = 7f;
    public float fireballDamage = 15f;
    public float fireballCooldown = 2.5f;
    public float fireballSpeed = 12f;

    [Header("Fire Breath Skill")]
    public float skillDamage = 35f;
    public float skillRange = 5f;
    public float skillAngle = 100f;
    public float skillCooldown = 8f;

    private Transform player;
    private HealthSystem playerHealth;

    private Transform dragon { get => current==null ? default : current.dragon; set => current.dragon=value; }
    public Transform ModelRoot => dragon;
    private Transform visual { get => current==null ? default : current.visual; set => current.visual=value; }
    private Transform leftWing { get => current==null ? default : current.leftWing; set => current.leftWing=value; }
    private Transform rightWing { get => current==null ? default : current.rightWing; set => current.rightWing=value; }
    private Transform tail { get => current==null ? default : current.tail; set => current.tail=value; }
    private Transform mouth { get => current==null ? default : current.mouth; set => current.mouth=value; }

    private Material bodyMaterial { get => current==null ? default : current.bodyMaterial; set => current.bodyMaterial=value; }
    private Material bellyMaterial { get => current==null ? default : current.bellyMaterial; set => current.bellyMaterial=value; }
    private Material wingMaterial { get => current==null ? default : current.wingMaterial; set => current.wingMaterial=value; }
    private Material hornMaterial { get => current==null ? default : current.hornMaterial; set => current.hornMaterial=value; }
    private Material eyeMaterial { get => current==null ? default : current.eyeMaterial; set => current.eyeMaterial=value; }
    private Material fireMaterial { get => current==null ? default : current.fireMaterial; set => current.fireMaterial=value; }

    private float attackTimer { get => current==null ? default : current.attackTimer; set => current.attackTimer=value; }
    private float skillTimer { get => current==null ? default : current.skillTimer; set => current.skillTimer=value; }
    private float scanTimer;
    private float breathTimer;

    private DungeonEnemy currentTarget;
    private bool initialized;
    public HealthSystem DragonHealth { get => current==null ? default : current.DragonHealth; private set => current.DragonHealth=value; }
    private float recovery { get => current==null ? default : current.recovery; set => current.recovery=value; }
    // GDD 4.1.2.9. The level in NdogSave is the single source of truth.
    public const int YoungLevel = 4;
    public const int AncientLevel = 6;

    public static int StageFor(int level)
    {
        return level >= AncientLevel ? 3 : level >= YoungLevel ? 2 : 1;
    }

    public int EvolutionStage { get => current==null ? default : current.EvolutionStage; private set => current.EvolutionStage=value; }
    public string FormName => EvolutionStage == 3 ? "Ancient "+dragonName :
        EvolutionStage == 2 ? "Young "+dragonName : "Baby "+dragonName;
    public int NextEvolution => EvolutionStage == 1 ? YoungLevel :
        EvolutionStage == 2 ? AncientLevel : 0;
    private int Training => route ? DragonTraining.Rank(route.Profile,Active) : 0;
    public float IgnisMaxHP => DragonTraining.HP(EvolutionStage,Training);
    public float FireballPower => DragonTraining.Shot(fireballDamage,CurrentLevel,EvolutionStage,Training);
    public float BreathPower => DragonTraining.Skill(skillDamage,CurrentLevel,EvolutionStage,Training);
    public float BreathCooldown => DragonTraining.Cooldown(skillCooldown,EvolutionStage);
    internal void RefreshTraining(NdogDragon id)
    {
        var rig=team[(int)id];
        if(rig!=null && rig.DragonHealth)
            rig.DragonHealth.ResizeKeepingPercent(DragonTraining.HP(rig.EvolutionStage,DragonTraining.Rank(route.Profile,id)));
    }
    private float ShotDelay => Mathf.Max(.1f,fireballCooldown - .2f * (EvolutionStage - 1));
    private float Size => EvolutionStage == 3 ? 1.28f : EvolutionStage == 2 ? 1.14f : 1f;
    private Light glow { get => current==null ? default : current.glow; set => current.glow=value; }
    private Mesh crestMesh;
    private Transform crown { get => current==null ? default : current.crown; set => current.crown=value; }
    private Transform tailFire { get => current==null ? default : current.tailFire; set => current.tailFire=value; }
    private float banner;
    private bool pendingFlash;

    private sealed class Rig
    {
        public Transform dragon;
        public Transform visual;
        public Transform leftWing;
        public Transform rightWing;
        public Transform tail;
        public Transform mouth;
        public Transform crown;
        public Transform tailFire;
        public Material bodyMaterial;
        public Material bellyMaterial;
        public Material wingMaterial;
        public Material hornMaterial;
        public Material eyeMaterial;
        public Material fireMaterial;
        public Light glow;
        public float attackTimer;
        public float skillTimer;
        public float recovery;
        public int EvolutionStage;
        public HealthSystem DragonHealth;
    }
    [Header("Dragon switching")]
    [Min(.1f)] public float switchCooldown = 5f;
    private readonly Rig[] team = new Rig[3];
    private Rig current;
    private CampJourney route;
    private DungeonInventory inventory;
    private float switchLeft;
    private int generation;
    public float SwitchRemaining => switchLeft;
    private bool displayOnly;
    private NdogDragon displayId;
    private int displayLevel;
    internal bool CanVisitSanctuary => initialized && !aiming && stormAge<0 && breathTimer<=0;
    public NdogDragon Active => displayOnly ? displayId : progression ? progression.ActiveDragon : NdogDragon.Ignis;
    public string SkillName => DragonTraining.Ability(Active);
    public Color Tint => Palette(Active);
    public Color NextTint => Palette(NextDragon);
    public bool CanCycle => initialized && progression && progression.HasDragon(NdogDragon.Glacius);
    private static Color Palette(NdogDragon id) => id==NdogDragon.Glacius ?
        new Color(.47f,.93f,1f) : id==NdogDragon.Voltra ? new Color(1f,.94f,.25f) :
        new Color(1f,.7f,.28f);
    public NdogDragon NextDragon
    {
        get
        {
            if (!initialized || !progression) return Active;
            for (int i=1;i<3;i++)
            {
                var id=(NdogDragon)(((int)Active+i)%3);
                if (progression.HasDragon(id)) return id;
            }
            return Active;
        }
    }

    public bool Cycle() => TrySwitch(NextDragon);

    public bool TrySwitch(NdogDragon id)=>SwitchTo(id,false);
    internal bool ChooseAtSanctuary(NdogDragon id)=>SwitchTo(id,true);

    private bool SwitchTo(NdogDragon id,bool inside)
    {
        if(inside && (!route || !route.AtSanctuary || !route.Profile.Owns(id)))return false;
        if (!initialized || !isActiveAndEnabled || !progression || !route || !route.enabled ||
            !playerHealth || playerHealth.IsDead || (!inside && Time.timeScale<=0) ||
            (inventory && inventory.IsOpen) || id==Active || switchLeft>0 || stormAge>=0 ||
            !progression.HasDragon(id)) return false;
        var puzzle=GetComponent<DungeonPuzzleSystem>();
        if (puzzle && puzzle.LevelCompleted) return false;
        if (!route.AcceptChoice(id)) return false;
        var position=dragon.position;
        var rotation=dragon.rotation;
        CancelAim();
        EndStorm();
        dragon.gameObject.SetActive(false);
        generation++;
        progression.SelectDragon(id);
        ActivateRig();
        dragon.SetPositionAndRotation(position,rotation);
        switchLeft=Mathf.Max(.1f,switchCooldown);
        currentTarget=null;
        scanTimer=breathTimer=banner=0;
        pendingFlash=false;
        MobileInput.ConsumeSkill();
        route.DragonChanged();
        return true;
    }

    // Only called after the final save. The other dragons are visual actors.
    internal Transform[] EndingCast()
    {
        CancelAim();
        EndStorm();
        var saved=Active;
        var cast=new Transform[3];
        for(int i=0;i<3;i++)
        {
            progression.SelectDragon((NdogDragon)i);
            ActivateRig();
            visual.gameObject.SetActive(true);
            cast[i]=dragon;
        }
        progression.SelectDragon(saved);
        ActivateRig();
        visual.gameObject.SetActive(true);
        return cast;
    }

    internal void EndingWings(float t)
    {
        for(int i=0;i<team.Length;i++)
        {
            var rig=team[i];
            if(rig==null) continue;
            float flap=20*Mathf.Sin(t*6+i);
            rig.leftWing.localRotation=Quaternion.Euler(0,0,flap);
            rig.rightWing.localRotation=Quaternion.Euler(0,0,-flap);
        }
    }

    private void ActivateRig()
    {
        int index=(int)Active;
        dragonName=Active.ToString();
        current=team[index];
        if (current==null)
        {
            current=team[index]=new Rig();
            CreateMaterials();
            CreateDragon();
            dragon.name=dragonName+" - Companion";
            DragonHealth=dragon.gameObject.AddComponent<HealthSystem>();
            var owner=current;
            DragonHealth.OnDeath+=hp=>
            {
                owner.recovery=10f;
                owner.visual.gameObject.SetActive(false);
                if (owner==current) { generation++; currentTarget=null; }
            };
            SyncEvolution(true);
            if (Active==NdogDragon.Glacius)
            {
                for (int i=-2;i<=2;i++)
                    Crest(visual,new Vector3(i*.11f,.48f,.38f),.07f,.39f-.06f*Mathf.Abs(i),-i*18f,fireMaterial);
            }
            if (Active==NdogDragon.Voltra)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    var wing=side<0?leftWing:rightWing;
                    for(int i=0;i<3;i++)
                        Part("Spark",PrimitiveType.Cube,new Vector3(side*(.49f+.14f*i),.1f,-.16f*i),
                             new Vector3(.25f,.055f,.07f),fireMaterial,wing).transform.localRotation=
                             Quaternion.Euler(0,side*(i==1?-36f:48f),0);
                }
            }
        }
        dragon.gameObject.SetActive(true);
        visual.gameObject.SetActive(!DragonHealth.IsDead);
    }

    private void ElementColors()
    {
        if (Active==NdogDragon.Ignis) return;
        bool frost=Active==NdogDragon.Glacius;
        bodyMaterial.color=frost ? new Color(.18f,.72f,.98f) : new Color(1,.66f,.045f);
        bellyMaterial.color=frost ? Color.white : new Color(1,.95f,.53f);
        wingMaterial.color=frost ? new Color(.08f,.35f,.78f) : new Color(.22f,.14f,.4f);
        hornMaterial.color=frost ? Color.white : new Color(1,.89f,.25f);
        fireMaterial.color=glow.color=Tint;
        fireMaterial.SetColor("_EmissionColor",Tint*2.4f);
    }

    private void TickBench(float dt)
    {
        switchLeft=Mathf.Max(0,switchLeft-dt);
        foreach (var r in team)
        {
            if (r==null || r==current) continue;
            r.skillTimer=Mathf.Max(0,r.skillTimer-dt);
            r.attackTimer=Mathf.Max(0,r.attackTimer-dt);
            if (!r.DragonHealth.IsDead) continue;
            r.recovery=Mathf.Max(0,r.recovery-dt);
            if (r.recovery<=0) r.DragonHealth.Initialize(r.DragonHealth.MaxHealth);
        }
    }

    // Element receivers in future dungeons can subscribe without accepting a fire cast.
    public event System.Action<NdogDragon,Vector3,Vector3,float,float> ElementCast;
    [Header("Voltra / Skyfall")]
    [Min(1f)] public float stormRange = 8f;
    [Min(.5f)] public float stormRadius = 3.2f;
    [Range(.2f,.85f)] public float chargeTime = .43f;

    private Transform stormFX;
    private Material lightningCore, lightningGold;
    private Light strikeLight;
    private LineRenderer[] strokes;
    private Vector3 strikePoint, castOrigin, castFacing;
    private float stormAge=-1f, storedPower, windup, radius;
    private int stormCast;
    private bool struck, echoed;
    private const float EchoDelay=.24f;

    private void PrepareStorm()
    {
        if (stormFX) return;
        stormFX=new GameObject("Voltra | Skyfall").transform;
        stormFX.SetParent(transform,false);
        lightningCore=new Material(fireMaterial);
        lightningGold=new Material(fireMaterial);
        lightningCore.color=new Color(1f,1f,.94f);
        lightningGold.color=new Color(1f,.55f,.025f);
        lightningCore.SetColor("_EmissionColor",new Color(5f,5f,3.5f));
        lightningGold.SetColor("_EmissionColor",new Color(2.8f,1.1f,.04f));
        strokes=new LineRenderer[22];
        for(int i=0;i<strokes.Length;i++)
        {
            var line=new GameObject("Discharge "+i).AddComponent<LineRenderer>();
            line.transform.SetParent(stormFX,false);
            line.useWorldSpace=true;
            line.sharedMaterial=(i==10 || i==12 || i==15 || i==18 || i==20)
                ? lightningGold : lightningCore;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows=false;
            line.numCornerVertices=1;
            line.enabled=false;
            strokes[i]=line;
        }
        strikeLight=stormFX.gameObject.AddComponent<Light>();
        strikeLight.type=LightType.Point;
        strikeLight.shadows=LightShadows.None;
        strikeLight.range=6;
        strikeLight.color=new Color(1f,.78f,.25f);
    }

    private bool aiming, touchAim, releaseAim, manualAim;
    private Vector2 mouseStart, dragAim;
    private float heldAge;
    private readonly RaycastHit[] groundHits = new RaycastHit[32];
    public bool AimingSkyfall => aiming;

    private bool AimAllowed()
    {
        if (!initialized || !isActiveAndEnabled || !player || !playerHealth ||
            playerHealth.IsDead || !progression || Active!=NdogDragon.Voltra ||
            !DragonHealth || DragonHealth.IsDead || Time.timeScale<=0 ||
            (inventory && inventory.IsOpen) || skillTimer>0 || stormAge>=0) return false;
        var puzzle=GetComponent<DungeonPuzzleSystem>();
        return !puzzle || !puzzle.LevelCompleted;
    }

    public bool StartTouchAim() => StartAim(true);
    public void DragTouchAim(Vector2 delta)
    {
        if(!aiming || !touchAim || releaseAim) return;
        manualAim=true;
        dragAim=Vector2.ClampMagnitude(delta,1f);
    }
    public void FinishTouchAim(bool cancel)
    {
        if(!aiming || !touchAim) return;
        if(cancel) CancelAim();
        else releaseAim=true;
    }

    private bool StartAim(bool touch)
    {
        if(aiming || !AimAllowed()) return false;
        PrepareStorm();
        stormFX.gameObject.SetActive(true);
        strikeLight.intensity=0;
        foreach(var line in strokes) line.enabled=false;
        mouseStart=Mouse.current!=null ? Mouse.current.position.ReadValue() : Vector2.zero;
        touchAim=touch;
        manualAim=releaseAim=false;
        heldAge=0;
        aiming=true;
        GetComponent<DungeonAudio>()?.Play(DungeonCue.Charge);
        radius=Mathf.Max(.5f,stormRadius);
        windup=Mathf.Clamp(chargeTime,.2f,.85f);
        AimAtKeeper();
        return true;
    }

    private void CancelAim()
    {
        if(!aiming) return;
        aiming=releaseAim=manualAim=touchAim=false;
        EndStorm();
    }
    private void OnDisable() => CancelAim();
    private void OnApplicationFocus(bool focused) { if(!focused) CancelAim(); }
    private void OnApplicationPause(bool paused) { if(paused) CancelAim(); }

    private void AimAtKeeper()
    {
        Vector3 origin=player.position;
        castOrigin=origin;
        castFacing=Vector3.ProjectOnPlane(player.forward,Vector3.up).normalized;
        float reach=Mathf.Max(1,stormRange);
        Vector3 offset=Vector3.zero;
        if(!touchAim && Mouse.current!=null)
        {
            Vector2 cursor=Mouse.current.position.ReadValue();
            if((cursor-mouseStart).sqrMagnitude>36f) manualAim=true;
            if(manualAim && Camera.main)
            {
                Ray ray=Camera.main.ScreenPointToRay(cursor);
                if(new Plane(Vector3.up,origin).Raycast(ray,out float distanceToFloor))
                    offset=Vector3.ClampMagnitude(ray.GetPoint(distanceToFloor)-origin,reach);
            }
        }
        else if(touchAim && manualAim)
        {
            var cam=Camera.main;
            Vector3 right=cam ? Vector3.ProjectOnPlane(cam.transform.right,Vector3.up).normalized : Vector3.right;
            offset=(right*dragAim.x+Vector3.Cross(right,Vector3.up)*dragAim.y)*reach;
        }
        if(manualAim)
        {
            offset.y=0;
            if(offset.sqrMagnitude>.001f) castFacing=offset.normalized;
            strikePoint=origin+offset;
        }
        else
        {
            // Same assisted targeting as a quick tap.
            float best=float.PositiveInfinity;
            strikePoint=origin+castFacing*Mathf.Min(4.5f,reach);
            foreach(var foe in progression.Enemies)
            {
                if (!IsValidTarget(foe)) continue;
                Vector3 delta=foe.transform.position-origin;
                if(Mathf.Abs(delta.y)>2.5f) continue;
                delta.y=0;
                float distance=delta.magnitude;
                if(distance>reach) continue;
                float score=distance+(1-Vector3.Dot(delta.normalized,castFacing))*reach*.75f;
                if(score>=best) continue;
                best=score;
                strikePoint=foe.transform.position;
            }
        }
        var ruins=GetComponent<StormboundRuins>();
        if(ruins && ruins.CanAim(origin,castFacing,reach,skillAngle) &&
           (!manualAim || Vector3.ProjectOnPlane(strikePoint-ruins.Target,Vector3.up).sqrMagnitude<=1.9f*1.9f))
            strikePoint=ruins.Target;
        Vector3 groundProbe=strikePoint;
        groundProbe.y=origin.y+2f;
        float groundY=origin.y;
        float nearest=float.MaxValue;
        int hits=Physics.RaycastNonAlloc(groundProbe,Vector3.down,groundHits,5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<hits;i++)
        {
            var hit=groundHits[i];
            if (hit.normal.y<.7f || hit.collider.GetComponentInParent<HealthSystem>()) continue;
            float d=Mathf.Abs(hit.point.y-origin.y);
            if (d<nearest) { nearest=d; groundY=hit.point.y; }
        }
        strikePoint.y=groundY+.09f;
    }

    private void TickAim()
    {
        if(!AimAllowed()) { CancelAim(); return; }
        if(!touchAim)
        {
            var keys=Keyboard.current;
            if(keys==null) { CancelAim(); return; }
            if(keys.eKey.wasReleasedThisFrame) releaseAim=true;
            else if(!keys.eKey.isPressed) { CancelAim(); return; }
        }
        if(releaseAim)
        {
            // Lock the last visible preview. Do not pick another enemy on release.
            aiming=touchAim=manualAim=releaseAim=false;
            skillTimer=BreathCooldown;
            storedPower=BreathPower;
            stormCast=generation;
            struck=echoed=false;
            stormAge=windup;
            breathTimer=EchoDelay+.30f;
            attackTimer=Mathf.Max(attackTimer,breathTimer);
            return;
        }
        heldAge+=Time.deltaTime;
        AimAtKeeper();
        float pulse=.5f+.5f*Mathf.Sin(heldAge*7f);
        Ring(10,radius,.065f+.025f*pulse);
        Ring(11,.22f+.06f*pulse,.043f);
        for(int i=0;i<4;i++)
        {
            Vector3 axis=Quaternion.Euler(0,90*i,0)*Vector3.forward;
            Bolt(12+i,strikePoint+axis*(radius*.79f),strikePoint+axis*radius,.07f,0,i,1);
        }
        BodyCharge(Mathf.FloorToInt(heldAge*24f),Mathf.Clamp01(heldAge/windup));
        strikeLight.transform.position=visual.position+Vector3.up*.65f;
        strikeLight.intensity=1.2f+pulse;
    }

    private void StormHit(bool echo)
    {
        // A single hit per enemy per pulse. The delayed pulse is an area check.
        var list=progression.Enemies;
        for(int i=list.Count-1;i>=0;i--)
        {
            var foe=list[i];
            if(!IsValidTarget(foe)) continue;
            var delta=foe.transform.position-strikePoint;
            if(Mathf.Abs(delta.y)>2.6f) continue;
            delta.y=0;
            float u=delta.magnitude/radius;
            if(u>1f) continue;
            float strength=echo ? .38f : u<=.46f ? 1f : .58f;
            foe.Health.TakeDamage(storedPower*strength);
        }
    }

    // Stable noise keeps cosmetic flashes independent from the game's loot RNG.
    private static float Spark(int seed)
    {
        float n=Mathf.Sin(seed*7.217f)*471.83f;
        return 2f*(n-Mathf.Floor(n))-1f;
    }

    private void Bolt(int index,Vector3 from,Vector3 to,float width,float scatter,int seed,int count=8)
    {
        var l=strokes[index];
        l.enabled=true;
        l.positionCount=count;
        l.startWidth=width;
        l.endWidth=width*.57f;
        for(int i=0;i<count;i++)
        {
            float u=i/(count-1f);
            int k=seed+i*19;
            var jitter=new Vector3(Spark(k),Spark(k+1)*.55f,Spark(k+2));
            l.SetPosition(i,Vector3.Lerp(from,to,u)+jitter*(scatter*Mathf.Sin(u*Mathf.PI)));
        }
    }

    private void Ring(int index,float size,float width)
    {
        var l=strokes[index];
        l.enabled=true;
        l.positionCount=49;
        l.startWidth=l.endWidth=width;
        for(int i=0;i<=48;i++)
        {
            float a=i*Mathf.PI/24;
            l.SetPosition(i,strikePoint+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*size);
        }
    }

    private void BodyCharge(int frame,float charge)
        {
            // Attached to the animated anatomy. Nothing connects the mouth to the target.
            for(int side=0;side<2;side++)
            {
                int s=side*2-1, n=side*5;
                var wing=side==0?leftWing:rightWing;
                Vector3 horn=visual.TransformPoint(.19f*s,.82f,.4f);
                Vector3 back=visual.TransformPoint(.25f*s,.28f,.05f);
                Vector3 tip=wing.TransformPoint(1.05f*s,.1f,-.10f);
                Vector3 edge=wing.TransformPoint(.85f*s,.04f,-.65f);
                Vector3 hip=visual.TransformPoint(.23f*s,.15f,-.34f);
                float w=.018f+.03f*charge;
                int k=frame*47+side*129;
                Bolt(n,horn,back,w,.087f,k);
                Bolt(n+1,back,tip,w,.102f,k+6);
                Bolt(n+2,tip,edge,w,.086f,k+11);
                Bolt(n+3,edge,hip,w,.104f,k+29);
                Bolt(n+4,hip,tailFire.position,w,.115f,k+36);
            }
        }

    private void LateUpdate()
    {
        if(aiming) TickAim();
        if(stormAge<0) return;
        var puzzle=GetComponent<DungeonPuzzleSystem>();
        if(stormCast!=generation || Active!=NdogDragon.Voltra || !playerHealth ||
            playerHealth.IsDead || DragonHealth.IsDead || (puzzle && puzzle.LevelCompleted))
        { EndStorm(); return; }
        if(Time.timeScale<=0) return;
        if(struck) stormAge+=Time.deltaTime;
        float t=stormAge-windup;
        foreach(var line in strokes) line.enabled=false;
        int frame=Mathf.FloorToInt(stormAge*24f);
        float charge=Mathf.Clamp01(stormAge/windup);
        if(t<.13f) BodyCharge(frame,charge);
        if(!struck)
        {
            struck=true;
            GetComponent<DungeonAudio>()?.Play(DungeonCue.Thunder);
            ElementCast?.Invoke(NdogDragon.Voltra,castOrigin,castFacing,stormRange,skillAngle);
            var ruins=GetComponent<StormboundRuins>();
            if(ruins) ruins.LightningHit(strikePoint,castOrigin,castFacing,stormRange,skillAngle);
            StormHit(false);
        }
        if(t>=EchoDelay && !echoed) { echoed=true; StormHit(true); }
        float pulse=echoed ? t-EchoDelay : t;
        if(pulse>.34f) { EndStorm(); return; }
        float flash=Mathf.Clamp01(1-pulse/.20f)*(echoed ? .67f:1f);
        strikeLight.transform.position=strikePoint+Vector3.up*1.5f;
        strikeLight.intensity=flash*9;
        float f=Mathf.Clamp01(pulse/.34f);
        Ring(10,radius*Mathf.Sqrt(f),.125f*(1-f));
        if (flash<=0) return;
        Vector3 sky=strikePoint+new Vector3(echoed?-.8f:.5f,10f,.45f);
        int key=frame*51;
        Bolt(12,sky,strikePoint,.43f*flash,.48f,key,19);
        Vector3 lift=Camera.main ? -Camera.main.transform.forward*.024f : Vector3.up*.018f;
        Bolt(13,sky+lift,strikePoint+lift,.24f*flash,.48f,key,19);

        for(int j=0;j<3;j++)
        {
            Vector3 start=strokes[12].GetPosition(8+j*3);
            float a=2.0944f*j+stormCast;
            Vector3 end=strikePoint+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(1.4f+.3f*j);
            Bolt(14+j,start,end,.11f*flash,.29f,key+j+22);
        }
        for(int j=0;j<5;j++)
        {
            float a=j*1.25664f+(echoed ? .6f:0);
            Vector3 end=strikePoint+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius;
            Bolt(17+j,strikePoint,end,.09f*flash,.22f,key+3*j);
        }
    }

    private void EndStorm()
    {
        stormAge=-1;
        if(stormFX) stormFX.gameObject.SetActive(false);
    }

    private void SyncEvolution(bool loading)
    {
        int next = StageFor(CurrentLevel);
        if (next == EvolutionStage) return;
        int old = EvolutionStage;
        EvolutionStage = next;
        if (loading) DragonHealth.Initialize(IgnisMaxHP);
        else DragonHealth.ResizeKeepingPercent(IgnisMaxHP);

        // Separate tiers so a jump straight to III also builds tier II parts.
        if (old < 2 && next >= 2) AddYoungDetails();
        if (old < 3 && next >= 3) AddAncientDetails();
        visual.localScale = Vector3.one * Size;
        float span = next == 3 ? 1.26f : next == 2 ? 1.13f : 1f;
        leftWing.localScale = rightWing.localScale = new Vector3(span,1f,span);
        tail.localScale = new Vector3(1f,1f,1f + .1f*(next-1));
        tailFire.localScale = new Vector3(.18f,.30f,.18f) * (1f+.32f*(next-1));
        if (next >= 2)
        {
            bool ancient = next == 3;
            bodyMaterial.color = ancient ? new Color(.74f,.064f,.032f) : new Color(.96f,.14f,.022f);
            wingMaterial.color = ancient ? new Color(.38f,.024f,.042f) : new Color(.69f,.064f,.024f);
            hornMaterial.color = ancient ? new Color(1f,.68f,.19f) : new Color(1f,.8f,.38f);
            fireMaterial.SetColor("_EmissionColor", ancient ?
                new Color(5f,2.2f,.22f) : new Color(4f,1.45f,.10f));
        }
        glow.intensity = 1.5f + .3f*(next-1);
        glow.range = 3f + .4f*(next-1);
        ElementColors();
        pendingFlash = !loading && next > old;
    }

    // A tapered, swept six-sided horn. Shared by the crest, wing tips and tail.
    private Mesh HornMesh()
    {
        if (crestMesh != null) return crestMesh;
        crestMesh = new Mesh { name = "Ignis - swept crest" };
        const int n = 6;
        var v = new Vector3[2*n+1];
        var tris = new int[9*n];
        for (int i=0;i<n;i++)
        {
            float a = 2f*Mathf.PI*i/n;
            v[i] = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            v[i+n] = v[i]*.57f + new Vector3(0,.58f,-.38f);
            int j = (i+1)%n, k = i*9;
            tris[k]=i; tris[k+1]=i+n; tris[k+2]=j;
            tris[k+3]=j; tris[k+4]=i+n; tris[k+5]=j+n;
            tris[k+6]=i+n; tris[k+7]=2*n; tris[k+8]=j+n;
        }
        v[2*n] = new Vector3(0,1,-1.55f);
        crestMesh.vertices=v;
        crestMesh.triangles=tris;
        crestMesh.RecalculateNormals();
        crestMesh.RecalculateBounds();
        return crestMesh;
    }

    private void Crest(Transform parent,Vector3 pos,float radius,float length,
        float lean,Material mat,float pitch=-22f)
    {
        var part = new GameObject("Ignis crest");
        part.transform.SetParent(parent,false);
        part.transform.localPosition=pos;
        part.transform.localScale=new Vector3(radius,length,radius);
        part.transform.localRotation=Quaternion.Euler(pitch,0,lean);
        part.AddComponent<MeshFilter>().sharedMesh=HornMesh();
        part.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }

    private void AddYoungDetails()
    {
        foreach (Transform child in visual)
            if (child.name == "Horn") child.gameObject.SetActive(false);
        for (int sign=-1;sign<=1;sign+=2)
        {
            Crest(visual,new Vector3(sign*.17f,.57f,.46f),.105f,.43f,-sign*22f,hornMaterial);
            Transform wing=sign<0 ? leftWing : rightWing;
            Crest(wing,new Vector3(sign*.45f,.14f,.14f),.055f,.2f,-sign*38f,hornMaterial);
            Part("Wing spar",PrimitiveType.Sphere,new Vector3(sign*.75f,.125f,.025f),
                new Vector3(.68f,.056f,.065f),hornMaterial,wing).transform.localRotation=
                Quaternion.Euler(0,sign*23f,-sign*4f);
        }
        for (int i=0;i<4;i++)
            Crest(visual,new Vector3(0,.27f-.018f*i,.18f-.15f*i),
                .083f,.24f-.024f*i,0,hornMaterial,-32f);
    }

    private void AddAncientDetails()
    {
        crown = new GameObject("Crown of embers").transform;
        crown.SetParent(visual,false);
        crown.localPosition=new Vector3(0,.63f,.57f);
        Crest(crown,Vector3.zero,.084f,.36f,0,fireMaterial,-14f);
        for (int sign=-1;sign<=1;sign+=2)
        {
            Crest(crown,new Vector3(sign*.085f,0,0),.052f,.235f,-sign*23f,fireMaterial);
            Crest(visual,new Vector3(sign*.25f,.42f,.46f),.089f,.34f,-sign*56f,hornMaterial,-48f);
            Transform wing=sign<0 ? leftWing : rightWing;
            Crest(wing,new Vector3(sign*.98f,.09f,-.08f),.05f,.245f,-sign*67f,fireMaterial,-58f);
            Crest(wing,new Vector3(sign*.79f,0,-.56f),.054f,.22f,-sign*27f,fireMaterial,-75f);
            Crest(tail,new Vector3(sign*.05f,.16f,-.86f),.072f,.32f,-sign*38f,fireMaterial,-48f);
        }
        for (int i=0;i<3;i++)
            Crest(tail,new Vector3(0,.13f+.019f*i,-.14f-i*.215f),.053f,.14f,0,fireMaterial,-46f);
    }

    private IEnumerator EvolutionBurst()
    {
        // Keep gameplay running. Use scaled time so Pause also pauses the burst.
        Rig source=current;
        int cast=generation;
        float originalSize=Size;
        const int count=12;
        var motes=new Transform[count];
        for (int i=0;i<count;i++)
            motes[i]=CreateFireOrb(dragon.position,.06f).transform;
        float elapsed=0f;
        float baseLight=1.5f+.3f*(EvolutionStage-1);
        while (cast==generation && elapsed<1.3f && !DragonHealth.IsDead && !playerHealth.IsDead)
        {
            float u=elapsed/1.3f;
            float pulse=Mathf.Sin(u*Mathf.PI);
            glow.intensity=baseLight+2.7f*pulse;
            visual.localScale=Vector3.one*Size*(1f+.09f*pulse);
            for (int i=0;i<count;i++)
            {
                float a=2f*Mathf.PI*i/count+u*3.4f;
                float radius=.48f+u*.94f;
                motes[i].position=dragon.position+new Vector3(radius*Mathf.Cos(a),
                    -.56f+1.9f*u+.17f*Mathf.Sin(3*a),radius*Mathf.Sin(a));
                motes[i].localScale=Vector3.one*(.105f*pulse);
            }
            yield return null;
            elapsed+=Time.deltaTime;
        }
        foreach (var mote in motes) if (mote) Destroy(mote.gameObject);
        source.visual.localScale=Vector3.one*originalSize;
        source.glow.intensity=baseLight;
    }


    public void HitByEruption(Vector3 center, float radius)
    {
        if (!isActiveAndEnabled || !initialized || DragonHealth.IsDead || playerHealth.IsDead) return;
        Vector3 delta = dragon.position - center;
        delta.y = 0f;
        if (delta.sqrMagnitude <= radius * radius) DragonHealth.TakeDamage(18f);
    }

    private CombatSystem progression;
    private int CurrentLevel => displayOnly ? displayLevel : progression == null ? 1 : progression.DragonLevel;

    public void Initialize(Transform target)
    {
        if (initialized || target == null)
            return;

        progression = GetComponent<CombatSystem>();
        player = target;
        playerHealth = player.GetComponent<HealthSystem>();

        route=GetComponent<CampJourney>();
        inventory=GetComponent<DungeonInventory>();
        ActivateRig();

        initialized = true;
    }

    private void Update()
    {
DungeonPuzzleSystem puzzle =
    GetComponent<DungeonPuzzleSystem>();

if (puzzle != null && puzzle.LevelCompleted)
    return;

        if (!initialized || player == null)
            return;

        if (playerHealth != null && playerHealth.IsDead)
            return;

        if(route && route.InSanctuary)
        {
            switchLeft=Mathf.Max(0,switchLeft-Time.unscaledDeltaTime);
            return;
        }
        if (Time.timeScale<=0) return;
        float dt = Time.deltaTime;
        TickBench(dt);
        var keys=Keyboard.current;
        if (keys!=null && CanCycle)
        {
            if(keys.tabKey.wasPressedThisFrame) Cycle();
            else if(keys.digit1Key.wasPressedThisFrame) TrySwitch(NdogDragon.Ignis);
            else if(keys.digit2Key.wasPressedThisFrame) TrySwitch(NdogDragon.Glacius);
            else if(keys.digit3Key.wasPressedThisFrame) TrySwitch(NdogDragon.Voltra);
        }
        SyncEvolution(false);
        banner = Mathf.Max(0f,banner-dt);
        if (pendingFlash && !DragonHealth.IsDead)
        {
            pendingFlash=false;
            banner=2.8f;
            StartCoroutine(EvolutionBurst());
        }

        attackTimer = Mathf.Max(0f, attackTimer - dt);
        skillTimer = Mathf.Max(0f, skillTimer - dt);
        scanTimer -= dt;
        breathTimer = Mathf.Max(0f, breathTimer - dt);

        if (DragonHealth.IsDead)
        {
            MobileInput.ConsumeSkill();
            FollowPlayer();
            recovery = Mathf.Max(0f, recovery - dt);
            if (recovery <= 0f)
            {
                DragonHealth.Initialize(IgnisMaxHP);
                visual.gameObject.SetActive(true);
            }
            return;
        }

        // Scan musuh secara berkala.
        if (scanTimer <= 0f)
        {
            currentTarget = FindNearestEnemy();
            scanTimer = 0.25f;
        }

        FollowPlayer();
        AnimateDragon();

        Keyboard keyboard = Keyboard.current;

bool keyboardSkill =
    keyboard != null &&
    keyboard.eKey.wasPressedThisFrame;

bool mobileSkill = MobileInput.ConsumeSkill();

if ((keyboardSkill || mobileSkill) && stormAge<0 &&
    skillTimer <= 0f)
{
    if(Active==NdogDragon.Voltra)
    {
        if(keyboardSkill) StartAim(false);
    }
    else FireBreath();
}

        // Serangan otomatis.
        if (!aiming && IsValidTarget(currentTarget) &&
            attackTimer <= 0f &&
            breathTimer <= 0f)
        {
            float distance = Vector3.Distance(
                dragon.position,
                currentTarget.transform.position
            );

            if (distance <= detectionRange + 2f)
            {
                StartCoroutine(
                    FireballRoutine(currentTarget)
                );

                attackTimer = ShotDelay;
            }
        }
    }

    private void FollowPlayer()
    {
        Vector3 desiredPosition =
            player.position -
            player.forward * followDistance +
            player.right * 1.3f +
            Vector3.up * hoverHeight;

        desiredPosition.y +=
            Mathf.Sin(Time.time * 3f) * 0.2f;

        float distance = Vector3.Distance(
            dragon.position,
            desiredPosition
        );

        if (distance > teleportDistance)
        {
            dragon.position = desiredPosition;
        }
        else
        {
            dragon.position = Vector3.Lerp(
                dragon.position,
                desiredPosition,
                1f - Mathf.Exp(
                    -followSpeed * Time.deltaTime
                )
            );
        }

        Vector3 lookDirection = player.forward;

        if (IsValidTarget(currentTarget))
        {
            lookDirection =
                currentTarget.transform.position -
                dragon.position;
        }

        if (breathTimer > 0f)
            lookDirection = player.forward;

        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            dragon.rotation = Quaternion.Slerp(
                dragon.rotation,
                Quaternion.LookRotation(lookDirection),
                1f - Mathf.Exp(-10f * Time.deltaTime)
            );
        }
    }

    // A detached, disabled component reuses the exact in-game mesh builders.
    // It has its own rig and materials, no progression, combat or save references.
    internal void CreateDisplay(NdogDragon id,int level)
    {
        enabled=false;
        displayOnly=true;
        displayId=id;
        displayLevel=level;
        player=transform;
        ActivateRig();
        dragon.localPosition=Vector3.zero;
        dragon.localRotation=Quaternion.identity;
        glow.range=2.5f;
        glow.intensity=.7f;
    }
    internal void DisplayFrame(float t)
    {
        if(!displayOnly || !dragon)return;
        dragon.localRotation=Quaternion.Euler(0,23f+Mathf.Sin(t*.83f)*30f,0);
        dragon.localPosition=Vector3.up*(.095f*Mathf.Sin(t*2.1f));
        PoseAt(t);
    }
    private void AnimateDragon()=>PoseAt(Time.time);
    private void PoseAt(float clock)
    {
        float flap = Mathf.Sin(clock * (13f-EvolutionStage)) * 35f;
        if (crown) crown.localScale=Vector3.one*(1f+.085f*Mathf.Sin(clock*8f));

        leftWing.localRotation =
            Quaternion.Euler(0f, 0f, -flap);

        rightWing.localRotation =
            Quaternion.Euler(0f, 0f, flap);

        tail.localRotation = Quaternion.Euler(
            0f,
            Mathf.Sin(clock * 5f) * 18f,
            0f
        );

        visual.localRotation = Quaternion.Euler(
            Mathf.Sin(clock * 3f) * 5f,
            0f,
            Mathf.Sin(clock * 2f) * 4f
        );
    }

    private DungeonEnemy FindNearestEnemy()
    {
        var enemies = progression.Enemies;

        DungeonEnemy nearest = null;
        float nearestDistance = detectionRange;

        foreach (DungeonEnemy enemy in enemies)
        {
            if (!IsValidTarget(enemy))
                continue;

            float distance = Vector3.Distance(
                player.position,
                enemy.transform.position
            );

            if (distance < nearestDistance)
            {
                nearest = enemy;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    private bool IsValidTarget(DungeonEnemy enemy)
    {
        return enemy != null &&
               enemy.Health != null &&
               !enemy.Health.IsDead;
    }

    private IEnumerator FireballRoutine(DungeonEnemy target)
    {
        if (!IsValidTarget(target))
            yield break;

        GameObject projectile = CreateFireOrb(
            mouth.position,
            .35f * Size
        );

        int cast=generation;
        float lifetime = 3f;

        while (!(Active==NdogDragon.Voltra && stormAge>=0) && cast==generation && !DragonHealth.IsDead && lifetime > 0f && IsValidTarget(target))
        {
            if (playerHealth != null && playerHealth.IsDead)
                break;

            Vector3 targetPosition =
                target.transform.position +
                Vector3.up * 0.9f;

            projectile.transform.position =
                Vector3.MoveTowards(
                    projectile.transform.position,
                    targetPosition,
                    fireballSpeed * Time.deltaTime
                );

            if (Vector3.Distance(
                projectile.transform.position,
                targetPosition) < 0.25f)
            {
                Vector3 direction =
                    target.transform.position -
                    dragon.position;

                if (target.Health.TakeDamage(FireballPower))
                {
                    if (!target.Health.IsDead)
                        target.ApplyKnockback(direction);
                }

                StartCoroutine(
                    ImpactEffect(targetPosition)
                );

                break;
            }

            lifetime -= Time.deltaTime;
            yield return null;
        }

        Destroy(projectile);
    }

    private void FireBreath()
    {
        skillTimer = BreathCooldown;
        GetComponent<DungeonAudio>()?.Play(Active==NdogDragon.Ignis?DungeonCue.Flame:DungeonCue.Ice);
        breathTimer = 0.65f;

        Vector3 direction = player.forward;
        Vector3 origin = player.position;

        DungeonPuzzleSystem puzzle =
    GetComponent<DungeonPuzzleSystem>();

        float reach=skillRange+(Active==NdogDragon.Ignis ? 0f : 2f);

        ElementCast?.Invoke(Active,origin,direction,reach,skillAngle);
if (puzzle != null && Active==NdogDragon.Ignis)
{
    puzzle.ActivateAltarsInCone(
        origin,
        direction,
        skillRange,
        skillAngle
    );
}

        var enemies = progression.Enemies;
        float castPower = BreathPower;

        foreach (DungeonEnemy enemy in enemies)
        {
            if (!IsValidTarget(enemy))
                continue;

            Vector3 offset =
                enemy.transform.position - origin;

            if (Mathf.Abs(offset.y) > 2f)
                continue;

            offset.y = 0f;

            if (offset.magnitude > reach)
                continue;

            if (Vector3.Angle(direction, offset) >
                skillAngle * 0.5f)
                continue;

            if (enemy.Health.TakeDamage(castPower))
            {
                if (!enemy.Health.IsDead)
                {
                    if(Active==NdogDragon.Glacius) enemy.Chill(fireMaterial);
                    enemy.ApplyKnockback(offset);
                }

                StartCoroutine(
                    ImpactEffect(
                        enemy.transform.position +
                        Vector3.up
                    )
                );
            }
        }

        StartCoroutine(
            FireBreathEffect(direction)
        );
    }

    private IEnumerator FireBreathEffect(Vector3 direction)
    {
        int cast=generation;
        Vector3 start = mouth.position;

        // Efek semburan api berbentuk cone.
        for (int i = 0; cast==generation && i < 24; i++)
        {
            float angle = Random.Range(
                -skillAngle * 0.5f,
                skillAngle * 0.5f
            );

            Vector3 fireDirection =
                Quaternion.Euler(0f, angle, 0f) *
                direction;

            fireDirection.y = Random.Range(-0.4f, -0.05f);
            fireDirection.Normalize();

            GameObject flame = CreateFireOrb(
                start,
                Random.Range(0.2f, 0.45f) * Size
            );

            StartCoroutine(
                MoveFlame(flame, fireDirection)
            );

            if (i % 4 == 0)
                yield return new WaitForSeconds(0.035f);
        }
    }

    private IEnumerator MoveFlame(
        GameObject flame,
        Vector3 direction)
    {
        float duration = 0.5f;
        float timer = 0f;

        Vector3 originalScale =
            flame.transform.localScale;

        while (timer < duration)
        {
            flame.transform.position +=
                direction * skillRange *
                2f * Time.deltaTime;

            flame.transform.localScale =
                originalScale *
                Mathf.Lerp(1f, 2.5f, timer / duration);

            timer += Time.deltaTime;

            yield return null;
        }

        Destroy(flame);
    }

    private IEnumerator ImpactEffect(Vector3 position)
    {
        GameObject impact = CreateFireOrb(position, 0.4f);

        float timer = 0f;
        float duration = 0.3f;

        while (timer < duration)
        {
            impact.transform.localScale =
                Vector3.one * Mathf.Lerp(
                    0.4f, 1.3f, timer / duration
                );

            timer += Time.deltaTime;
            yield return null;
        }

        Destroy(impact);
    }

    private GameObject CreateFireOrb(
        Vector3 position,
        float size)
    {
        GameObject orb =
            GameObject.CreatePrimitive(Active==NdogDragon.Glacius ? PrimitiveType.Cube : PrimitiveType.Sphere);

        orb.name = dragonName+" Effect";
        orb.transform.SetParent(transform, true);
        orb.transform.position = position;
        orb.transform.localScale = Vector3.one * size;

        orb.GetComponent<Renderer>().sharedMaterial =
            fireMaterial;

        Collider col = orb.GetComponent<Collider>();

        if (col != null)
        {
            col.enabled = false;
            Destroy(col);
        }

        return orb;
    }

    private void CreateMaterials()
    {
        bodyMaterial = MakeMaterial(
            new Color(0.9f, 0.22f, 0.035f)
        );

        bellyMaterial = MakeMaterial(
            new Color(1f, 0.65f, 0.18f)
        );

        wingMaterial = MakeMaterial(
            new Color(0.5f, 0.045f, 0.02f)
        );

        hornMaterial = MakeMaterial(
            new Color(1f, 0.83f, 0.45f)
        );

        eyeMaterial = MakeMaterial(
            new Color(0.035f, 0.015f, 0.005f)
        );

        fireMaterial = MakeMaterial(
            new Color(1f, 0.35f, 0.025f)
        );

        fireMaterial.EnableKeyword("_EMISSION");

        fireMaterial.SetColor(
            "_EmissionColor",
            new Color(1f, 0.3f, 0.025f) * 4f
        );
    }

    private void CreateDragon()
    {
        dragon = new GameObject(
            dragonName + " - Fire Dragon"
        ).transform;

        dragon.SetParent(transform, true);

        dragon.position =
            player.position +
            Vector3.up * hoverHeight -
            player.forward * followDistance;

        visual = new GameObject("Dragon Model").transform;
        visual.SetParent(dragon, false);

        // Body
        Part("Body", PrimitiveType.Sphere,
            Vector3.zero,
            new Vector3(0.65f, 0.65f, 0.95f),
            bodyMaterial, visual);

        // Belly
        Part("Belly", PrimitiveType.Sphere,
            new Vector3(0f, -0.17f, 0.15f),
            new Vector3(0.47f, 0.38f, 0.68f),
            bellyMaterial, visual);

        // Neck
        Part("Neck", PrimitiveType.Sphere,
            new Vector3(0f, 0.18f, 0.38f),
            new Vector3(0.35f, 0.5f, 0.35f),
            bodyMaterial, visual);

        // Head
        Part("Head", PrimitiveType.Sphere,
            new Vector3(0f, 0.4f, 0.53f),
            new Vector3(0.65f, 0.55f, 0.65f),
            bodyMaterial, visual);

        // Snout
        Part("Snout", PrimitiveType.Sphere,
            new Vector3(0f, 0.31f, 0.81f),
            new Vector3(0.43f, 0.28f, 0.4f),
            bellyMaterial, visual);

        for (int side = -1; side <= 1; side += 2)
        {
            // Eyes
            Part("Eye", PrimitiveType.Sphere,
                new Vector3(side * 0.235f, 0.46f, 0.73f),
                new Vector3(0.16f, 0.19f, 0.13f),
                eyeMaterial, visual);

            // Eye highlight
            Part("Eye Highlight", PrimitiveType.Sphere,
                new Vector3(side * 0.24f, 0.49f, 0.79f),
                Vector3.one * 0.045f,
                hornMaterial, visual);

            // Horns
            GameObject horn = Part(
                "Horn", PrimitiveType.Capsule,
                new Vector3(side * 0.19f, 0.69f, 0.4f),
                new Vector3(0.12f, 0.19f, 0.12f),
                hornMaterial, visual
            );

            horn.transform.localRotation =
                Quaternion.Euler(
                    -25f, 0f, -side * 25f
                );

            // Front feet
            Part("Front Foot", PrimitiveType.Sphere,
                new Vector3(side * 0.23f, -0.3f, 0.28f),
                new Vector3(0.22f, 0.3f, 0.24f),
                bodyMaterial, visual);

            // Back feet
            Part("Back Foot", PrimitiveType.Sphere,
                new Vector3(side * 0.23f, -0.3f, -0.25f),
                new Vector3(0.26f, 0.3f, 0.3f),
                bodyMaterial, visual);
        }

        // Wings
        leftWing = CreateWing(-1);
        rightWing = CreateWing(1);

        // Tail
        tail = new GameObject("Tail Pivot").transform;
        tail.SetParent(visual, false);
        tail.localPosition = new Vector3(0f, 0f, -0.4f);

        for (int i = 0; i < 5; i++)
        {
            float size = 0.3f - i * 0.04f;

            Part("Tail Segment " + i,
                PrimitiveType.Sphere,
                new Vector3(
                    0f,
                    i * 0.035f,
                    -i * 0.18f
                ),
                new Vector3(size, size, size * 1.4f),
                bodyMaterial, tail);
        }

        tailFire = Part("Tail Flame", PrimitiveType.Sphere,
            new Vector3(0f, 0.18f, -0.9f),
            new Vector3(0.18f, 0.3f, 0.18f),
            fireMaterial, tail).transform;

        // Fire spawn point
        mouth = new GameObject("Fire Spawn").transform;
        mouth.SetParent(visual, false);
        mouth.localPosition =
            new Vector3(0f, 0.32f, 1.05f);

        // Dynamic orange glow
        glow = dragon.gameObject.AddComponent<Light>();

        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.3f, 0.05f);
        glow.intensity = 1.5f;
        glow.range = 3f;
        glow.shadows = LightShadows.None;
    }

    private Transform CreateWing(int side)
    {
        Transform pivot = new GameObject(
            side < 0 ? "Left Wing" : "Right Wing"
        ).transform;

        pivot.SetParent(visual, false);

        pivot.localPosition =
            new Vector3(side * 0.25f, 0.15f, -0.05f);

        Mesh mesh = new Mesh();
        mesh.name = "Dragon Wing Mesh";

        mesh.vertices = new Vector3[]
        {
            new Vector3(0f, 0f, 0f),
            new Vector3(side * 0.45f, 0.15f, 0.15f),
            new Vector3(side * 1.05f, 0.1f, -0.1f),
            new Vector3(side * 0.65f, 0f, -0.35f),
            new Vector3(side * 0.85f, 0f, -0.65f),
            new Vector3(side * 0.3f, 0f, -0.4f)
        };

        Vector3[] front=mesh.vertices;
        var both=new Vector3[front.Length*2];
        front.CopyTo(both,0);
        front.CopyTo(both,front.Length);
        mesh.vertices=both;
        mesh.triangles = new int[]
        {
            0,1,2, 0,2,3, 0,3,4, 0,4,5,
            8,7,6, 9,8,6, 10,9,6, 11,10,6
        };

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        MeshFilter filter =
            pivot.gameObject.AddComponent<MeshFilter>();

        filter.sharedMesh = mesh;

        MeshRenderer renderer =
            pivot.gameObject.AddComponent<MeshRenderer>();

        renderer.sharedMaterial = wingMaterial;

        // Wing joints
        Part("Wing Joint", PrimitiveType.Sphere,
            new Vector3(side * 0.25f, 0.05f, 0f),
            new Vector3(0.45f, 0.1f, 0.12f),
            bodyMaterial, pivot);

        return pivot;
    }

    private GameObject Part(
        string partName,
        PrimitiveType type,
        Vector3 position,
        Vector3 scale,
        Material material,
        Transform parent)
    {
        GameObject obj = GameObject.CreatePrimitive(type);

        obj.name = partName;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;

        obj.GetComponent<Renderer>().sharedMaterial =
            material;

        Collider col = obj.GetComponent<Collider>();

        if (col != null)
        {
            col.enabled = false;
            Destroy(col);
        }

        return obj;
    }

    private Material MakeMaterial(Color color)
    {
        Material material = new Material(
            Shader.Find("Universal Render Pipeline/Lit")
        );

        material.color = color;
        material.SetFloat("_Smoothness", 0.2f);

        return material;
    }

    
private void OnGUI()
{
    if (!initialized || (route && route.InSanctuary))
        return;

    if (playerHealth != null && playerHealth.IsDead)
        return;

    Matrix4x4 originalMatrix = GUI.matrix;
    Color originalColor = GUI.color;

    float scale = Mathf.Max(
        0.5f,
        Screen.height / 720f
    );

    GUI.matrix = Matrix4x4.Scale(
        new Vector3(scale, scale, 1f)
    );

    // Panel berada tepat di bawah HP Ndog Keeper.
    float x = 16f;
    float y = 138f;

    float panelWidth = 260f;
    float panelHeight = 76f;

    // Background panel.
    GUI.color = new Color(
        0.04f, 0.025f, 0.015f, 0.9f
    );

    GUI.DrawTexture(
        new Rect(x, y, panelWidth, panelHeight),
        Texture2D.whiteTexture
    );

    GUI.color = Color.white;

    // Title.
    GUIStyle title = new GUIStyle(GUI.skin.label);

    title.fontSize = 12;
    title.fontStyle = FontStyle.Bold;

    title.normal.textColor = Tint;

    GUI.Label(
        new Rect(x + 12f, y + 1f, 235f, 21f),
        dragonName.ToUpperInvariant()+" "+EvolutionStage+"/3   Lv."+CurrentLevel+"   "+SkillName.ToUpperInvariant(),
        title
    );

    // Skill status.
    GUIStyle text = new GUIStyle(GUI.skin.label);

    text.fontSize = 13;
    text.normal.textColor = Color.white;

    if (progression != null)
    {
        Rect xp = new Rect(x + 12f, y + 23f, 236f, 17f);
        GUI.color = new Color(0.11f, 0.09f, 0.18f);
        GUI.DrawTexture(xp, Texture2D.whiteTexture);
        GUI.color = new Color(0.47f, 0.23f, 0.78f);
        GUI.DrawTexture(new Rect(xp.x, xp.y, xp.width * progression.DragonProgress, xp.height),
            Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(xp.x + 6f, xp.y - 2f, 225f, 21f), progression.DragonExpLabel, text);
        if (CanCycle)
        {
            text.alignment=TextAnchor.MiddleRight;
            text.normal.textColor=NextTint;
            string info=switchLeft>0 ? "TAB  "+switchLeft.ToString("F1")+"s" : "TAB  "+NextDragon;
            GUI.Label(new Rect(xp.x+113f,xp.y-2f,118f,21f),info,text);
            text.alignment=TextAnchor.MiddleLeft;
            text.normal.textColor=Color.white;
        }
    }

    string status = aiming ? "BIDIK" : skillTimer <= 0f
        ? "SIAP"
        : "JEDA  " + skillTimer.ToString("F1") + "s";

    if (DragonHealth.IsDead)
        status = "PULIH  " + Mathf.CeilToInt(recovery) + "s";
    else
        status = "HP " + Mathf.CeilToInt(DragonHealth.CurrentHealth) + "/" + DragonHealth.MaxHealth.ToString("0") + "    " + status;

    GUI.Label(
        new Rect(x + 12f, y + 40f, 235f, 19f),
        status,
        text
    );

    // Cooldown progress.
    float progress = 1f - Mathf.Clamp01(
        DragonHealth != null && DragonHealth.IsDead ? recovery / 10f : skillTimer / Mathf.Max(0.01f, BreathCooldown)
    );

    // Background bar.
    GUI.color = new Color(
        0.22f, 0.13f, 0.08f, 1f
    );

    GUI.DrawTexture(
        new Rect(x + 12f, y + 60f, 236f, 10f),
        Texture2D.whiteTexture
    );

    // Active bar.
    GUI.color = SkillRemaining <= 0f
        ? Tint
        : new Color(1f, 0.38f, 0.04f);

    GUI.DrawTexture(
        new Rect(
            x + 12f,
            y + 60f,
            236f * progress,
            10f
        ),
        Texture2D.whiteTexture
    );

    if (banner>0f)
    {
        float cx=Screen.width / scale * .5f;
        float alpha=Mathf.Clamp01(banner*3f);
        GUI.color=new Color(.12f,.036f,.012f,.91f*alpha);
        GUI.DrawTexture(new Rect(cx-162f,164f,324f,42f),Texture2D.whiteTexture);
        GUI.color=new Color(1f,1f,1f,alpha);
        title.fontSize=18;
        title.alignment=TextAnchor.MiddleCenter;
        GUI.Label(new Rect(cx-162f,164f,324f,42f),"EVOLUSI   /   "+FormName,title);
    }

    // Restore GUI settings.
    GUI.matrix = originalMatrix;
    GUI.color = originalColor;
}


    private void OnDestroy()
    {
        if (stormFX) Destroy(stormFX.gameObject);
        if (lightningCore) Destroy(lightningCore);
        if (lightningGold) Destroy(lightningGold);
        foreach (var r in team)
        {
            if (r==null) continue;
            if (r.leftWing) Destroy(r.leftWing.GetComponent<MeshFilter>().sharedMesh);
            if (r.rightWing) Destroy(r.rightWing.GetComponent<MeshFilter>().sharedMesh);
            if (r.dragon) Destroy(r.dragon.gameObject);
            Destroy(r.bodyMaterial);
            Destroy(r.bellyMaterial);
            Destroy(r.wingMaterial);
            Destroy(r.hornMaterial);
            Destroy(r.eyeMaterial);
            Destroy(r.fireMaterial);
        }
        if (crestMesh) Destroy(crestMesh);
    }

    public float SkillRemaining => Mathf.Max(skillTimer, recovery);

public float SkillProgress =>
    1f - Mathf.Clamp01(
        DragonHealth != null && DragonHealth.IsDead ? recovery / 10f : skillTimer / Mathf.Max(0.01f, BreathCooldown)
    );
}
