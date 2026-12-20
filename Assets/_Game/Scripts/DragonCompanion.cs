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

    private Transform dragon;
    public Transform ModelRoot => dragon;
    private Transform visual;
    private Transform leftWing;
    private Transform rightWing;
    private Transform tail;
    private Transform mouth;

    private Material bodyMaterial;
    private Material bellyMaterial;
    private Material wingMaterial;
    private Material hornMaterial;
    private Material eyeMaterial;
    private Material fireMaterial;

    private float attackTimer;
    private float skillTimer;
    private float scanTimer;
    private float breathTimer;

    private DungeonEnemy currentTarget;
    private bool initialized;
    public HealthSystem DragonHealth { get; private set; }
    private float recovery;
    // GDD 4.1.2.9. The level in NdogSave is the single source of truth.
    public const int YoungLevel = 4;
    public const int AncientLevel = 6;

    public static int StageFor(int level)
    {
        return level >= AncientLevel ? 3 : level >= YoungLevel ? 2 : 1;
    }

    public int EvolutionStage { get; private set; }
    public string FormName => EvolutionStage == 3 ? "Ancient Ignis" :
        EvolutionStage == 2 ? "Young Ignis" : "Baby Ignis";
    public int NextEvolution => EvolutionStage == 1 ? YoungLevel :
        EvolutionStage == 2 ? AncientLevel : 0;
    public float IgnisMaxHP => EvolutionStage == 3 ? 120f : EvolutionStage == 2 ? 100f : 80f;
    public float FireballPower => fireballDamage + 2f * (CurrentLevel - 1) +
        (EvolutionStage == 3 ? 6f : EvolutionStage == 2 ? 3f : 0f);
    public float BreathPower => skillDamage + 4f * (CurrentLevel - 1) +
        (EvolutionStage == 3 ? 12f : EvolutionStage == 2 ? 6f : 0f);
    public float BreathCooldown => Mathf.Max(.1f, skillCooldown - .5f * (EvolutionStage - 1));
    private float ShotDelay => Mathf.Max(.1f,fireballCooldown - .2f * (EvolutionStage - 1));
    private float Size => EvolutionStage == 3 ? 1.28f : EvolutionStage == 2 ? 1.14f : 1f;
    private Light glow;
    private Mesh crestMesh;
    private Transform crown, tailFire;
    private float banner;
    private bool pendingFlash;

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
        const int count=12;
        var motes=new Transform[count];
        for (int i=0;i<count;i++)
            motes[i]=CreateFireOrb(dragon.position,.06f).transform;
        float elapsed=0f;
        float baseLight=1.5f+.3f*(EvolutionStage-1);
        while (elapsed<1.3f && !DragonHealth.IsDead && !playerHealth.IsDead)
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
        visual.localScale=Vector3.one*Size;
        glow.intensity=baseLight;
    }


    public void HitByEruption(Vector3 center, float radius)
    {
        if (!isActiveAndEnabled || !initialized || DragonHealth.IsDead || playerHealth.IsDead) return;
        Vector3 delta = dragon.position - center;
        delta.y = 0f;
        if (delta.sqrMagnitude <= radius * radius && DragonHealth.TakeDamage(18f)
            && DragonHealth.IsDead)
        {
            recovery = 10f;
            currentTarget = null;
            visual.gameObject.SetActive(false);
        }
    }

    private CombatSystem progression;
    private int CurrentLevel => progression == null ? 1 : progression.IgnisLevel;

    public void Initialize(Transform target)
    {
        if (initialized || target == null)
            return;

        progression = GetComponent<CombatSystem>();
        player = target;
        playerHealth = player.GetComponent<HealthSystem>();

        CreateMaterials();
        CreateDragon();
        DragonHealth = dragon.gameObject.AddComponent<HealthSystem>();
        SyncEvolution(true);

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

        float dt = Time.deltaTime;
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

if ((keyboardSkill || mobileSkill) &&
    skillTimer <= 0f)
{
    FireBreath();
}

        // Serangan otomatis.
        if (IsValidTarget(currentTarget) &&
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

    private void AnimateDragon()
    {
        float flap = Mathf.Sin(Time.time * (13f-EvolutionStage)) * 35f;
        if (crown) crown.localScale=Vector3.one*(1f+.085f*Mathf.Sin(Time.time*8f));

        leftWing.localRotation =
            Quaternion.Euler(0f, 0f, -flap);

        rightWing.localRotation =
            Quaternion.Euler(0f, 0f, flap);

        tail.localRotation = Quaternion.Euler(
            0f,
            Mathf.Sin(Time.time * 5f) * 18f,
            0f
        );

        visual.localRotation = Quaternion.Euler(
            Mathf.Sin(Time.time * 3f) * 5f,
            0f,
            Mathf.Sin(Time.time * 2f) * 4f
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

        float lifetime = 3f;

        while (lifetime > 0f && IsValidTarget(target))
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
        breathTimer = 0.65f;

        Vector3 direction = player.forward;
        Vector3 origin = player.position;

        DungeonPuzzleSystem puzzle =
    GetComponent<DungeonPuzzleSystem>();

if (puzzle != null)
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

            if (offset.magnitude > skillRange)
                continue;

            if (Vector3.Angle(direction, offset) >
                skillAngle * 0.5f)
                continue;

            if (enemy.Health.TakeDamage(castPower))
            {
                if (!enemy.Health.IsDead)
                    enemy.ApplyKnockback(offset);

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
        Vector3 start = mouth.position;

        // Efek semburan api berbentuk cone.
        for (int i = 0; i < 24; i++)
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
            GameObject.CreatePrimitive(PrimitiveType.Sphere);

        orb.name = "Ignis Fire Effect";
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
    if (!initialized)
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

    title.fontSize = 14;
    title.fontStyle = FontStyle.Bold;

    title.normal.textColor =
        new Color(1f, 0.65f, 0.2f);

    GUI.Label(
        new Rect(x + 12f, y + 1f, 235f, 21f),
        "IGNIS "+EvolutionStage+"/3   Lv."+CurrentLevel+"   FIRE BREATH",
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
        GUI.DrawTexture(new Rect(xp.x, xp.y, xp.width * progression.IgnisProgress, xp.height),
            Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(xp.x + 6f, xp.y - 2f, 225f, 21f), progression.IgnisExpLabel, text);
    }

    string status = skillTimer <= 0f
        ? "READY"
        : "COOLDOWN  " + skillTimer.ToString("F1") + "s";

    if (DragonHealth.IsDead)
        status = "RESTING  " + Mathf.CeilToInt(recovery) + "s";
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
        ? new Color(1f, 0.75f, 0.2f)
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
        if (leftWing != null)
            Destroy(leftWing.GetComponent<MeshFilter>().sharedMesh);

        if (rightWing != null)
            Destroy(rightWing.GetComponent<MeshFilter>().sharedMesh);

        if (dragon != null)
            Destroy(dragon.gameObject);

        if (crestMesh) Destroy(crestMesh);
        Destroy(bodyMaterial);
        Destroy(bellyMaterial);
        Destroy(wingMaterial);
        Destroy(hornMaterial);
        Destroy(eyeMaterial);
        Destroy(fireMaterial);
    }

    public float SkillRemaining => Mathf.Max(skillTimer, recovery);

public float SkillProgress =>
    1f - Mathf.Clamp01(
        DragonHealth != null && DragonHealth.IsDead ? recovery / 10f : skillTimer / Mathf.Max(0.01f, BreathCooldown)
    );
}
