
using UnityEngine;
using UnityEngine.InputSystem;

public class PrototypeSetup : MonoBehaviour
{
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
    private CharacterController controller;
    private HealthSystem playerHealth;
    private Camera gameCamera;

    private float verticalVelocity;
    private float dodgeTimer;
    private float cooldownTimer;
    private Vector3 dodgeDirection;

   

private void Start()
{
    var journey = GetComponent<CampJourney>();
    if (journey == null) journey = gameObject.AddComponent<CampJourney>();
    if (!journey.Begin()) { enabled = false; return; }
    if (!journey.InCamp)
    {
        var generator = GetComponent<FireDungeonGenerator>();
        if (generator == null) generator = gameObject.AddComponent<FireDungeonGenerator>();
        generator.enabled = true;
        generator.Generate();
    }
    else
    {
        var generator = GetComponent<FireDungeonGenerator>();
        if (generator != null) generator.enabled = false;
        gameObject.AddComponent<EmberCamp>().Build();
    }

    // Create Player and Camera
    CreatePlayer();
    SetupCamera();

    // Combat System
    CombatSystem combat =
        GetComponent<CombatSystem>();

    if (combat == null)
    {
        combat =
            gameObject.AddComponent<CombatSystem>();
    }

    combat.Initialize(player);

    playerHealth =
        player.GetComponent<HealthSystem>();

    // Dragon Companion
    DragonCompanion companion =
        GetComponent<DragonCompanion>();

    if (companion == null)
    {
        companion =
            gameObject.AddComponent<DragonCompanion>();
    }

    companion.Initialize(player);

    if (!journey.InCamp)
    {
    // Fire Elemental Puzzle
    DungeonPuzzleSystem puzzle =
        GetComponent<DungeonPuzzleSystem>();

    if (puzzle == null)
    {
        puzzle =
            gameObject.AddComponent<DungeonPuzzleSystem>();
    }

    puzzle.Initialize(player);
    }
    // Initialize Mobile Controls
MobileControlsUI mobileControls =
    GetComponent<MobileControlsUI>();

if (mobileControls == null)
{
    mobileControls =
        gameObject.AddComponent<MobileControlsUI>();
}

mobileControls.Initialize();
journey.Bind(player, combat);
if (journey.InCamp)
{
    gameCamera.clearFlags = CameraClearFlags.SolidColor;
    gameCamera.backgroundColor = new Color(.05f,.1f,.17f);
    return;
}


// Initialize Dungeon Minimap
DungeonMinimap minimap =
    GetComponent<DungeonMinimap>();

if (minimap == null)
{
    minimap =
        gameObject.AddComponent<DungeonMinimap>();
}

Transform dungeonRoot =
    transform.Find("Chapter 1 - Fire Dungeon");

if (dungeonRoot != null)
{
    minimap.Initialize(
        player,
        dungeonRoot
    );
}
else
{
    Debug.LogError(
        "[PrototypeSetup] Dungeon root not found. Minimap cannot initialize."
    );
}

}





private void Update()
{
    if (player == null || controller == null)
        return;

    // =========================================
    // LAVA DEATH DETECTION
    // =========================================

    if (playerHealth != null &&
        !playerHealth.IsDead &&
        player.position.y <= lavaDeathY)
    {
        // Lava ignores dodge invulnerability.
        playerHealth.IsInvulnerable = false;

        // Instantly reduce HP to zero.
        playerHealth.TakeDamage(
            playerHealth.CurrentHealth
        );

        Debug.Log(
            "[Player] The Ndog Keeper fell into lava and died!"
        );

        return;
    }

    // =========================================
    // DEATH CHECK
    // =========================================

    if (playerHealth != null && playerHealth.IsDead)
        return;

    // =========================================
    // DUNGEON COMPLETION CHECK
    // =========================================

    DungeonPuzzleSystem puzzle =
        GetComponent<DungeonPuzzleSystem>();

    if (puzzle != null && puzzle.LevelCompleted)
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

    private void CreateDungeon()
    {
        GameObject dungeon = new GameObject("Dungeon");

        Color floorColor = new Color(0.24f, 0.26f, 0.29f);
        Color wallColor = new Color(0.15f, 0.17f, 0.21f);

        Material floorMaterial = CreateMaterial(floorColor);
        Material wallMaterial = CreateMaterial(wallColor);

        // Dungeon floor
        CreateBlock(
            "Floor",
            new Vector3(0, -0.5f, 0),
            new Vector3(24, 1, 24),
            floorMaterial,
            dungeon.transform
        );

        // Dungeon walls
        CreateBlock(
            "North Wall",
            new Vector3(0, 1.5f, 12),
            new Vector3(24, 3, 1),
            wallMaterial,
            dungeon.transform
        );

        CreateBlock(
            "South Wall",
            new Vector3(0, 1.5f, -12),
            new Vector3(24, 3, 1),
            wallMaterial,
            dungeon.transform
        );

        CreateBlock(
            "East Wall",
            new Vector3(12, 1.5f, 0),
            new Vector3(1, 3, 24),
            wallMaterial,
            dungeon.transform
        );

        CreateBlock(
            "West Wall",
            new Vector3(-12, 1.5f, 0),
            new Vector3(1, 3, 24),
            wallMaterial,
            dungeon.transform
        );

        // Obstacles
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? -5f : 5f;
            float z = i < 2 ? -5f : 5f;

            CreateBlock(
                "Stone Pillar " + i,
                new Vector3(x, 1.5f, z),
                new Vector3(1.5f, 3, 1.5f),
                wallMaterial,
                dungeon.transform
            );
        }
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

        // Temporary character model
        GameObject body = GameObject.CreatePrimitive(
            PrimitiveType.Capsule
        );

        body.name = "Character Model";
        body.transform.SetParent(player, false);
        body.transform.localPosition = Vector3.up;
        body.transform.localScale = new Vector3(0.8f, 1f, 0.8f);

        Destroy(body.GetComponent<Collider>());

        body.GetComponent<Renderer>().sharedMaterial =
            CreateMaterial(new Color(0.15f, 0.55f, 0.9f));

        // Facing direction indicator
        GameObject direction = GameObject.CreatePrimitive(
            PrimitiveType.Cube
        );

        direction.name = "Facing Direction";
        direction.transform.SetParent(player, false);
        direction.transform.localPosition =
            new Vector3(0, 1.1f, 0.4f);

        direction.transform.localScale =
            new Vector3(0.25f, 0.25f, 0.35f);

        Destroy(direction.GetComponent<Collider>());

        direction.GetComponent<Renderer>().sharedMaterial =
            CreateMaterial(Color.yellow);
    }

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

