
using UnityEngine;
using UnityEngine.InputSystem;

public class PrototypeSetup : MonoBehaviour
{
    [HideInInspector] public Shader[] buildShaders;

    [Header("Player Settings")]
    public float walkSpeed = 3f;
    public float runSpeed = 6f;
    public float dodgeSpeed = 15f;
    public float dodgeDuration = 0.2f;
    public float dodgeCooldown = 0.8f;
    public float rotationSpeed = 15f;
    public float gravity = -20f;
    [Header("Jump Settings")]
    public float jumpHeight = 1.5f;
    [Header("Lava Death Settings")]
    [SerializeField] private float lavaDeathY = -2.5f;


    [Header("Camera Settings")]
    public Vector3 cameraOffset = new Vector3(0, 12, -10);
    public float cameraSmoothness = 8f;

    private Transform player;
    private DungeonAudio dungeonAudio;
    private CharacterController controller;
    private HealthSystem playerHealth;
    private Camera gameCamera;

    private float verticalVelocity;
    private float dodgeTimer;
    private float cooldownTimer;
    private Vector3 dodgeDirection;

   

    private T ComponentOrAdd<T>() where T : Component
    {
        T existing = GetComponent<T>();
        return existing != null ? existing : gameObject.AddComponent<T>();
    }

    private float stickResponse = 1f;

    private void Start()
    {
        if (NdogMainMenu.SkipMenu)
        {
            StartAdventure();
            return;
        }
        var screen = new GameObject("Ndog Main Menu", typeof(RectTransform));
        screen.AddComponent<NdogMainMenu>().Open(StartAdventure);
    }

    private bool StartAdventure()
    {
        var journey = ComponentOrAdd<CampJourney>();
        if (!journey.Begin()) return false;
        if (journey.StartPrologue)
        {
            var stage = new GameObject("Prologue - Sisa Pertempuran");
            stage.AddComponent<KeeperPrologue>().Begin(journey.ReturnWithIgnis);
        }
        else BuildAdventure(journey);
        return true;
    }

    // Delay every combat, dungeon and HUD component until the film has finished.
    private void BuildAdventure(CampJourney journey)
    {
        var generator = ComponentOrAdd<FireDungeonGenerator>();
        generator.enabled = !journey.InCamp;
        if (journey.InCamp) ComponentOrAdd<EmberCamp>().Build();
        else generator.Generate();

        CreatePlayer();
        SetupCamera();
        if(!journey.InCamp)
        {
            dungeonAudio=ComponentOrAdd<DungeonAudio>();
            dungeonAudio.Begin(journey.Stage,journey.ResumeFinale);
        }
        var combat = ComponentOrAdd<CombatSystem>();
        combat.Initialize(player);
        playerHealth = player.GetComponent<HealthSystem>();
        DragonCompanion companion = null;
        if (journey.FirstCamp)
        {
            var camp = transform.Find("Ember Camp");
            if (camp)
                foreach (Transform child in camp)
                    if (child.name=="Egg") child.gameObject.SetActive(false);
            var blade=model.SwordHand.Find("Keeper Sword");
            if (blade) blade.gameObject.SetActive(false);
            KeeperPrologue.Sheathe(player.Find("Keeper"));
        }
        if (!journey.WaitingForIgnis)
        {
            companion=ComponentOrAdd<DragonCompanion>();
            companion.Initialize(player);
        }
        if (!journey.InCamp)
        {
            ComponentOrAdd<DungeonPuzzleSystem>().Initialize(player);
            ComponentOrAdd<DungeonMinimap>().Initialize(player, transform.Find(journey.Stage.RootName));
        }
        if(journey.ResumeFinale)
        {
            journey.Bind(player,combat);
            GetComponent<DungeonMinimap>().enabled=false;
            playerHealth.IsInvulnerable=true;
            journey.ContinueFinale();
            return;
        }
        ComponentOrAdd<MobileControlsUI>().Initialize();
        if (journey.WaitingForIgnis)
        {
            var skill=transform.Find("Mobile Controls Canvas/Safe Area/IGNIS Button");
            if (skill) skill.gameObject.SetActive(false);
        }
        ApplyControlSettings();
        journey.Bind(player,combat);
        if (journey.InCamp)
        {
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = new Color(.05f,.1f,.17f);
        }
        else if (journey.Stage.IsBoss && (!journey.Replay || journey.Stage.Cryomor || journey.Stage.Voltazar || journey.Stage.Malgrath))
            gameObject.AddComponent<ChapterIntro>().Play(gameCamera,companion.ModelRoot,journey.Stage.IsBoss);
        var pause = new GameObject("Ndog Pause Menu", typeof(RectTransform));
        var pausePanel=pause.AddComponent<NdogMainMenu>();
        pausePanel.InstallPause(this,playerHealth);
        if(dungeonAudio)dungeonAudio.Bind(pausePanel,GetComponent<DungeonInventory>());
    }

