
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(HealthSystem))]
public class GoblinAI : DungeonEnemy
{
    [Header("Goblin Settings")]
    public float maxHealth = 60f;
    public float moveSpeed = 2.5f;
    public float detectionRange = 8f;
    public float attackRange = 1.6f;
    public float attackDamage = 10f;
    public float attackCooldown = 1.5f;
    public float attackWindup = 0.4f;
    public int expReward = 25;

    private Transform player;
    private HealthSystem playerHealth;
    private HealthSystem health;
    private CharacterController controller;

    private Transform visual;
    private Transform weapon;

    private Material skin;
    private Material armor;
    private Material steel;
    private Material eyes;

    private float attackTimer;
    private float windupTimer;
    private float verticalVelocity;

    private Vector3 knockback;
    private bool preparingAttack;
    private bool initialized;

    public override HealthSystem Health => health;

    private MeshCollider guardFloor;
    private Vector3 home;
    private float patrolSide = 1f;
    private Foe kind;
    private bool isElite => kind == Foe.Orc;
    private Transform wingL, wingR;
    private float dive;
    private Vector3 diveTarget;
    private bool struck;

    public void InitializeGuard(Transform target, MeshCollider floor, Foe species, float healthScale=1f)
    {
        guardFloor = floor;
        kind = species;
        if (kind == Foe.CaveBat)
        {
            maxHealth = 40; moveSpeed = 3.8f; detectionRange = 9;
            attackDamage = 9; attackCooldown = 2.6f; expReward = 30;
        }
        if (isElite)
        {
            maxHealth = 120f;
            attackDamage = 16f;
            attackWindup = .85f;
            attackRange = 2.2f;
            moveSpeed = 1.8f;
            attackCooldown = 2.1f;
            expReward = 60;
        }
        maxHealth*=Mathf.Max(1f,healthScale);
        Initialize(target);
    }

    public void Initialize(Transform target)
    {
        if (initialized) return;
        home = transform.position;
        player = target;
        playerHealth = target.GetComponent<HealthSystem>();

        controller = GetComponent<CharacterController>();
        health = GetComponent<HealthSystem>();

        controller.height = 1.6f;
        controller.radius = 0.35f;
        controller.center = new Vector3(0, 0.8f, 0);
        controller.stepOffset = 0.2f;

        health.Initialize(maxHealth);
        health.OnDeath += HandleDeath;

        CreateModel();

        initialized = true;
    }

    private void Update()
    {
        if (!initialized || health.IsDead)
            return;

        if (transform.position.y < -2.5f)
        {
            health.IsInvulnerable = false;
            health.TakeDamage(health.CurrentHealth);
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        attackTimer = Mathf.Max(0, attackTimer - dt);

        if (kind == Foe.CaveBat) { Fly(dt); return; }
        Vector3 movement = Vector3.zero;

        if (player != null &&
            playerHealth != null &&
            !playerHealth.IsDead)
        {
            Vector3 direction =
                player.position - transform.position;

            direction.y = 0;

            float distance = direction.magnitude;

            bool inReach = Mathf.Abs(player.position.y - transform.position.y) < 1.9f;
            if (inReach && (distance <= detectionRange || preparingAttack)
                && (player.position - home).sqrMagnitude < 100f)
            {
                if (direction.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        Quaternion.LookRotation(direction),
                        1f - Mathf.Exp(-12f * dt)
                    );
                }

                if (preparingAttack)
                {
                    windupTimer -= dt;

                    if (windupTimer <= 0f)
                    {
                        preparingAttack = false;

                        if (distance <= attackRange + 0.25f)
                            playerHealth.TakeDamage(attackDamage);

                        attackTimer = attackCooldown;
                    }
                }
                else if (distance > attackRange)
                {
                    movement =
                        direction.normalized * moveSpeed * MoveFactor;
                }
                else if (attackTimer <= 0f)
                {
                    preparingAttack = true;
                    windupTimer = attackWindup;
                }
            }
            else
            {
                preparingAttack = false;
                Vector3 route = home + Vector3.right * patrolSide * 1.25f - transform.position;
                route.y = 0f;
                if (route.sqrMagnitude < 0.04f)
                    patrolSide *= -1f;
                else
                {
                    movement = route.normalized * (moveSpeed * 0.42f * MoveFactor);
                    transform.rotation = Quaternion.Slerp(transform.rotation,
                        Quaternion.LookRotation(route), 1f - Mathf.Exp(-6f * dt));
                }
            }
        }
        else
        {
            preparingAttack = false;
        }

        if (controller.isGrounded &&
            verticalVelocity < 0)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += -20f * dt;

        movement += knockback;

        knockback = Vector3.Lerp(
            knockback,
            Vector3.zero,
            1f - Mathf.Exp(-9f * dt)
        );

        // Include knockback when checking the next foot position.
        if (guardFloor != null && movement.sqrMagnitude > 0.0001f)
        {
            Vector3 ahead = transform.position + movement * dt
                + movement.normalized * (controller.radius + 0.12f);
            Ray probe = new Ray(ahead + Vector3.up, Vector3.down);
            if (!guardFloor.Raycast(probe, out RaycastHit hit, 1.6f) || hit.normal.y < 0.7f)
            {
                movement = Vector3.zero;
                knockback = Vector3.zero;
                patrolSide *= -1f;
            }
        }

        movement.y = verticalVelocity;

        controller.Move(movement * dt);

        AnimateModel(movement);
    }

