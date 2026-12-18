
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class DungeonPuzzleSystem : MonoBehaviour
{
    [Header("Puzzle Settings")]
    [SerializeField] private bool requireAllEnemiesDefeated = true;

    [Header("Fire Altar Positions - Unchanged")]
    [SerializeField] private Vector3 altarOnePosition =
        new Vector3(23f, 0.65f, -8f);

    [SerializeField] private Vector3 altarTwoPosition =
        new Vector3(-25f, 0.35f, -3f);

    [SerializeField] private Vector3 altarThreePosition =
        new Vector3(2f, 0.55f, -37f);

    [Header("Final Gateway")]
    [SerializeField] private float gateWidth = 5.2f;
    [SerializeField] private float gateHeight = 4.5f;
    [SerializeField] private float gateOpenSpeed = 1.5f;

    [Header("Gateway Position - Lower Right Platform")]
    private readonly Vector3 finalGatewayLocalPosition =
        new Vector3(37f, 0.9f, -40f);

    [Header("Compact Gateway Structure")]
    [SerializeField] private float corridorWidth = 7.8f;
    [SerializeField] private float corridorHeight = 4.5f;
    [SerializeField] private float corridorDepth = 0.9f;
    [SerializeField] private float wallThickness = 0.8f;

    [Header("Gateway Fire")]
    [SerializeField] private float fireIntensity = 5f;
    [SerializeField] private float fireRange = 9f;
    [SerializeField] private float fireAnimationSpeed = 4f;

    [Header("Gateway Trigger")]
    [SerializeField] private float triggerWidth = 4f;
    [SerializeField] private float triggerHeight = 3f;

    private Transform player;
    private HealthSystem playerHealth;

    private Transform puzzleRoot;
    private Transform gateRoot;
    private Transform leftDoor;
    private Transform rightDoor;

    private Light gateLight;

    private Material stoneMaterial;
    private Material metalMaterial;
    private Material runeMaterial;
    private Material corridorMaterial;
    private Material floorMaterial;
    private Material darkStoneMaterial;

    private readonly List<FireAltar> altars =
        new List<FireAltar>();

    private readonly List<Transform> fireFlames =
        new List<Transform>();

    private readonly List<Light> fireLights =
        new List<Light>();

    private bool initialized;
    private bool bossDefeated;
    private bool gateUnlocked;
    private bool levelCompleted;

    private float gateProgress;
    private float notificationTimer;

    private string notification = "";

    public bool LevelCompleted => levelCompleted;
    public bool GateUnlocked => gateUnlocked;

    public int TotalAltars => altars.Count;
    public int ActivatedAltars => GetActivatedCount();

    // =====================================================
    // ENEMY COUNT
    // =====================================================

    private int RemainingEnemies
    {
        get
        {
            GoblinAI[] enemies =
                FindObjectsByType<GoblinAI>();

            int count = 0;

            foreach (GoblinAI enemy in enemies)
            {
                if (enemy == null || enemy.Health == null)
                    continue;

                if (!enemy.Health.IsDead)
                    count++;
            }

            return count;
        }
    }

    // =====================================================
    // ALTAR COUNT
    // =====================================================

    private int GetActivatedCount()
    {
        int count = 0;

        foreach (FireAltar altar in altars)
        {
            if (altar != null && altar.IsActivated)
                count++;
        }

        return count;
    }

    // =====================================================
    // INITIALIZATION
    // =====================================================

    public void Initialize(Transform target)
    {
        if (initialized || target == null)
            return;

        player = target;
        playerHealth = player.GetComponent<HealthSystem>();

        puzzleRoot = new GameObject(
            "Fire Elemental Puzzle"
        ).transform;

        puzzleRoot.SetParent(transform, false);

        CreateMaterials();

        // Altar positions remain unchanged.
        CreateAltar(1, altarOnePosition);
        CreateAltar(2, altarTwoPosition);
        CreateAltar(3, altarThreePosition);

        CreateGate();
        var boss = IgnarothBoss.Spawn(transform, gateRoot, player);
        if (boss != null)
        {
            GetComponent<CombatSystem>().RegisterBoss(boss);
            boss.Health.OnDeath += _ =>
            {
                bossDefeated = true;
                ShowNotification(GetComponent<CampJourney>().Replay ? "IGNAROTH DEFEATED!" : "IGNAROTH DEFEATED!  +200 EXP");
            };
        }

        initialized = true;

        ShowNotification(
            "Find and activate all three Fire Altars!"
        );

        Debug.Log(
            "[DungeonPuzzle] Initialized successfully."
        );

        Debug.Log(
            "[DungeonPuzzle] Gateway LOCAL position: " +
            finalGatewayLocalPosition
        );

        Debug.Log(
            "[DungeonPuzzle] Gateway WORLD position: " +
            gateRoot.position
        );
    }

    // =====================================================
    // UPDATE
    // =====================================================

    private void Update()
    {
        if (!initialized || player == null)
            return;

        if (playerHealth != null && playerHealth.IsDead)
            return;

        notificationTimer = Mathf.Max(
            0f,
            notificationTimer - Time.deltaTime
        );

        AnimateFire();

        if (levelCompleted) return;

        bool allAltarsActivated =
            GetActivatedCount() >= altars.Count;

        bool enemiesCleared =
            !requireAllEnemiesDefeated ||
            RemainingEnemies == 0;

        if (!gateUnlocked &&
            allAltarsActivated &&
            enemiesCleared && bossDefeated)
        {
            UnlockGate();
        }

        if (gateUnlocked && gateProgress < 1f)
        {
            AnimateGate();
        }
    }

    // =====================================================
    // FIRE ANIMATION
    // =====================================================

    private void AnimateFire()
    {
        float time = Time.time * fireAnimationSpeed;

        for (int i = 0; i < fireFlames.Count; i++)
        {
            if (fireFlames[i] == null)
                continue;

            float pulse =
                1f + Mathf.Sin(time + i * 2f) * 0.12f;

            fireFlames[i].localScale =
                new Vector3(
                    0.45f * pulse,
                    0.9f * pulse,
                    0.45f * pulse
                );
        }

        for (int i = 0; i < fireLights.Count; i++)
        {
            if (fireLights[i] == null)
                continue;

            fireLights[i].intensity =
                fireIntensity +
                Mathf.Sin(time * 1.5f + i) * 1.2f;
        }
    }

    // =====================================================
    // FIRE ALTAR ACTIVATION
    // =====================================================

    public void ActivateAltarsInCone(
        Vector3 origin,
        Vector3 direction,
        float range,
        float angle)
    {
        if (!initialized || levelCompleted)
            return;

        if (playerHealth != null && playerHealth.IsDead)
            return;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        direction.Normalize();

        foreach (FireAltar altar in altars)
        {
            if (altar == null || altar.IsActivated)
                continue;

            Vector3 offset =
                altar.transform.position - origin;

            if (Mathf.Abs(offset.y) > 2.5f)
                continue;

            offset.y = 0f;

            if (offset.magnitude > range)
                continue;

            if (offset.sqrMagnitude > 0.001f &&
                Vector3.Angle(direction, offset) >
                angle * 0.5f)
                continue;

            if (altar.Activate())
            {
                ShowNotification(
                    "FIRE ALTAR ACTIVATED! " +
                    GetActivatedCount() + "/" +
                    altars.Count
                );

                Debug.Log(
                    altar.gameObject.name + " activated."
                );
            }
        }
    }

    // =====================================================
    // CREATE ALTARS
    // =====================================================

    private void CreateAltar(
        int number,
        Vector3 position)
    {
        GameObject obj = new GameObject(
            "Fire Altar " + number
        );

        obj.transform.SetParent(
            puzzleRoot,
            true
        );

        obj.transform.position = position;

        FireAltar altar =
            obj.AddComponent<FireAltar>();

        altar.Initialize(number);

        altars.Add(altar);
    }

    // =====================================================
    // MATERIALS
    // =====================================================

    private Material MakeMaterial(
        Color color,
        float emission = 0f)
    {
        Shader shader = Shader.Find(
            "Universal Render Pipeline/Lit"
        );

        if (shader == null)
            shader = Shader.Find("Standard");

        if (shader == null)
        {
            Debug.LogError(
                "[DungeonPuzzle] Compatible shader not found."
            );

            return null;
        }

        Material material = new Material(shader);

        material.color = color;

        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.3f);

        if (emission > 0f)
        {
            material.EnableKeyword("_EMISSION");

            material.SetColor(
                "_EmissionColor",
                color * emission
            );
        }

        return material;
    }

    private void CreateMaterials()
    {
        stoneMaterial = MakeMaterial(
            new Color(0.22f, 0.18f, 0.15f)
        );

        metalMaterial = MakeMaterial(
            new Color(0.12f, 0.085f, 0.055f)
        );

        corridorMaterial = MakeMaterial(
            new Color(0.19f, 0.15f, 0.12f)
        );

        floorMaterial = MakeMaterial(
            new Color(0.27f, 0.21f, 0.16f)
        );

        darkStoneMaterial = MakeMaterial(
            new Color(0.09f, 0.065f, 0.05f)
        );

        runeMaterial = MakeMaterial(
            new Color(1f, 0.3f, 0.035f),
            3f
        );
    }

    // =====================================================
    // CREATE GATE
    // =====================================================

    private void CreateGate()
    {
        gateRoot = new GameObject(
            "FINAL GATEWAY - LOWER RIGHT PLATFORM"
        ).transform;

        // IMPORTANT:
        // Use local position directly.
        // Do not use the previous serialized world position.
        gateRoot.SetParent(puzzleRoot, false);

        gateRoot.localPosition =
            finalGatewayLocalPosition;

        // Face west, toward dungeon center.
        gateRoot.localRotation =
            Quaternion.Euler(0f, -90f, 0f);

        gateRoot.localScale = Vector3.one;

        Debug.Log(
            "[Gateway] Forced local position: " +
            gateRoot.localPosition
        );

        // =============================================
        // GATE PILLARS
        // =============================================

        for (int side = -1; side <= 1; side += 2)
        {
            GatePart(
                "Ancient Gate Pillar",
                new Vector3(
                    side * (gateWidth * 0.5f + 0.3f),
                    gateHeight * 0.5f,
                    0f
                ),
                new Vector3(
                    0.75f,
                    gateHeight,
                    0.9f
                ),
                stoneMaterial,
                gateRoot,
                true
            );

            GatePart(
                "Pillar Golden Trim",
                new Vector3(
                    side * (gateWidth * 0.5f + 0.3f),
                    gateHeight * 0.75f,
                    -0.47f
                ),
                new Vector3(
                    0.85f,
                    0.18f,
                    0.12f
                ),
                runeMaterial,
                gateRoot,
                false
            );
        }

        // =============================================
        // TOP FRAME
        // =============================================

        GatePart(
            "Ancient Gate Top",
            new Vector3(
                0f,
                gateHeight + 0.25f,
                0f
            ),
            new Vector3(
                gateWidth + 1.5f,
                0.7f,
                0.9f
            ),
            stoneMaterial,
            gateRoot,
            true
        );

        // =============================================
        // COMPACT ENCLOSED STRUCTURE
        // =============================================

        CreateEnclosedGateway();

        // =============================================
        // DOORS
        // =============================================

        leftDoor = CreateDoor(-1);
        rightDoor = CreateDoor(1);

        // =============================================
        // FIRE SYMBOL
        // =============================================

        GatePart(
            "Ancient Fire Symbol",
            new Vector3(
                0f,
                gateHeight + 0.3f,
                -0.52f
            ),
            new Vector3(
                0.9f,
                0.9f,
                0.12f
            ),
            runeMaterial,
            gateRoot,
            false
        );

        // =============================================
        // GATE LIGHT
        // =============================================

        GameObject lightObject =
            new GameObject("Gateway Fire Glow");

        lightObject.transform.SetParent(
            gateRoot,
            false
        );

        lightObject.transform.localPosition =
            new Vector3(0f, 2.5f, -1f);

        gateLight =
            lightObject.AddComponent<Light>();

        gateLight.type = LightType.Point;
        gateLight.color = new Color(1f, 0.2f, 0.025f);
        gateLight.intensity = 3f;
        gateLight.range = 8f;
        gateLight.shadows = LightShadows.None;

        CreateExitTrigger();

        Debug.Log(
            "[DungeonPuzzle] Gateway created on lower-right platform."
        );
    }

    // =====================================================
    // COMPACT ENCLOSED GATEWAY
    // =====================================================

    private void CreateEnclosedGateway()
    {
        float halfWidth = corridorWidth * 0.5f;
        float halfHeight = corridorHeight * 0.5f;

        float frontZ = 0.25f;
        float backZ = -corridorDepth;

        float totalDepth = frontZ - backZ;
        float centerZ = (frontZ + backZ) * 0.5f;

        // LEFT WALL
        GatePart(
            "Gateway Left Stone Wing",
            new Vector3(
                -halfWidth,
                halfHeight,
                centerZ
            ),
            new Vector3(
                wallThickness,
                corridorHeight,
                totalDepth
            ),
            corridorMaterial,
            gateRoot,
            true
        );

        // RIGHT WALL
        GatePart(
            "Gateway Right Stone Wing",
            new Vector3(
                halfWidth,
                halfHeight,
                centerZ
            ),
            new Vector3(
                wallThickness,
                corridorHeight,
                totalDepth
            ),
            corridorMaterial,
            gateRoot,
            true
        );

        // ROOF
        GatePart(
            "Gateway Stone Roof",
            new Vector3(
                0f,
                corridorHeight,
                centerZ
            ),
            new Vector3(
                corridorWidth + wallThickness * 2f,
                0.8f,
                totalDepth
            ),
            stoneMaterial,
            gateRoot,
            true
        );

        // FLOOR
        GatePart(
            "Gateway Stone Floor",
            new Vector3(
                0f,
                -0.16f,
                centerZ
            ),
            new Vector3(
                corridorWidth,
                0.32f,
                totalDepth
            ),
            floorMaterial,
            gateRoot,
            true
        );

        // REAR WALL
        // Fully closes the background.
        GatePart(
            "Gateway Solid Rear Wall",
            new Vector3(
                0f,
                halfHeight,
                backZ
            ),
            new Vector3(
                corridorWidth + wallThickness * 2f,
                corridorHeight,
                wallThickness
            ),
            stoneMaterial,
            gateRoot,
            true
        );

        // SIDE DECORATION
        for (int side = -1; side <= 1; side += 2)
        {
            GatePart(
                "Gateway Golden Side Trim",
                new Vector3(
                    side * (halfWidth - 0.05f),
                    1.2f,
                    centerZ
                ),
                new Vector3(
                    0.12f,
                    0.16f,
                    totalDepth * 0.7f
                ),
                runeMaterial,
                gateRoot,
                false
            );
        }

        // LEFT FIRE
        CreateGatewayFire(
            new Vector3(-3.3f, 0f, 0.1f),
            "Left Blazing Brazier"
        );

        // RIGHT FIRE
        CreateGatewayFire(
            new Vector3(3.3f, 0f, 0.1f),
            "Right Blazing Brazier"
        );
    }

    // =====================================================
    // FIRE BRAZIERS
    // =====================================================

    private void CreateGatewayFire(
        Vector3 position,
        string fireName)
    {
        Transform fireRoot =
            new GameObject(fireName).transform;

        fireRoot.SetParent(
            gateRoot,
            false
        );

        fireRoot.localPosition = position;

        // PEDESTAL
        GatePart(
            "Fire Pedestal",
            new Vector3(0f, 0.45f, 0f),
            new Vector3(0.8f, 0.9f, 0.8f),
            darkStoneMaterial,
            fireRoot,
            true
        );

        // GOLDEN RIM
        GatePart(
            "Fire Pedestal Rim",
            new Vector3(0f, 0.95f, 0f),
            new Vector3(0.95f, 0.15f, 0.95f),
            runeMaterial,
            fireRoot,
            false
        );

        // FLAME
        GameObject flame =
            GameObject.CreatePrimitive(
                PrimitiveType.Sphere
            );

        flame.name = "Blazing Fire";

        flame.transform.SetParent(
            fireRoot,
            false
        );

        flame.transform.localPosition =
            new Vector3(0f, 1.35f, 0f);

        flame.transform.localScale =
            new Vector3(0.45f, 0.9f, 0.45f);

        flame.GetComponent<Renderer>().sharedMaterial =
            runeMaterial;

        Collider flameCollider =
            flame.GetComponent<Collider>();

        if (flameCollider != null)
            Destroy(flameCollider);

        fireFlames.Add(flame.transform);

        // FIRE LIGHT
        GameObject lightObject =
            new GameObject("Blazing Fire Light");

        lightObject.transform.SetParent(
            fireRoot,
            false
        );

        lightObject.transform.localPosition =
            new Vector3(0f, 1.6f, 0f);

        Light fireLight =
            lightObject.AddComponent<Light>();

        fireLight.type = LightType.Point;

        fireLight.color =
            new Color(1f, 0.24f, 0.025f);

        fireLight.intensity = fireIntensity;
        fireLight.range = fireRange;
        fireLight.shadows = LightShadows.None;

        fireLights.Add(fireLight);
    }

    // =====================================================
    // DOORS
    // =====================================================

    private Transform CreateDoor(int side)
    {
        Transform door = new GameObject(
            side < 0
                ? "Left Gateway Door"
                : "Right Gateway Door"
        ).transform;

        door.SetParent(
            gateRoot,
            false
        );

        door.localPosition = new Vector3(
            side * gateWidth * 0.25f,
            0f,
            0f
        );

        GatePart(
            "Door Panel",
            new Vector3(
                0f,
                gateHeight * 0.5f,
                0f
            ),
            new Vector3(
                gateWidth * 0.5f,
                gateHeight,
                0.35f
            ),
            metalMaterial,
            door,
            true
        );

        for (int i = 0; i < 5; i++)
        {
            GatePart(
                "Door Fire Rune " + i,
                new Vector3(
                    0f,
                    0.5f + i * 0.7f,
                    -0.2f
                ),
                new Vector3(
                    0.18f,
                    0.35f,
                    0.08f
                ),
                runeMaterial,
                door,
                false
            );
        }

        return door;
    }

    // =====================================================
    // EXIT TRIGGER
    // =====================================================

    private void CreateExitTrigger()
    {
        GameObject triggerObject =
            new GameObject("Gateway Exit Trigger");

        triggerObject.transform.SetParent(
            gateRoot,
            false
        );

        triggerObject.transform.localPosition =
            new Vector3(
                0f,
                1.5f,
                -0.25f
            );

        BoxCollider trigger =
            triggerObject.AddComponent<BoxCollider>();

        trigger.isTrigger = true;

        trigger.size = new Vector3(
            triggerWidth,
            triggerHeight,
            0.4f
        );

        Rigidbody body =
            triggerObject.AddComponent<Rigidbody>();

        body.isKinematic = true;
        body.useGravity = false;

        GatewayExitTrigger exit =
            triggerObject.AddComponent<GatewayExitTrigger>();

        exit.Initialize(this);
    }

    // =====================================================
    // UNLOCK GATE
    // =====================================================

    private void UnlockGate()
    {
        if (gateUnlocked)
            return;

        gateUnlocked = true;

        runeMaterial.color =
            new Color(0.3f, 1f, 0.35f);

        runeMaterial.SetColor(
            "_EmissionColor",
            new Color(0.15f, 1f, 0.25f) * 4f
        );

        gateLight.color =
            new Color(0.25f, 1f, 0.35f);

        gateLight.intensity = 6f;

        ShowNotification(
            "THE FINAL GATEWAY HAS OPENED!"
        );

        Debug.Log(
            "[DungeonPuzzle] Final Gateway Unlocked!"
        );
    }

    // =====================================================
    // GATE ANIMATION
    // =====================================================

    private void AnimateGate()
    {
        gateProgress = Mathf.MoveTowards(
            gateProgress,
            1f,
            gateOpenSpeed * Time.deltaTime
        );

        float smoothProgress = Mathf.SmoothStep(
            0f,
            1f,
            gateProgress
        );

        float distance =
            gateWidth * 0.25f +
            gateWidth * 0.55f * smoothProgress;

        leftDoor.localPosition =
            new Vector3(-distance, 0f, 0f);

        rightDoor.localPosition =
            new Vector3(distance, 0f, 0f);
    }

    // =====================================================
    // COMPLETE DUNGEON
    // =====================================================

    public void TryCompleteDungeon(GameObject enteringObject)
    {
        if (!initialized ||
            levelCompleted ||
            !gateUnlocked ||
            gateProgress < 0.99f)
            return;

        if (enteringObject == null || player == null)
            return;

        Transform enteringTransform =
            enteringObject.transform;

        if (enteringTransform != player &&
            !enteringTransform.IsChildOf(player))
            return;

        if (playerHealth != null && playerHealth.IsDead)
            return;

        CompleteLevel();
    }

    private void CompleteLevel()
    {
        if (levelCompleted)
            return;

        var journey = GetComponent<CampJourney>();
        if (journey == null || !journey.CrossGateway())
        {
            ShowNotification("Save failed. Step back and enter the gateway again.");
            return;
        }
        levelCompleted = true;

        ShowNotification(
            "CHAPTER 1 COMPLETED!"
        );

        Debug.Log(
            "[DungeonPuzzle] CHAPTER 1 COMPLETED!"
        );
    }

    // =====================================================
    // GATE PART CREATOR
    // =====================================================

    private GameObject GatePart(
        string partName,
        Vector3 position,
        Vector3 scale,
        Material material,
        Transform parent,
        bool collision)
    {
        GameObject obj =
            GameObject.CreatePrimitive(
                PrimitiveType.Cube
            );

        obj.name = partName;

        obj.transform.SetParent(
            parent,
            false
        );

        obj.transform.localPosition = position;
        obj.transform.localScale = scale;

        Renderer renderer =
            obj.GetComponent<Renderer>();

        if (renderer != null && material != null)
            renderer.sharedMaterial = material;

        if (!collision)
        {
            Collider col =
                obj.GetComponent<Collider>();

            if (col != null)
                Destroy(col);
        }

        return obj;
    }

    // =====================================================
    // NOTIFICATION
    // =====================================================

    private void ShowNotification(string message)
    {
        notification = message;
        notificationTimer = 4f;
    }

    // =====================================================
    // OBJECTIVES HUD
    // =====================================================

    private void OnGUI()
    {
        if (!initialized)
            return;

        if (playerHealth != null &&
            playerHealth.IsDead)
            return;

        Matrix4x4 oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;

        float scale = Mathf.Max(
            0.5f,
            Screen.height / 720f
        );

        GUI.matrix = Matrix4x4.Scale(
            new Vector3(scale, scale, 1f)
        );

        float width = Screen.width / scale;
        float height = Screen.height / scale;

        GUIStyle title = new GUIStyle(
            GUI.skin.label
        );

        title.fontSize = 18;
        title.fontStyle = FontStyle.Bold;

        title.normal.textColor =
            new Color(1f, 0.7f, 0.25f);

        GUIStyle text = new GUIStyle(
            GUI.skin.label
        );

        text.fontSize = 14;
        text.normal.textColor = Color.white;

        float x = width - 285f;
        float y = 55f;

        DrawRect(
            new Rect(x, y, 270f, 160f),
            new Color(0.04f, 0.025f, 0.015f, 0.92f)
        );

        GUI.Label(
            new Rect(x + 12f, y + 8f, 245f, 25f),
            "DUNGEON OBJECTIVES",
            title
        );

        GUI.Label(
            new Rect(x + 12f, y + 40f, 245f, 22f),
            "Fire Altars: " +
            GetActivatedCount() + "/" + altars.Count,
            text
        );

        GUI.Label(
            new Rect(x + 12f, y + 66f, 245f, 22f),
            "Goblins Remaining: " +
            RemainingEnemies,
            text
        );

        GUI.Label(new Rect(x + 12f, y + 118f, 245f, 22f),
            bossDefeated ? "Ignaroth: DEFEATED" : "Ignaroth: Guarding the gateway", text);

        text.normal.textColor = gateUnlocked
            ? Color.green
            : new Color(1f, 0.5f, 0.2f);

        GUI.Label(
            new Rect(x + 12f, y + 92f, 245f, 22f),
            gateUnlocked
                ? "Final Gateway: OPEN"
                : "Final Gateway: LOCKED",
            text
        );

        if (notificationTimer > 0f)
        {
            GUIStyle notice = new GUIStyle(
                GUI.skin.label
            );

            notice.fontSize = 23;
            notice.fontStyle = FontStyle.Bold;
            notice.alignment =
                TextAnchor.MiddleCenter;

            notice.normal.textColor =
                new Color(1f, 0.8f, 0.3f);

            GUI.Label(
                new Rect(0f, 190f, width, 45f),
                notification,
                notice
            );
        }

        if (levelCompleted)
        {
            DrawRect(
                new Rect(0f, 0f, width, height),
                new Color(0f, 0f, 0f, 0.88f)
            );

            GUIStyle complete = new GUIStyle(
                GUI.skin.label
            );

            complete.fontSize = 42;
            complete.fontStyle = FontStyle.Bold;
            complete.alignment =
                TextAnchor.MiddleCenter;

            complete.normal.textColor =
                new Color(1f, 0.75f, 0.2f);

            GUI.Label(
                new Rect(
                    0f,
                    height * 0.5f - 75f,
                    width,
                    65f
                ),
                "DUNGEON COMPLETE",
                complete
            );

            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = 19;
            text.normal.textColor = Color.white;

            GUI.Label(
                new Rect(
                    0f,
                    height * 0.5f,
                    width,
                    35f
                ),
                "THE AWAKENING OF FIRE",
                text
            );

            GUI.Label(
                new Rect(
                    0f,
                    height * 0.5f + 45f,
                    width,
                    35f
                ),
                "Entering Ember Camp...",
                text
            );
        }

        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
    }

    private void DrawRect(
        Rect rect,
        Color color)
    {
        GUI.color = color;

        GUI.DrawTexture(
            rect,
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;
    }

    // =====================================================
    // CLEANUP
    // =====================================================

    private void OnDestroy()
    {
        if (stoneMaterial != null)
            Destroy(stoneMaterial);

        if (metalMaterial != null)
            Destroy(metalMaterial);

        if (runeMaterial != null)
            Destroy(runeMaterial);

        if (corridorMaterial != null)
            Destroy(corridorMaterial);

        if (floorMaterial != null)
            Destroy(floorMaterial);

        if (darkStoneMaterial != null)
            Destroy(darkStoneMaterial);
    }
}

// =========================================================
// GATEWAY EXIT TRIGGER
// =========================================================

public class GatewayExitTrigger : MonoBehaviour
{
    private DungeonPuzzleSystem puzzleSystem;

    public void Initialize(
        DungeonPuzzleSystem system)
    {
        puzzleSystem = system;
    }

    private float nextCheck;
    private void OnTriggerStay(Collider other)
    {
        if (Time.unscaledTime < nextCheck || puzzleSystem == null || puzzleSystem.LevelCompleted) return;
        if (!other.CompareTag("Player")) return;
        nextCheck = Time.unscaledTime + 2f;
        OnTriggerEnter(other);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (puzzleSystem == null || other == null)
            return;

        // Supports a collider attached to the player
        // or to one of its child objects.
        puzzleSystem.TryCompleteDungeon(
            other.gameObject
        );
    }
}