    public void ReleaseIgnis()
    {
        MobileInput.Reset();
        var dragon=ComponentOrAdd<DragonCompanion>();
        dragon.Initialize(player);
        dragon.ModelRoot.position=EmberCamp.Stations[2]+Vector3.up*1.55f;
        GetComponent<DungeonInventory>().ShowCompanion(dragon);
        var skill=transform.Find("Mobile Controls Canvas/Safe Area/IGNIS Button");
        if (skill) skill.gameObject.SetActive(true);
    }

    private bool mirrored;
    public void ApplyControlSettings()
    {
        stickResponse = NdogMainMenu.Sensitivity;
        if (mirrored != NdogMainMenu.LeftHand)
        {
            // Mirror only top-level controls, leaving labels and joystick input upright.
            var root = transform.Find("Mobile Controls Canvas/Safe Area");
            if (root != null)
            {
                mirrored = NdogMainMenu.LeftHand;
                foreach (RectTransform item in root)
                {
                    Vector2 anchor = item.anchorMin;
                    Vector2 offset = item.anchoredPosition;
                    anchor.x = 1f - anchor.x;
                    item.anchorMin = item.anchorMax = anchor;
                    item.anchoredPosition = new Vector2(-offset.x, offset.y);
                }
            }
        }
    }

    private void Update()
    {
        if (player == null || controller == null || Time.timeScale == 0f)
            return;

        // =========================================
        // Do not lose a boss victory while approaching the drop.
        var current = GetComponent<DungeonPuzzleSystem>();
        if (current != null && current.LevelCompleted) return;
        if ((current == null || current.Victory) && player.position.y <= lavaDeathY)
        {
            controller.enabled = false;
            player.position = Vector3.up*.15f;
            controller.enabled = true;
            verticalVelocity = 0;
            return;
        }
        // LAVA DEATH DETECTION
        // =========================================

        if (playerHealth != null &&
            !playerHealth.IsDead && !GetComponent<CampJourney>().InCamp &&
            player.position.y <= lavaDeathY)
        {
            // Lava ignores dodge invulnerability.
            playerHealth.IsInvulnerable = false;

            // Instantly reduce HP to zero.
            playerHealth.TakeDamage(
                playerHealth.CurrentHealth
            );

            Debug.Log(
                "[Player] The Ndog Keeper fell into the abyss and died!"
            );

            return;
        }

        // =========================================
        // DEATH CHECK
        // =========================================

        if (playerHealth != null && playerHealth.IsDead)
            return;

        // =========================================
        // MOVEMENT
        // =========================================

        bool wasDodging = dodgeTimer > 0f;

        HandleMovement();

        if (playerHealth != null)
        {
            playerHealth.IsInvulnerable =
                wasDodging || dodgeTimer > 0f;
        }
    }



    private void LateUpdate()
    {
        if (player == null || gameCamera == null)
            return;

        Vector3 targetPosition = player.position + cameraOffset;

        gameCamera.transform.position = Vector3.Lerp(
            gameCamera.transform.position,
            targetPosition,
            1f - Mathf.Exp(-cameraSmoothness * Time.deltaTime)
        );

        gameCamera.transform.LookAt(
            player.position + Vector3.up * 0.8f
        );
    }

    private void CreatePlayer()
    {
        GameObject playerObject = new GameObject("The Ndog Keeper");

        playerObject.tag = "Player";
        playerObject.transform.position = Vector3.zero;

        player = playerObject.transform;

        controller = playerObject.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.4f;
        controller.center = new Vector3(0, 1f, 0);
        controller.stepOffset = 0.3f;

        model = playerObject.AddComponent<KeeperModel>();
        model.Build();
    }

    private KeeperModel model;