    // Telegraph a fixed landing point. Once the dive starts the Keeper can sidestep.
    private void Fly(float dt)
    {
        float t = Time.time;
        Vector3 goal = home + new Vector3(Mathf.Sin(t)*1.5f,0,Mathf.Cos(t)*1.5f);
        bool chase = player != null && !playerHealth.IsDead &&
            (player.position-home).sqrMagnitude < detectionRange*detectionRange;
        if (dive <= 0 && chase && attackTimer <= 0)
        {
            diveTarget = player.position;
            diveTarget.y = home.y;
            dive = 1.4f;
            struck = false;
        }
        float height = 1.5f + .16f*Mathf.Sin(t*4);
        float speed = moveSpeed;
        if (dive > 0)
        {
            dive = Mathf.Max(0,dive-dt);
            goal = diveTarget;
            height = dive > .9f ? 2.05f : Mathf.Lerp(.6f,2.05f,Mathf.Abs(dive-.18f)/.72f);
            speed = dive > .9f ? 0 : 13;
            if (!struck && dive < .28f && !playerHealth.IsDead &&
                (player.position-transform.position).sqrMagnitude < 2.25f)
            { playerHealth.TakeDamage(attackDamage); struck = true; }
            if (dive <= 0) attackTimer = attackCooldown;
        }
        Vector3 diff = goal-transform.position;
        diff.y = 0;
        if (diff.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(diff);
        Vector3 step = Vector3.ClampMagnitude(diff,speed*MoveFactor*dt);
        Vector3 probe = transform.position + step + transform.forward*.45f;
        if (guardFloor.Raycast(new Ray(probe+Vector3.up*2,Vector3.down),out var hit,4) && hit.normal.y>.7f)
            controller.Move(step + Vector3.up*(home.y-transform.position.y));
        visual.localPosition = Vector3.up*height;
        float flap = Mathf.Sin(t*16)*32;
        wingL.localRotation = Quaternion.Euler(0,0,flap);
        wingR.localRotation = Quaternion.Euler(0,0,-flap);
    }

    public override void ApplyKnockback(Vector3 direction)
    {
        direction.y = 0;

        if (kind == Foe.CaveBat) { dive = 0; attackTimer = .8f; return; }
        if (isElite && preparingAttack) return;
        knockback = direction.normalized * (isElite ? 1.2f : 4f);

        preparingAttack = false;
        attackTimer = 0.5f;
    }

    private void AnimateModel(Vector3 movement)
    {
        if (visual == null)
            return;

        movement.y = 0;

        float bob = movement.sqrMagnitude > 0.1f
            ? Mathf.Sin(Time.time * 12f) * 0.045f
            : 0f;

        visual.localPosition = Vector3.up * bob;

        float weaponAngle = preparingAttack
            ? -100f
            : 15f;

        weapon.localRotation = Quaternion.Slerp(
            weapon.localRotation,
            Quaternion.Euler(weaponAngle, 0, 0),
            Time.deltaTime * 15f
        );
    }

    private void CreateModel()
    {
        skin = MakeMaterial(
            new Color(0.32f, 0.58f, 0.18f)
        );

        armor = MakeMaterial(
            isElite ? new Color(0.85f, 0.08f, 0.02f) : new Color(0.28f, 0.15f, 0.07f)
        );

        steel = MakeMaterial(
            new Color(0.55f, 0.58f, 0.6f)
        );

        eyes = MakeMaterial(
            new Color(1f, 0.75f, 0.08f)
        );

        visual = new GameObject(kind + " Model").transform;
        visual.SetParent(transform, false);
        if (kind == Foe.CaveBat)
        {
            skin.color = new Color(.28f,.13f,.48f);
            armor.color = new Color(.45f,.23f,.63f);
            visual.localPosition = Vector3.up*1.5f;
            Part("Body",PrimitiveType.Sphere,Vector3.zero,new Vector3(.63f,.6f,.72f),skin,visual);
            for (int side=-1;side<=1;side+=2)
            {
                Part("Eye",PrimitiveType.Sphere,new Vector3(.13f*side,.06f,.32f),Vector3.one*.12f,eyes,visual);
                Part("Ear",PrimitiveType.Cube,new Vector3(.19f*side,.28f,.08f),new Vector3(.12f,.34f,.1f),skin,visual);
                var wing = new GameObject("Wing").transform;
                wing.SetParent(visual,false);
                wing.localPosition = Vector3.right*side*.2f;
                if (side<0) wingL=wing; else wingR=wing;
                Part("Membrane",PrimitiveType.Sphere,Vector3.right*side*.47f,new Vector3(1.1f,.1f,.55f),armor,wing);
                Part("Tip",PrimitiveType.Cube,new Vector3(.91f*side,0,.09f),new Vector3(.5f,.08f,.2f),skin,wing);
            }
            return;
        }
        if (isElite)
        {
            skin.color = new Color(.27f,.37f,.23f);
            visual.localScale = new Vector3(1.55f,1.26f,1.35f);
            controller.height = 2.1f;
            controller.center = Vector3.up*1.05f;
            controller.radius = .5f;
            for (int side=-1;side<=1;side+=2)
            {
                Part("Tusk",PrimitiveType.Capsule,new Vector3(.19f*side,1.29f,.28f),
                    new Vector3(.07f,.11f,.07f),steel,visual);
                Part("Pauldron",PrimitiveType.Cube,new Vector3(.4f*side,1.12f,0),
                    new Vector3(.36f,.26f,.55f),armor,visual);
            }
        }

        Part("Body", PrimitiveType.Capsule,
            new Vector3(0, 0.85f, 0),
            new Vector3(0.65f, 0.45f, 0.45f),
            armor, visual);

        Part("Head", PrimitiveType.Sphere,
            new Vector3(0, 1.4f, 0),
            new Vector3(0.65f, 0.55f, 0.55f),
            skin, visual);

        for (int side = -1; side <= 1; side += 2)
        {
            GameObject ear = Part(
                "Pointed Ear", PrimitiveType.Cube,
                new Vector3(side * 0.38f, 1.45f, 0),
                new Vector3(0.35f, 0.13f, 0.15f),
                skin, visual
            );

            ear.transform.localRotation =
                Quaternion.Euler(0, 0, side * 25f);

            Part("Eye", PrimitiveType.Sphere,
                new Vector3(side * 0.13f, 1.43f, 0.25f),
                new Vector3(0.11f, 0.09f, 0.07f),
                eyes, visual);

            Part("Arm", PrimitiveType.Capsule,
                new Vector3(side * 0.42f, 0.85f, 0),
                new Vector3(0.19f, 0.3f, 0.19f),
                skin, visual);

            Part("Leg", PrimitiveType.Capsule,
                new Vector3(side * 0.19f, 0.3f, 0),
                new Vector3(0.24f, 0.3f, 0.24f),
                armor, visual);

            Part("Foot", PrimitiveType.Cube,
                new Vector3(side * 0.19f, 0.1f, 0.1f),
                new Vector3(0.28f, 0.2f, 0.4f),
                skin, visual);
        }

        weapon = new GameObject("Goblin Weapon").transform;
        weapon.SetParent(visual, false);
        weapon.localPosition =
            new Vector3(0.48f, 0.75f, 0.2f);

        Part("Handle", PrimitiveType.Cube,
            new Vector3(0, 0.1f, 0),
            new Vector3(0.1f, 0.3f, 0.1f),
            armor, weapon);

        if (isElite) Part("Axe head",PrimitiveType.Cube,new Vector3(.13f,.62f,0),
            new Vector3(.54f,.32f,.21f),steel,weapon);
        Part("Blade", PrimitiveType.Cube,
            new Vector3(0, 0.45f, 0),
            new Vector3(0.23f, 0.55f, 0.08f),
            steel, weapon);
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
        material.SetFloat("_Smoothness", 0.15f);

        return material;
    }

    private void HandleDeath(HealthSystem target)
    {
        controller.enabled = false;

        if (visual != null)
        {
            visual.localRotation =
                Quaternion.Euler(0, 0, 90f);

            visual.localPosition =
                new Vector3(0, 0.35f, 0);
        }

        Destroy(gameObject, 1.5f);
    }

    private void OnDestroy()
    {
        if (health != null)
            health.OnDeath -= HandleDeath;

        Destroy(skin);
        Destroy(armor);
        Destroy(steel);
        Destroy(eyes);
    }
}