    horizontal += mobileMove.x;
    vertical += mobileMove.y;

    bool mobileJump = MobileInput.ConsumeJump();
    bool mobileDodge = MobileInput.ConsumeDodge();

    bool jumpPressed = keyboardJump || mobileJump;
    bool dodgePressed = keyboardDodge || mobileDodge;

    Vector3 moveDirection = Vector3.ClampMagnitude(
        new Vector3(horizontal, 0f, vertical),
        1f
    );

    // Running
    bool isRunning =
        keyboardRun || MobileInput.RunHeld;

    float speed =
        isRunning ? runSpeed : walkSpeed;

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
    controller.Move(velocity * dt);
}


    private GameObject CreateBlock(
        string objectName,
        Vector3 position,
        Vector3 scale,
        Material material,
        Transform parent)
    {
        GameObject block = GameObject.CreatePrimitive(
            PrimitiveType.Cube
        );

        block.name = objectName;
        block.transform.SetParent(parent);
        block.transform.position = position;
        block.transform.localScale = scale;

        block.GetComponent<Renderer>().sharedMaterial = material;

        return block;
    }

    private Material CreateMaterial(Color color)
    {
        Material material = new Material(
            Shader.Find("Universal Render Pipeline/Lit")
        );

        material.color = color;

        return material;
    }
}
