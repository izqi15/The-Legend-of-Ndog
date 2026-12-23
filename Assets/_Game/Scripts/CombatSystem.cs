using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.InputSystem;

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

    // Only the current dungeon attempt owns these values. No global save is cleared.
    private sealed class LevelTrack
    {
        private readonly int first, step;
        public int Level { get; private set; } = 1;
        public int XP { get; private set; }
        public int Needed => first + (Level - 1) * step;
        public bool Maxed => Level >= 50;
        public float Fraction => Maxed ? 1f : (float)XP / Needed;
        public string Label => Maxed ? "MAX" : "EXP " + XP + " / " + Needed;

        public LevelTrack(int first, int step)
        {
            this.first = first;
            this.step = step;
        }

        public bool Gain(int amount)
        {
            if (amount <= 0 || Maxed) return false;
            int oldLevel = Level;
            XP += amount;
            while (!Maxed && XP >= Needed)
            {
                XP -= Needed;
                Level++;
            }
            if (Maxed) XP = 0;
            return Level > oldLevel;
        }

        public void Load(int level, int xp)
        {
            Level = level;
            XP = xp;
        }

        public void Reset()
        {
            XP = 0;
            Level = 1;
        }
    }

    private class Drop
    {
        public bool chest;
        public Transform model;
        public Vector3 origin;
        public int coins, ore, potions;
    }

    private readonly LevelTrack keeperTrack = new LevelTrack(100, 50);
    private readonly LevelTrack[] tracks = {
        new LevelTrack(80,40), new LevelTrack(80,40), new LevelTrack(80,40)
    };
    private LevelTrack ignisTrack => tracks[0];
    public NdogDragon ActiveDragon { get; private set; }
    private LevelTrack ActiveTrack => tracks[(int)ActiveDragon];
    public int DragonLevel => ActiveTrack.Level;
    public float DragonProgress => ActiveTrack.Fraction;
    public string DragonExpLabel => ActiveTrack.Label;
    private bool ice, storm;
    public bool HasDragon(NdogDragon id) => id==NdogDragon.Ignis ? journey && !journey.WaitingForIgnis :
        id==NdogDragon.Glacius ? ice : id==NdogDragon.Voltra && storm;
    internal void SelectDragon(NdogDragon id) { ActiveDragon=id; }

    // Called by the egg interaction before the first elemental puzzle.
    public bool ReceiveDragonEgg(NdogDragon id)
    {
        if (!journey || journey.InCamp || journey.Replay || failed || playerHealth.IsDead ||
            HasDragon(id) || !isActiveAndEnabled || Time.timeScale<=0) return false;
        int level=journey.Stage.Number;
        if (level==6 && id==NdogDragon.Glacius) ice=true;
        else if (level==11 && id==NdogDragon.Voltra && ice) storm=true;
        else return false;
        levelNotice=id+" bergabung!";
        noticeUntil=Time.time+2.6f;
        return true;
    }

    public void WriteDragons(NdogProgress p)
    {
        p.ignisLevel=ignisTrack.Level;
        p.ignisXP=ignisTrack.XP;
        p.activeDragon=ActiveDragon;
        p.hasGlacius=ice;
        p.hasVoltra=storm;
        p.glaciusLevel=tracks[1].Level;
        p.glaciusXP=tracks[1].XP;
        p.voltraLevel=tracks[2].Level;
        p.voltraXP=tracks[2].XP;
    }
    private readonly List<Drop> drops = new List<Drop>();
    private CampJourney journey;
    private int earned;
    public void ApplyCampChange(NdogProgress p)
    {
        bag.ApplyBalance(p);
        playerHealth.ResizeKeepingPercent(KeeperGear.Health(playerMaxHealth,KeeperGear.Worn(p,true)));
        KeeperGear.Dress(player.Find("Keeper"),KeeperGear.Worn(p,false),KeeperGear.Worn(p,true));
    }
    private DungeonInventory bag;
    private string levelNotice, lostRewards;
    private float noticeUntil, retryAt;
    private bool failed, reloading;
    private DragonCompanion companion;

    public int KeeperLevel => keeperTrack.Level;
    public int KeeperExp => keeperTrack.XP;
    public int IgnisLevel => ignisTrack.Level;
    public int IgnisExp => ignisTrack.XP;
    public float IgnisProgress => ignisTrack.Fraction;
    public string IgnisExpLabel => ignisTrack.Label;
    public int Gold => bag == null ? 0 : bag.Gold;
    public int Materials => bag == null ? 0 : bag.Materials;
    public int Potions => bag == null ? 0 : bag.Potions;

    [Header("Loot chances (%)")]
    [SerializeField, Range(0, 100)] private int goblinPotionChance = 8;
    [SerializeField, Range(0, 100)] private int elitePotionChance = 20;
    [SerializeField, Range(0, 100)] private int bossPotionChance = 50;

    private static bool Roll(int percent)
    {
        return Random.Range(0, 100) < percent;
    }

    private void Reward(Vector3 position, int xp, bool boss, bool elite = false)
    {
        if (failed || playerHealth.IsDead || journey.Replay || journey.InCamp) return;
        earned += xp;
        bool keeperUp = keeperTrack.Gain(xp);
        if (companion == null) companion = GetComponent<DragonCompanion>();
        bool dragonUp = companion != null && companion.isActiveAndEnabled &&
            ActiveTrack.Gain(xp);
        if (keeperUp || dragonUp)
        {
            GetComponent<DungeonAudio>()?.Play(DungeonCue.Rise);
            levelNotice = "NAIK LEVEL" +
                (keeperUp ? "    Keeper Lv. " + KeeperLevel : "") +
                (dragonUp ? "    "+ActiveDragon+" Lv. " + DragonLevel : "");
            noticeUntil = Time.time + 2.4f;
        }

        // Roll items independently after granting XP. Never spawn an empty pickup.
        int chance = boss ? bossPotionChance : elite ? elitePotionChance : goblinPotionChance;
        int potionCount = Roll(chance) ? 1 : 0;
        int goldCount = boss ? Random.Range(40,61) : (Roll(elite ? 85 : 55) ? Random.Range(4, 10) : 0);
        int materialCount = boss ? Random.Range(4,7) : (Roll(elite ? 55 : 25) ? Random.Range(1, 3) : 0);
        if (journey.Stage.Number == 1 && defeatedEnemies == 1) potionCount = 1;
        if (goldCount + materialCount + potionCount == 0) return;

        if(boss)
        {
            Transform chest=BossTreasure.Build(transform,journey.Stage,position,player.position);
            drops.Add(new Drop { chest=true, model=chest,origin=chest.position+Vector3.up*.45f,
                coins=goldCount,ore=materialCount,potions=potionCount });
            return;
        }
        // Keep a drop on the actual floor even if the enemy was knocked off a ledge.
        if (!Physics.Raycast(position + Vector3.up * 2f, Vector3.down,
            out RaycastHit ground, 6f, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore) || ground.point.y < -0.5f)
            position = player.position;
        else if (ground.collider.GetComponent<HealthSystem>() == null)
            position = ground.point;

        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = "Dungeon loot";
        item.GetComponent<Collider>().enabled = false;
        item.GetComponent<Renderer>().sharedMaterial = gold;
        item.transform.localScale = Vector3.one * 0.38f;
        item.transform.position = position + Vector3.up * 0.48f;
        drops.Add(new Drop {
            model = item.transform, origin = item.transform.position,
            coins = goldCount,
            ore = materialCount,
            potions = potionCount
        });
    }

    private void CollectDrops()
    {
        Drop nearest = null;
        float best = 1.8f * 1.8f;
        for (int i = drops.Count - 1; i >= 0; i--)
        {
            Drop drop = drops[i];
            if (drop.model == null) { drops.RemoveAt(i); continue; }
            if(!drop.chest)
            {
                drop.model.rotation = Quaternion.Euler(35f, Time.time * 105f, 45f);
                drop.model.position = drop.origin + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.1f);
            }
            Vector3 offset = player.position - drop.origin;
            if (Mathf.Abs(offset.y) > 1.3f) continue;
            offset.y = 0;
            if (offset.sqrMagnitude > best) continue;
            best = offset.sqrMagnitude;
            nearest = drop;
        }
        if (nearest == null || bag.IsOpen)
        {
            bag.Offer(null);
            return;
        }
        string details = (nearest.coins > 0 ? nearest.coins + " Gold" : "") +
            (nearest.ore > 0 ? "   " + nearest.ore + " Mat" : "") +
            (nearest.potions > 0 ? "   " + nearest.potions + " Potion" : "");
        bag.Offer(details.Trim());
        if (!bag.PickRequested && (Keyboard.current == null ||
            !Keyboard.current.fKey.wasPressedThisFrame)) return;
        if(nearest.chest)
        {
            if(!journey.TakeBossChest(nearest.coins,nearest.ore,nearest.potions))
            {
                bag.Offer(null);
                levelNotice="Gagal menyimpan. Peti tetap ada. Coba lagi.";
                noticeUntil=Time.time+3;
                return;
            }
        }
        else if (!bag.Store(nearest.coins, nearest.ore, nearest.potions)) return;
        GetComponent<DungeonAudio>()?.Play(DungeonCue.Loot);
        AddPopup(player.position + Vector3.up * 2.8f,
            "+ Barang", new Color(1f, 0.8f, 0.25f));
        Destroy(nearest.model.gameObject);
        drops.Remove(nearest);
        var current = GetComponent<DungeonPuzzleSystem>();
        if (current != null && current.Victory) current.ReturnAfterLoot();
    }

    private void GameOver(HealthSystem source)
    {
        if (failed || journey.InCamp) return;
        failed = true;
        GetComponent<DungeonAudio>()?.Play(DungeonCue.Defeat);
        lostRewards = "Level " + journey.Stage.Number + "    /    " + earned +
            " EXP dan barang dari percobaan ini hilang. Progres sebelumnya aman.";
        if (journey.Replay) lostRewards = "Latihan gagal. Progres di Camp aman.";
        retryAt = Time.unscaledTime + 4f;
        keeperTrack.Reset();
        foreach (var track in tracks) track.Reset();
        bag.LoseAttempt();
        earned = defeatedEnemies = 0;
        popups.Clear();
        foreach (Drop drop in drops)
            if (drop.model != null) Destroy(drop.model.gameObject);
        drops.Clear();
        MobileInput.Reset();
        Transform controls = transform.Find("Mobile Controls Canvas");
        if (controls != null) controls.gameObject.SetActive(false);
        var map = GetComponent<DungeonMinimap>();
        if (map != null) map.enabled = false;
    }

    private void Retry()
    {
        if (reloading) return;
        reloading = true;
        journey.Retry();
    }

    private void DrawGameOver(float width, float height)
    {
        float mid = height * 0.5f;
        DrawRect(new Rect(0, 0, width, height), new Color(0.045f, 0.018f, 0.015f, 0.9f));
        GUIStyle label = new GUIStyle(GUI.skin.label);
        label.alignment = TextAnchor.MiddleCenter;
        label.fontStyle = FontStyle.Bold;
        label.fontSize = 16;
        label.normal.textColor = new Color(1f, 0.73f, 0.32f);
        GUI.Label(new Rect(0, mid - 138, width, 30), journey.Stage.ChapterLabel+"    /    LV. "+journey.Stage.Number, label);
        label.fontSize = 54;
        label.normal.textColor = new Color(1f, 0.32f, 0.18f);
        GUI.Label(new Rect(0, mid - 105, width, 80), "GAME OVER", label);
        DrawRect(new Rect(width * 0.5f - 110, mid - 15, 220, 2), new Color(1f, 0.5f, 0.18f));
        label.fontSize = 17;
        label.normal.textColor = Color.white;
        GUI.Label(new Rect(0, mid, width, 40), lostRewards, label);
        int seconds = Mathf.Max(0, Mathf.CeilToInt(retryAt - Time.unscaledTime));
        label.normal.textColor = new Color(1f, 0.77f, 0.44f);
        GUI.Label(new Rect(0, mid + 54, width, 40), "Mengulang dalam " + seconds + "s", label);
        label.fontSize = 14;
        GUI.Label(new Rect(0, mid + 94, width, 30), "Tekan R atau ketuk untuk mengulang", label);
    }

    private int defeatedEnemies;
    private int guardCount;
    private int firstRoomLeft;
    public int FirstRoomLeft => firstRoomLeft;
    public int Remaining => journey.Stage.Guards.Length - defeatedEnemies;
    public IReadOnlyList<DungeonEnemy> Enemies => enemies;
    public bool HasLoot => drops.Count != 0;
    public string ChestHint()
    {
        foreach(var drop in drops)
        {
            if(!drop.chest || !drop.model) continue;
            Vector3 delta=transform.InverseTransformVector(drop.origin-player.position);
            delta.y=0;
            if(delta.magnitude<=1.8f) return "Tekan F atau ketuk Ambil";
            string dir=Mathf.Abs(delta.x)>Mathf.Abs(delta.z)
                ? (delta.x>0?"timur":"barat") : (delta.z>0?"utara":"selatan");
            return "Peti di "+dir+"   /   "+Mathf.CeilToInt(delta.magnitude)+" m";
        }
        return "";
    }

    // Each boss arena contains a single chest. Preserve the original roll.
    // A picked-up drop is already in the bag and is no longer in this list.
    public void SnapshotBossLoot(NdogProgress snapshot)
    {
        snapshot.pendingGold=0;
        snapshot.pendingMaterials=0;
        snapshot.pendingPotions=0;
        if (journey.Replay || journey.InCamp || !journey.Stage.IsBoss) return;
        foreach (var drop in drops)
        {
            if(!drop.chest) continue;
            snapshot.pendingGold+=drop.coins;
            snapshot.pendingMaterials+=drop.ore;
            snapshot.pendingPotions+=drop.potions;
        }
    }

    public void RegisterBoss(DungeonEnemy boss)
    {
        if (boss == null || enemies.Contains(boss)) return;
        enemies.Add(boss);
        boss.Health.OnDamaged += damage => GetComponent<DungeonAudio>()?.Play(DungeonCue.Hit);
        boss.Health.OnDamaged += damage => AddPopup(
            boss.transform.position + Vector3.up * 3.8f,
            Mathf.RoundToInt(damage).ToString(), Color.yellow);
        boss.Health.OnDeath += target =>
        {
            if (journey.Replay) return;
            Reward(boss.transform.position, 200, true);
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

        journey = GetComponent<CampJourney>();
        NdogProgress profile = journey.Profile;
        keeperTrack.Load(profile.keeperLevel, profile.keeperXP);
        ignisTrack.Load(profile.ignisLevel, profile.ignisXP);
        tracks[1].Load(profile.glaciusLevel,profile.glaciusXP);
        tracks[2].Load(profile.voltraLevel,profile.voltraXP);
        ice=profile.hasGlacius;
        storm=profile.hasVoltra;
        ActiveDragon=profile.activeDragon;
        playerHealth.Initialize(KeeperGear.Health(playerMaxHealth,KeeperGear.Worn(profile,true)));
        bag = GetComponent<DungeonInventory>();
        if (bag == null) bag = gameObject.AddComponent<DungeonInventory>();
        bag.Initialize(playerHealth);
        bag.ApplyBalance(profile);
        playerHealth.OnDeath += GameOver;

        playerHealth.OnDamaged += damage =>
        {
            hurtTimer = 0.25f;
            GetComponent<DungeonAudio>()?.Play(DungeonCue.Hurt);

            AddPopup(
                player.position + Vector3.up * 2.2f,
                "-" + Mathf.RoundToInt(damage),
                Color.red
            );
        };

        CreateSword();
        KeeperGear.Dress(player.Find("Keeper"),KeeperGear.Worn(profile,false),KeeperGear.Worn(profile,true));
        CreateSlashEffect();

        if (journey.InCamp) { initialized = true; return; }
        Physics.SyncTransforms();
        Transform dungeon = transform.Find(journey.Stage.RootName);
        if (dungeon == null)
        {
            Debug.LogError("CombatSystem needs FireDungeonGenerator.Generate() first.", this);
            return;
        }

        initialized=true;
        if (!journey.Stage.HasEgg || journey.Replay) BeginEncounter();
    }

    private bool encounterStarted;
    internal void BeginEncounter()
    {
        if (!initialized || encounterStarted || journey.InCamp) return;
        var floorRoot=transform.Find(journey.Stage.RootName);
        if (!floorRoot) return;
        encounterStarted=true;
        foreach(var guard in journey.Stage.Guards) SpawnGuard(floorRoot,guard);
    }

    private void Update()
    {
        if (!initialized) return;
        if (failed)
        {
            bool retryKey = Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
            bool touch = Touchscreen.current != null &&
                Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
            bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            if (Time.unscaledTime >= retryAt ||
                (Time.unscaledTime >= retryAt - 3.5f && (retryKey || touch || click))) Retry();
            return;
        }
        DungeonPuzzleSystem puzzle = GetComponent<DungeonPuzzleSystem>();
        if (puzzle != null && puzzle.LevelCompleted) return;

        if (journey.InCamp) { MobileInput.ConsumeAttack(); return; }
        attackTimer = Mathf.Max(0f, attackTimer - Time.deltaTime);
        hurtTimer = Mathf.Max(0f, hurtTimer - Time.deltaTime);
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool mobileAttack = MobileInput.ConsumeAttack();
        if(Time.timeScale<=0 || (puzzle && puzzle.InVictoryShot)) return;
        CollectDrops();
        if (puzzle != null && puzzle.LevelCompleted) return;
        {
            bool keyboardAttack = keyboard != null && keyboard.jKey.wasPressedThisFrame;
            bool mouseAttack = !bag.IsOpen && !Application.isMobilePlatform && mouse != null &&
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
        GetComponent<DungeonAudio>()?.Play(DungeonCue.Sword);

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

            if (enemy.Health.TakeDamage(KeeperGear.Attack(attackDamage,KeeperLevel,KeeperGear.Worn(journey.Profile,false))))
            {
                enemy.ApplyKnockback(direction);
            }
        }
    }

    private void SpawnGuard(Transform dungeon, ChapterOne.Guard guard)
    {
        int x = guard.At.X, z = guard.At.Z;
        string room = guard.Room == 1 ? ChapterOne.FirstRoom : ChapterOne.SecondRoom;
        bool elite = guard.Kind == Foe.Orc;
        Transform platform = dungeon.Find(room);
        MeshCollider floor = platform != null ? platform.GetComponent<MeshCollider>() : null;
        Vector3 origin = dungeon.TransformPoint(new Vector3(x, 8f, z));
        if (floor == null || !floor.Raycast(new Ray(origin, Vector3.down), out RaycastHit hit, 16f)
            || hit.normal.y < 0.7f)
        {
            Debug.LogError($"[Combat] Missing floor at {room} ({x}, {z}).", this);
            return;
        }

        GameObject obj = new GameObject(guard.Kind.ToString());
        obj.transform.position = hit.point + Vector3.up * 0.05f;
        GoblinAI enemy = obj.AddComponent<GoblinAI>();
        float healthScale=journey.Stage.Abyss ? 1.5f+.1f*(journey.Stage.Number-16) : 1f;
        enemy.InitializeGuard(player, floor, guard.Kind,healthScale);

        enemies.Add(enemy);
        guardCount++;
        if (guard.Room == 1) firstRoomLeft++;

        enemy.Health.OnDamaged += damage =>
        {
            GetComponent<DungeonAudio>()?.Play(DungeonCue.Hit);
            AddPopup(
                enemy.transform.position +
                Vector3.up * 1.9f,
                Mathf.RoundToInt(damage).ToString(),
                new Color(1f, 0.85f, 0.2f)
            );
        };

        enemy.Health.OnDeath += target =>
        {
            if (failed) return;
            GetComponent<DungeonAudio>()?.Play(DungeonCue.Growl);
            defeatedEnemies++;
            if (guard.Room == 1) firstRoomLeft--;
            if (journey.Replay) return;
            Reward(enemy.transform.position, enemy.expReward, false, elite);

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

        sword.SetParent(player.GetComponent<KeeperModel>().SwordHand, false);
        sword.localPosition = Vector3.zero;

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
        if (!initialized || gameCamera == null || (journey && journey.ShowingResult))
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

        if (failed)
        {
            DrawGameOver(width, height);
            GUI.matrix = originalMatrix;
            GUI.color = originalColor;
            return;
        }

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 17;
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
            "THE NDOG KEEPER   Lv." + KeeperLevel,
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

        DrawBar(new Rect(28, 80, 232, 19), keeperTrack.Fraction,
            new Color(0.12f, 0.42f, 0.78f));
        GUI.Label(new Rect(35, 78, 224, 22), keeperTrack.Label, textStyle);
        textStyle.fontSize = 12;
        GUI.Label(new Rect(28, 101, 244, 21),
            "Gold " + Gold + "    Mat " + Materials + (journey.InCamp || journey.Stage.IsBoss ? "    Potion " + Potions : "    Musuh " + defeatedEnemies + "/" + guardCount),
            textStyle);
        textStyle.fontSize = 14;
        if (Time.time < noticeUntil)
        {
            var notice = new GUIStyle(titleStyle);
            notice.alignment = TextAnchor.MiddleCenter;
            notice.normal.textColor = new Color(1f, 0.8f, 0.22f);
            GUI.Label(new Rect(0, height * 0.29f, width, 32f), levelNotice, notice);
        }

        GUI.Label(
            new Rect(width - 320, 18, 310, 30),
            journey.InCamp ? "EMBER CAMP" : journey.Replay ? "LATIHAN  /  TANPA HADIAH" : journey.Stage.ChapterLabel,
            textStyle
        );

        GUI.Label(
            new Rect(20, height - 40, 600, 30),
            journey.InCamp ? "WASD  Bergerak     F  Interaksi     I  Inventaris" : "WASD Gerak   Shift Lari   Q Elak   Spasi Lompat   J Serang",
            textStyle
        );

        foreach (DungeonEnemy enemy in enemies)
        {
            if (enemy == null || enemy.Health.IsDead)
                continue;

            if (enemy is IgnarothBoss || enemy is CryomorBoss || enemy is VoltazarBoss || enemy is MalgrathBoss) continue;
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
        if (playerHealth != null) playerHealth.OnDeath -= GameOver;
        Destroy(steel);
        Destroy(gold);
        Destroy(leather);
        Destroy(slashMaterial);
    }
}
