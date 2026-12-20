
using UnityEngine;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class DungeonPuzzleSystem : MonoBehaviour
{
    private ChapterOne stage;
    private BossVictory movie;
    public bool InVictoryShot => movie && movie.Running;
    private FrozenDepths ice;
    private StormboundRuins storm;
    private CombatSystem battle;
    private CampJourney journey;
    private float elapsed;
    public IReadOnlyList<FireAltar> Torches => altars;
    public Vector3 ExitPosition => gateRoot.position;
    private Vector3 finalGatewayLocalPosition => new Vector3(stage.Exit.X,0,stage.Exit.Z);

    [Header("Final Gateway")]
    [SerializeField] private float gateWidth = 5.2f;
    [SerializeField] private float gateHeight = 4.5f;
    [SerializeField] private float gateOpenSpeed = 1.5f;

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
    private bool autoReturnTried;
    private float bossDownAt;
    public bool Victory => stage != null && stage.IsBoss && gateUnlocked;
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

    private int RemainingEnemies => battle.Remaining;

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

        journey = GetComponent<CampJourney>();
        stage = journey.Stage;
        if(stage.Frozen)
        {
            ice=GetComponent<FrozenDepths>();
            ice.Bind(target);
            stoneMaterial.color=new Color(.28f,.46f,.64f);
            corridorMaterial.color=new Color(.14f,.25f,.42f);
            floorMaterial.color=new Color(.42f,.66f,.81f);
            runeMaterial.color=Color.cyan;
            runeMaterial.SetColor("_EmissionColor",new Color(.17f,1.4f,1.75f));
        }
        battle = GetComponent<CombatSystem>();
        if(stage.RuinsLayout)
        {
            storm=GetComponent<StormboundRuins>();
            storm.Bind(target);
            stoneMaterial.color=new Color(.31f,.24f,.43f);
            corridorMaterial.color=new Color(.19f,.13f,.32f);
            metalMaterial.color=new Color(.38f,.25f,.09f);
            runeMaterial.color=new Color(1,.72f,.1f);
            runeMaterial.SetColor("_EmissionColor",new Color(2,1.2f,.08f));
        }
        for (int i=0; i<stage.Altars.Length; i++)
        {
            ChapterOne.Point at = stage.Altars[i];
            CreateAltar(i+1,new Vector3(at.X,0,at.Z));
        }
        CreateGate();
        if (stage.IsBoss) SpawnBoss();
        initialized = true;
    }

    private void SpawnBoss()
    {
        DungeonEnemy boss;
        if(stage.Malgrath) boss=MalgrathBoss.Spawn(transform,player);
        else if(stage.Voltazar) boss=VoltazarBoss.Spawn(transform,player);
        else if(stage.Cryomor) boss=CryomorBoss.Spawn(transform,player);
        else boss=IgnarothBoss.Spawn(transform,gateRoot,player);
        if (boss != null)
        {
            GetComponent<CombatSystem>().RegisterBoss(boss);
            boss.Health.OnDeath += _ =>
            {
                bossDefeated = true;
                ShowNotification(stage.Name+" kalah!"+(journey.Replay ? "" : "  +200 EXP"));
                if(playerHealth.IsDead) return;
                // CombatSystem registered Reward first. Snapshot also includes the unclaimed boss chest.
                UnlockGate();
                if(!journey.Replay && ChapterStory.HasScene(stage.Number) &&
                    journey.Profile.completed==stage.Number && !movie)
                {
                    movie=gameObject.AddComponent<BossVictory>();
                    movie.Begin(stage,player,boss.transform.position,gateRoot.position);
                }
            };
        }

        else Debug.LogError("Cannot start "+stage.Name);
    }

    internal void AfterVictoryShot()
    {
        bossDownAt=Time.time-1.35f;
        if(battle.HasLoot) ShowNotification("Dekati peti "+stage.Name+". Tekan F atau ketuk Pick up.");
    }

    private void UpdateTutorial()
    {
        elapsed += Time.deltaTime;
        if (stage.Number != 1 || journey.Replay || gateUnlocked) return;
        if (RemainingEnemies > 0)
        {
            int step = (int)(elapsed / 4f) % 3;
            notification = step == 0 ? "Dorong sedikit untuk jalan, penuh untuk lari. PC: WASD + Shift." :
                step == 1 ? "Hadap ke Goblin, lalu tekan ATTACK atau J." :
                "Tekan DODGE atau Q saat musuh mengangkat senjata.";
        }
        else if (battle.HasLoot && (int)(elapsed/4f)%2 == 0)
            notification = "Dekati kubus emas. Ketuk Pick up atau tekan F.";
        else if (player.position.z < 19f)
            notification = "Seberangi jembatan ke utara. Titik kuning menandai obor.";
        else notification = "Hadap obor dari dekat. Tekan IGNIS atau E untuk menyulutnya.";
        notificationTimer = .2f;
    }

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

        UpdateTutorial();
        if (!gateUnlocked && (!stage.Frozen || ice.Solved) && (!stage.RuinsLayout || storm.Solved) && stage.CanExit(RemainingEnemies, ActivatedAltars, bossDefeated))
            UnlockGate();

        if (!InVictoryShot && Victory && !autoReturnTried && !battle.HasLoot && Time.time > bossDownAt + 1.6f)
        {
            autoReturnTried = true;
            CompleteLevel();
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

        if (RemainingEnemies > 0 && altars.Count > 0)
        {
            if (stage.Number > 1) ShowNotification("Kalahkan penjaga sebelum menyalakan obor.");
            return;
        }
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
            "Gate to next stage"
        ).transform;

        // IMPORTANT:
        // Use local position directly.
        // Do not use the previous serialized world position.
        gateRoot.SetParent(puzzleRoot, false);

        gateRoot.localPosition =
            finalGatewayLocalPosition;

        // Face the incoming player.
        gateRoot.localRotation =
            Quaternion.Euler(0f, stage.ExitDirection == 0 ? 180f : -90f * stage.ExitDirection, 0f);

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
        gateLight.color = stage.Abyss ? new Color(1,.09f,.27f) : stage.RuinsLayout ? new Color(.66f,.43f,1) : stage.Frozen ? Color.cyan : new Color(1f, 0.2f, 0.025f);
        gateLight.intensity = 3f;
        gateLight.range = 8f;
        gateLight.shadows = LightShadows.None;

        CreateExitTrigger();

        Debug.Log(
            "[DungeonPuzzle] Gateway ready."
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
            stage.Abyss ? new Color(1,.09f,.27f) : stage.RuinsLayout ? new Color(.66f,.43f,1) : stage.Frozen ? Color.cyan : new Color(1f, 0.24f, 0.025f);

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
        if (stage.IsBoss)
        {
            bossDownAt = Time.time;
            if (!journey.SaveClear())
                ShowNotification("Gagal menyimpan. Masuk gerbang untuk mencoba lagi.");
        }

        runeMaterial.color =
            new Color(0.3f, 1f, 0.35f);

        runeMaterial.SetColor(
            "_EmissionColor",
            new Color(0.15f, 1f, 0.25f) * 4f
        );

        gateLight.color =
            new Color(0.25f, 1f, 0.35f);

        gateLight.intensity = 6f;

        if (!stage.IsBoss) ShowNotification("Gerbang terbuka. Ikuti tanda hijau di peta.");
        else if(journey.Replay) ShowNotification(stage.Name+" tumbang.");
        else if(journey.Profile.completed==stage.Number)
            ShowNotification(stage.Name+" tumbang! Dekati peti dan tekan F atau Pick up.");
        else ShowNotification("Save gagal. Ambil peti untuk mencoba lagi.");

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
        if (InVictoryShot || !initialized ||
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

    public void ReturnAfterLoot()
    {
        if (InVictoryShot || !Victory || battle.HasLoot || levelCompleted) return;
        autoReturnTried = true;
        CompleteLevel();
    }

    private void CompleteLevel()
    {
        if (InVictoryShot || levelCompleted)
            return;

        if (GetComponent<DungeonInventory>().IsOpen) return;
        if(stage.IsBoss && battle.HasLoot)
        {
            ShowNotification("Dekati peti emas. Tekan F atau ketuk Pick up.");
            return;
        }
        if (journey == null || !journey.CrossGateway())
        {
            ShowNotification("Save failed. Step back and enter the gateway again.");
            return;
        }
        levelCompleted = true;
        playerHealth.IsInvulnerable = true;
        GetComponent<DungeonMinimap>().enabled = false;
    }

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
        if(InVictoryShot || (levelCompleted && stage.Malgrath)) return;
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

        GUI.Label(new Rect(x+12,y+8,250,26),stage.Abyss ? "THE FINAL ABYSS   /   "+stage.Number : stage.RuinsLayout ? "STORMBOUND RUINS   /   "+stage.Number : stage.Frozen ? "THE FROZEN DEPTHS   /   "+stage.Number : "LEVEL " + stage.Number + "   /   5",title);
        GUI.Label(new Rect(x+12,y+35,250,22),stage.Name,text);
        string goal = stage.RuinsLayout ? storm.Goal : stage.Frozen ? ice.Goal : stage.IsBoss ? (bossDefeated ? "Ignaroth kalah" : "Hindari cincin serangan Ignaroth") :
            battle.FirstRoomLeft > 0 ? "Kalahkan penjaga jembatan" :
            RemainingEnemies > 0 ? "Bersihkan ruang kedua" :
            !gateUnlocked ? "Gunakan IGNIS (E) di dekat obor" :
            battle.HasLoot ? "Ambil loot sebelum keluar" : "Masuki gerbang hijau";
        if(stage.IsBoss && bossDefeated && battle.HasLoot) goal="Ambil peti emas  /  F atau Pick up";
        GUI.Label(new Rect(x+12,y+62,250,22),goal,text);
        string counts = "Musuh tersisa  " + RemainingEnemies;
        if(stage.RuinsLayout) counts=storm.Detail;
        if (stage.Frozen) counts=ice.Detail;
        if (altars.Count > 0) counts += "     Obor  " + ActivatedAltars + "/" + TotalAltars;
        if(stage.Malgrath) counts=bossDefeated ? "Abyss tersegel" : "Hindari tanda merah";
        else if(stage.Voltazar) counts=bossDefeated ? "Chapter 3 selesai" : "Q / DODGE untuk menghindar";
        else if (stage.Cryomor) counts = bossDefeated ? "Chapter 2 selesai" : "Q / DODGE untuk menghindar";
        else if (stage.IsBoss) counts = bossDefeated ? "Ambil loot sebelum keluar" : "DODGE / Q saat cincin membesar";
        if (journey.Replay && gateUnlocked) counts = "Latihan tanpa hadiah";
        GUI.Label(new Rect(x+12,y+89,250,22),counts,text);
        text.normal.textColor = gateUnlocked ? Color.green : new Color(1,.6f,.24f);
        bool treasure=stage.IsBoss && bossDefeated && battle.HasLoot;
        if(treasure) text.normal.textColor=new Color(1,.78f,.27f);
        GUI.Label(new Rect(x+12,y+116,250,25),treasure ? battle.ChestHint() :
            "Gerbang " + stage.Heading + (gateUnlocked ? " terbuka" : " terkunci"),text);

        if (notificationTimer > 0f)
        {
            GUIStyle notice = new GUIStyle(
                GUI.skin.label
            );

            notice.fontSize = 17;
            notice.wordWrap = true;
            notice.fontStyle = FontStyle.Bold;
            notice.alignment =
                TextAnchor.MiddleCenter;

            notice.normal.textColor =
                new Color(1f, 0.8f, 0.3f);

            GUI.Label(
                new Rect(278f, 126f, width-568f, 66f),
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
                journey.Replay ? "LATIHAN SELESAI" : stage.Voltazar ? "CHAPTER 3 SELESAI" : stage.Cryomor ? "CHAPTER 2 SELESAI" : stage.IsBoss ? "CHAPTER 1 SELESAI" : "LEVEL " + stage.Number + " SELESAI",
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
                stage.Voltazar ? "Voltazar tumbang. Langit di atas reruntuhan kembali tenang." : stage.Cryomor ? "Cryomor tumbang. Badai di kedalaman es mereda." : stage.IsBoss ? "Api Ignaroth padam. Ignis menuntunmu kembali ke perkemahan." : stage.Name,
                text
            );

            GUI.Label(
                new Rect(
                    0f,
                    height * 0.5f + 45f,
                    width,
                    35f
                ),
                stage.IsBoss || stage.Frozen || stage.RuinsLayout || journey.Replay ? "Menuju Ember Camp..." : "Berikutnya   /   " + ChapterOne.For(stage.Number+1).Name,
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
