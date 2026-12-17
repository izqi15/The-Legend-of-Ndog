using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class CombatSystem : MonoBehaviour
{
    [Header("Player Combat")]
    public float playerMaxHealth = 100f;
    public float attackDamage = 25f;
    public float attackRange = 2.4f;
    public float attackAngle = 120f;
    public float attackCooldown = 0.55f;

    private Transform player;
    private Transform sword;
    private HealthSystem playerHealth;
    private Camera gameCamera;

    private Material steel;
    private Material gold;
    private Material leather;
    private Material slashMaterial;

    private LineRenderer slash;

    private float attackTimer;
    private float swingTimer;
    private float hurtTimer;

    private int experience;
    private int defeatedEnemies;
    private int goblinCount;

    public void RegisterBoss(IgnarothBoss boss)
    {
        if (boss == null || enemies.Contains(boss)) return;
        enemies.Add(boss);
        boss.Health.OnDamaged += damage => AddPopup(
            boss.transform.position + Vector3.up * 3.8f,
            Mathf.RoundToInt(damage).ToString(), Color.yellow);
        boss.Health.OnDeath += target =>
        {
            experience += 200;
            AddPopup(boss.transform.position + Vector3.up * 3f, "+200 EXP", Color.green);
        };
    }
    private bool initialized;

    private readonly List<DungeonEnemy> enemies =
        new List<DungeonEnemy>();

    private readonly List<DamagePopup> popups =
        new List<DamagePopup>();

    private class DamagePopup
    {
        public Vector3 position;
        public string text;
        public float lifetime;
        public Color color;
    }

    public void Initialize(Transform target)
    {
        if (initialized)
            return;

        player = target;
        gameCamera = Camera.main;

        playerHealth =
            player.GetComponent<HealthSystem>();

        if (playerHealth == null)
            playerHealth =
                player.gameObject.AddComponent<HealthSystem>();

        playerHealth.Initialize(playerMaxHealth);

        playerHealth.OnDamaged += damage =>
        {
            hurtTimer = 0.25f;

            AddPopup(
                player.position + Vector3.up * 2.2f,
                "-" + Mathf.RoundToInt(damage),
                Color.red
            );
        };

        CreateSword();
        CreateSlashEffect();

        Physics.SyncTransforms();
        Transform dungeon = transform.Find("Chapter 1 - Fire Dungeon");
        if (dungeon == null)
        {
            Debug.LogError("CombatSystem needs FireDungeonGenerator.Generate() first.", this);
            return;
        }

        // Coordinates already include the 2x map scale.
        SpawnGuard(dungeon, "Central Temple", -8, 6);
        SpawnGuard(dungeon, "Central Temple", 7, -7);
        SpawnGuard(dungeon, "Eastern Chamber", 19, -3);
        SpawnGuard(dungeon, "Eastern Chamber", 28, -11);
        SpawnGuard(dungeon, "Western Chamber", -21, 1);
        SpawnGuard(dungeon, "Western Chamber", -30, -8);
        SpawnGuard(dungeon, "Southern Chamber", -3, -30);
        SpawnGuard(dungeon, "Southern Chamber", 10, -34);
        SpawnGuard(dungeon, "Southern Chamber", -3, -43);
        SpawnGuard(dungeon, "Southeastern Platform", 24, -49, true);

        Debug.Log($"[Combat] Spawned {goblinCount} goblins.", this);
        initialized = true;
    }

    private void Update()
    {
        if (!initialized) return;
        DungeonPuzzleSystem puzzle = GetComponent<DungeonPuzzleSystem>();
        if (puzzle != null && puzzle.LevelCompleted) return;

        attackTimer = Mathf.Max(0f, attackTimer - Time.deltaTime);
        hurtTimer = Mathf.Max(0f, hurtTimer - Time.deltaTime);
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool mobileAttack = MobileInput.ConsumeAttack();
        if (playerHealth.IsDead)
        {
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                return;
            }
        }
        else
        {
            bool keyboardAttack = keyboard != null && keyboard.jKey.wasPressedThisFrame;
            bool mouseAttack = !Application.isMobilePlatform && mouse != null &&
                mouse.leftButton.wasPressedThisFrame &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
            if (attackTimer <= 0f && (keyboardAttack || mouseAttack || mobileAttack))
                Attack();
        }

        AnimateSword();
        UpdatePopups();
    }

    private void Attack()
    {
        attackTimer = attackCooldown;
        swingTimer = 0.25f;

        foreach (DungeonEnemy enemy in enemies)
        {
            if (enemy == null || enemy.Health.IsDead)
                continue;

            Vector3 direction =
                enemy.transform.position - player.position;

            direction.y = 0;

            if (direction.magnitude > attackRange)
                continue;

            float angle = Vector3.Angle(
                player.forward,
                direction
            );

            if (angle > attackAngle * 0.5f)
                continue;

            if (enemy.Health.TakeDamage(attackDamage))
            {
                enemy.ApplyKnockback(direction);
            }
        }
    }

    private void SpawnGuard(Transform dungeon, string room, int x, int z, bool elite = false)
    {
        Transform platform = dungeon.Find(room);
        MeshCollider floor = platform != null ? platform.GetComponent<MeshCollider>() : null;
        Vector3 origin = dungeon.TransformPoint(new Vector3(x, 8f, z));
        if (floor == null || !floor.Raycast(new Ray(origin, Vector3.down), out RaycastHit hit, 16f)
            || hit.normal.y < 0.7f)
        {
            Debug.LogError($"[Combat] Missing floor at {room} ({x}, {z}).", this);
            return;
        }

        GameObject obj = new GameObject(elite ? "Goblin Elite" : "Goblin");
        obj.transform.position = hit.point + Vector3.up * 0.05f;
        GoblinAI enemy = obj.AddComponent<GoblinAI>();
        enemy.InitializeGuard(player, floor, elite);

        enemies.Add(enemy);
        goblinCount++;

        enemy.Health.OnDamaged += damage =>
        {
            AddPopup(
                enemy.transform.position +
                Vector3.up * 1.9f,
                Mathf.RoundToInt(damage).ToString(),
                new Color(1f, 0.85f, 0.2f)
            );
        };

        enemy.Health.OnDeath += target =>
        {
            experience += enemy.expReward;
            defeatedEnemies++;

            AddPopup(
                enemy.transform.position +
                Vector3.up * 2.5f,
                "+" + enemy.expReward + " EXP",
                Color.green
            );
        };
    }

    private void CreateSword()
    {
        steel = MakeMaterial(
            new Color(0.75f, 0.8f, 0.85f)
        );

        gold = MakeMaterial(
            new Color(0.85f, 0.55f, 0.15f)
        );

        leather = MakeMaterial(
            new Color(0.22f, 0.1f, 0.05f)
        );

        sword = new GameObject("Keeper Sword").transform;

        sword.SetParent(player, false);
        sword.localPosition =
            new Vector3(0.65f, 1f, 0.1f);

        SwordPart(
            "Handle",
            new Vector3(0, 0.1f, 0),
            new Vector3(0.12f, 0.3f, 0.12f),
            leather
        );

        SwordPart(
            "Cross Guard",
            new Vector3(0, 0.28f, 0),
            new Vector3(0.45f, 0.1f, 0.14f),
            gold
        );

        SwordPart(
            "Blade",
            new Vector3(0, 0.85f, 0),
            new Vector3(0.24f, 1.05f, 0.08f),
            steel
        );
    }

    private void SwordPart(
        string partName,
        Vector3 position,
        Vector3 scale,
        Material material)
    {
        GameObject obj =
            GameObject.CreatePrimitive(PrimitiveType.Cube);

        obj.name = partName;
        obj.transform.SetParent(sword, false);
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
    }

    private void CreateSlashEffect()
    {
        GameObject obj = new GameObject("Sword Slash");

        obj.transform.SetParent(player, false);

        slash = obj.AddComponent<LineRenderer>();

        slash.useWorldSpace = false;
        slash.positionCount = 25;
        slash.startWidth = 0.16f;
        slash.endWidth = 0.02f;
        slash.numCapVertices = 4;

        slashMaterial = new Material(
            Shader.Find("Universal Render Pipeline/Unlit")
        );

        slashMaterial.color =
            new Color(1f, 0.7f, 0.15f);

        slash.sharedMaterial = slashMaterial;

        for (int i = 0; i < 25; i++)
        {
            float angle = Mathf.Lerp(
                -60f, 60f, i / 24f
            ) * Mathf.Deg2Rad;

            slash.SetPosition(
                i,
                new Vector3(
                    Mathf.Sin(angle) * 1.9f,
                    1.05f,
                    Mathf.Cos(angle) * 1.9f
                )
            );
        }

        slash.enabled = false;
    }

    private void AnimateSword()
    {
        if (swingTimer > 0f)
        {
            swingTimer -= Time.deltaTime;

            float progress = 1f -
                Mathf.Clamp01(swingTimer / 0.25f);

            sword.localRotation = Quaternion.Euler(
                15f,
                Mathf.Lerp(-110f, 110f, progress),
                -70f
            );

            slash.enabled = true;
        }
        else
        {
            sword.localRotation = Quaternion.Slerp(
                sword.localRotation,
                Quaternion.Euler(25f, 0, -15f),
                Time.deltaTime * 15f
            );

            slash.enabled = false;
        }
    }

    private void AddPopup(
        Vector3 position,
        string message,
        Color color)
    {
        popups.Add(new DamagePopup
        {
            position = position,
            text = message,
            lifetime = 0.9f,
            color = color
        });
    }

    private void UpdatePopups()
    {
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            DamagePopup popup = popups[i];

            popup.lifetime -= Time.deltaTime;
            popup.position +=
                Vector3.up * Time.deltaTime;

            if (popup.lifetime <= 0f)
                popups.RemoveAt(i);
        }
    }

    private void OnGUI()
    {
        if (!initialized || gameCamera == null)
            return;

        Color originalColor = GUI.color;
        Matrix4x4 originalMatrix = GUI.matrix;

        // HUD mengikuti ukuran layar.
        float scale = Mathf.Max(
            0.5f,
            Screen.height / 720f
        );

        GUI.matrix = Matrix4x4.Scale(
            new Vector3(scale, scale, 1)
        );

        float width = Screen.width / scale;
        float height = Screen.height / scale;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 19;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = Color.white;

        GUIStyle textStyle = new GUIStyle(GUI.skin.label);
        textStyle.fontSize = 14;
        textStyle.normal.textColor = Color.white;

        DrawRect(
            new Rect(16, 16, 260, 112),
            new Color(0.04f, 0.04f, 0.04f, 0.85f)
        );

        GUI.Label(
            new Rect(28, 22, 240, 30),
            "THE NDOG KEEPER",
            titleStyle
        );

        DrawBar(
            new Rect(28, 56, 232, 20),
            playerHealth.HealthPercent,
            new Color(0.8f, 0.15f, 0.12f)
        );

        GUI.Label(
            new Rect(35, 56, 220, 22),
            "HP " + Mathf.CeilToInt(
                playerHealth.CurrentHealth
            ) + " / " + playerHealth.MaxHealth,
            textStyle
        );

        GUI.Label(
            new Rect(28, 82, 310, 24),
            "EXP: " + experience +
            "   Goblins: " + defeatedEnemies + "/" + goblinCount,
            textStyle
        );

        GUI.Label(
            new Rect(width - 320, 18, 310, 30),
            "CHAPTER 1 - THE AWAKENING OF FIRE",
            textStyle
        );

        GUI.Label(
            new Rect(20, height - 40, 600, 30),
            "WASD: Move   SHIFT: Run   Q: Dodge   SPACE: Jump   J: Attack",
            textStyle
        );

        foreach (DungeonEnemy enemy in enemies)
        {
            if (enemy == null || enemy.Health.IsDead)
                continue;

            if (enemy is IgnarothBoss) continue;
            Vector3 point =
                gameCamera.WorldToScreenPoint(
                    enemy.transform.position +
                    Vector3.up * 2.1f
                );

            if (point.z <= 0)
                continue;

            float x = point.x / scale;
            float y = height - point.y / scale;

            DrawBar(
                new Rect(x - 30, y, 60, 7),
                enemy.Health.HealthPercent,
                new Color(0.25f, 0.8f, 0.15f)
            );
        }

        GUIStyle popupStyle =
            new GUIStyle(GUI.skin.label);

        popupStyle.fontSize = 22;
        popupStyle.fontStyle = FontStyle.Bold;
        popupStyle.alignment = TextAnchor.MiddleCenter;

        foreach (DamagePopup popup in popups)
        {
            Vector3 point =
                gameCamera.WorldToScreenPoint(
                    popup.position
                );

            if (point.z <= 0)
                continue;

            popupStyle.normal.textColor = popup.color;

            GUI.Label(
                new Rect(
                    point.x / scale - 70,
                    height - point.y / scale,
                    140, 35
                ),
                popup.text,
                popupStyle
            );
        }

        if (hurtTimer > 0)
        {
            Color red =
                new Color(1f, 0f, 0f, hurtTimer * 0.5f);

            DrawRect(new Rect(0, 0, width, 10), red);
            DrawRect(new Rect(0, height - 10, width, 10), red);
            DrawRect(new Rect(0, 0, 10, height), red);
            DrawRect(new Rect(width - 10, 0, 10, height), red);
        }

        if (playerHealth.IsDead)
        {
            DrawRect(
                new Rect(0, 0, width, height),
                new Color(0, 0, 0, 0.8f)
            );

            GUIStyle deathStyle =
                new GUIStyle(GUI.skin.label);

            deathStyle.fontSize = 42;
            deathStyle.fontStyle = FontStyle.Bold;
            deathStyle.alignment = TextAnchor.MiddleCenter;
            deathStyle.normal.textColor =
                new Color(1f, 0.25f, 0.15f);

            GUI.Label(
                new Rect(0, height / 2 - 70, width, 60),
                "YOU HAVE FALLEN",
                deathStyle
            );

            textStyle.alignment = TextAnchor.MiddleCenter;

            GUI.Label(
                new Rect(0, height / 2, width, 40),
                "Press R to retry",
                textStyle
            );
        }
        else if (goblinCount > 0 && defeatedEnemies >= goblinCount && GetComponent<DungeonPuzzleSystem>() == null)
        {
            textStyle.alignment = TextAnchor.MiddleCenter;
            textStyle.normal.textColor = Color.yellow;

            GUI.Label(
                new Rect(0, 145, width, 40),
                "ALL GOBLINS DEFEATED!",
                textStyle
            );
        }

        GUI.matrix = originalMatrix;
        GUI.color = originalColor;
    }

    private void DrawBar(
        Rect rect,
        float percentage,
        Color color)
    {
        DrawRect(
            rect,
            new Color(0.08f, 0.08f, 0.08f, 1f)
        );

        DrawRect(
            new Rect(
                rect.x + 2,
                rect.y + 2,
                Mathf.Max(0, rect.width - 4) *
                    Mathf.Clamp01(percentage),
                Mathf.Max(0, rect.height - 4)
            ),
            color
        );
    }

    private void DrawRect(Rect rect, Color color)
    {
        GUI.color = color;

        GUI.DrawTexture(
            rect,
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;
    }

    private Material MakeMaterial(Color color)
    {
        Material material = new Material(
            Shader.Find("Universal Render Pipeline/Lit")
        );

        material.color = color;

        return material;
    }

    private void OnDestroy()
    {
        Destroy(steel);
        Destroy(gold);
        Destroy(leather);
        Destroy(slashMaterial);
    }
}

