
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
    private bool isElite;

    public void InitializeGuard(Transform target, MeshCollider floor, bool elite)
    {
        guardFloor = floor;
        isElite = elite;
        if (elite)
        {
            maxHealth = 120f;
            attackDamage = 16f;
            attackWindup = 0.6f;
            expReward = 60;
        }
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
                        direction.normalized * moveSpeed;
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
                    movement = route.normalized * (moveSpeed * 0.42f);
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

    public override void ApplyKnockback(Vector3 direction)
    {
        direction.y = 0;

        knockback = direction.normalized * 4f;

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

        visual = new GameObject("Goblin Model").transform;
        visual.SetParent(transform, false);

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