    private void SetupCamera()
    {
        gameCamera = Camera.main;

        if (gameCamera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");

            cameraObject.tag = "MainCamera";
            gameCamera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }

        gameCamera.orthographic = true;
        gameCamera.orthographicSize = 7f;

        gameCamera.transform.position =
            player.position + cameraOffset;

        gameCamera.transform.LookAt(
            player.position + Vector3.up * 0.8f
        );
    }

    

    private void HandleMovement()
    {
        Keyboard keyboard = Keyboard.current;

        float dt = Time.deltaTime;

        float horizontal = 0f;
        float vertical = 0f;

        bool keyboardRun = false;
        bool keyboardJump = false;
        bool keyboardDodge = false;

        // Keyboard input
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed ||
                keyboard.leftArrowKey.isPressed)
                horizontal -= 1f;

            if (keyboard.dKey.isPressed ||
                keyboard.rightArrowKey.isPressed)
                horizontal += 1f;

            if (keyboard.wKey.isPressed ||
                keyboard.upArrowKey.isPressed)
                vertical += 1f;

            if (keyboard.sKey.isPressed ||
                keyboard.downArrowKey.isPressed)
                vertical -= 1f;

            keyboardRun =
                keyboard.leftShiftKey.isPressed;

            keyboardJump =
                keyboard.spaceKey.wasPressedThisFrame;

            keyboardDodge =
                keyboard.qKey.wasPressedThisFrame;
        }

        // Mobile input
        Vector2 mobileMove = MobileInput.Move;
        bool usingStick=horizontal==0 && vertical==0;
        if(usingStick)
        {
            horizontal=mobileMove.x;
            vertical=mobileMove.y;
        }

        bool mobileJump = MobileInput.ConsumeJump();
        bool mobileDodge = MobileInput.ConsumeDodge();

        bool jumpPressed = keyboardJump || mobileJump;
        bool dodgePressed = keyboardDodge || mobileDodge;

        Vector3 moveDirection = Vector3.ClampMagnitude(
            new Vector3(horizontal, 0f, vertical),
            1f
        );

        float speed=keyboardRun || MobileInput.RunHeld ? runSpeed : walkSpeed;
        if(usingStick && !keyboardRun && !MobileInput.RunHeld)
        {
            speed=VirtualJoystick.Speed(mobileMove.magnitude,stickResponse,walkSpeed,runSpeed);
            moveDirection=moveDirection.normalized;
        }

        // Ground check
        bool isGrounded = controller.isGrounded;

        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        // Dodge cooldown
        cooldownTimer = Mathf.Max(
            0f,
            cooldownTimer - dt
        );

        // Dodge
        if (dodgePressed &&
            cooldownTimer <= 0f &&
            dodgeTimer <= 0f)
        {
            dodgeDirection =
                moveDirection.sqrMagnitude > 0.01f
                    ? moveDirection.normalized
                    : player.forward;

            dodgeTimer = dodgeDuration;
            cooldownTimer = dodgeCooldown;
        }

        // Jump
        if (jumpPressed &&
            isGrounded &&
            dodgeTimer <= 0f)
        {
            verticalVelocity = Mathf.Sqrt(
                jumpHeight * -2f * gravity
            );
        }

        Vector3 velocity;

        // Dodge movement
        if (dodgeTimer > 0f)
        {
            velocity = dodgeDirection * dodgeSpeed;

            dodgeTimer = Mathf.Max(
                0f,
                dodgeTimer - dt
            );
        }
        else
        {
            velocity = moveDirection * speed;
        }

        // Character rotation
        Vector3 facingDirection = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );

        if (facingDirection.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(facingDirection);

            player.rotation = Quaternion.Slerp(
                player.rotation,
                targetRotation,
                Mathf.Clamp01(rotationSpeed * dt)
            );
        }

        // Gravity
        verticalVelocity += gravity * dt;

        velocity.y = verticalVelocity;

        // Final movement
        Vector3 originBeforeMove=player.position;
        controller.Move(velocity * dt);
        if(dungeonAudio)
        {
            Vector3 actualMove=player.position-originBeforeMove;
            actualMove.y=0;
            dungeonAudio.Walk(actualMove.magnitude,controller.isGrounded && dodgeTimer<=0);
        }
        model.Pose(facingDirection.magnitude,dodgeTimer>0,controller.isGrounded);
    }
}
