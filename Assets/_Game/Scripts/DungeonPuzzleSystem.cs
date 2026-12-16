
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class DungeonPuzzleSystem : MonoBehaviour
{
    [Header("Puzzle Settings")]
    public bool requireAllEnemiesDefeated = true;

    [Header("Altar Positions")]
    public Vector3 altarOnePosition =
        new Vector3(-4f, 0.05f, -5f);

    public Vector3 altarTwoPosition =
        new Vector3(4f, 0.05f, 1f);

    public Vector3 altarThreePosition =
        new Vector3(-4f, 0.05f, 7f);

    [Header("Gate Settings")]
    public Vector3 gatePosition =
        new Vector3(0f, 0.05f, 10.5f);

    public float gateWidth = 3.5f;
    public float gateHeight = 3.5f;
    public float gateOpenSpeed = 2f;

    private Transform player;
    private HealthSystem playerHealth;
    private Camera gameCamera;

    private Transform puzzleRoot;
    private Transform gateRoot;
    private Transform leftDoor;
    private Transform rightDoor;

    private Light gateLight;

    private Material stoneMaterial;
    private Material metalMaterial;
    private Material runeMaterial;

    private readonly List<FireAltar> altars =
        new List<FireAltar>();

    private GoblinAI[] dungeonEnemies;

    private bool initialized;
    private bool gateUnlocked;
    private bool levelCompleted;

    private float gateProgress;
    private float notificationTimer;
    private string notification = "";

    public bool LevelCompleted => levelCompleted;

    private int ActivatedCount
    {
        get
        {
            int count = 0;

            foreach (FireAltar altar in altars)
            {
                if (altar != null && altar.IsActivated)
                    count++;
            }

            return count;
        }
    }

    private int RemainingEnemies
    {
        get
        {
            int count = 0;

            if (dungeonEnemies == null)
                return count;

            foreach (GoblinAI enemy in dungeonEnemies)
            {
                if (enemy != null &&
                    enemy.Health != null &&
                    !enemy.Health.IsDead)
                {
                    count++;
                }
            }

            return count;
        }
    }

    public void Initialize(Transform target)
    {
        if (initialized || target == null)
            return;

        player = target;
        playerHealth = player.GetComponent<HealthSystem>();
        gameCamera = Camera.main;

        puzzleRoot =
            new GameObject("Fire Elemental Puzzle").transform;

        puzzleRoot.SetParent(transform, false);

        CreateMaterials();

        CreateAltar(1, altarOnePosition);
        CreateAltar(2, altarTwoPosition);
        CreateAltar(3, altarThreePosition);

        CreateGate();

        dungeonEnemies =
            FindObjectsByType<GoblinAI>(
                FindObjectsSortMode.None
            );

        initialized = true;

        ShowNotification(
            "Activate the three Fire Altars!"
        );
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

        if (levelCompleted)
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null &&
                keyboard.rKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(
                    SceneManager.GetActiveScene().name
                );
            }

            return;
        }

        bool allAltarsActivated =
            ActivatedCount == altars.Count;

        bool enemiesCleared =
            !requireAllEnemiesDefeated ||
            RemainingEnemies == 0;

        if (!gateUnlocked &&
            allAltarsActivated &&
            enemiesCleared)
        {
            UnlockGate();
        }

        if (gateUnlocked)
        {
            AnimateGate();

            if (gateProgress >= 0.99f)
                CheckLevelCompletion();
        }
    }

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
            {
                continue;
            }

            if (altar.Activate())
            {
                ShowNotification(
                    "Fire Altar Activated! " +
                    ActivatedCount + "/" + altars.Count
                );
            }
        }
    }

    private void CreateAltar(
        int number,
        Vector3 position)
    {
        GameObject obj =
            new GameObject("Fire Altar " + number);

        obj.transform.SetParent(puzzleRoot, true);
        obj.transform.position = position;

        FireAltar altar = obj.AddComponent<FireAltar>();

        altar.Initialize(number);

        altars.Add(altar);
    }

    private void CreateMaterials()
    {
        stoneMaterial = MakeMaterial(
            new Color(0.22f, 0.18f, 0.15f)
        );

        metalMaterial = MakeMaterial(
            new Color(0.31f, 0.19f, 0.09f)
        );

        runeMaterial = MakeMaterial(
            new Color(0.9f, 0.3f, 0.05f)
        );

        runeMaterial.EnableKeyword("_EMISSION");

        runeMaterial.SetColor(
            "_EmissionColor",
            new Color(1f, 0.2f, 0.02f) * 2f
        );
    }

    private void CreateGate()
    {
        gateRoot =
            new GameObject("Elemental Dungeon Gate").transform;

        gateRoot.SetParent(puzzleRoot, true);
        gateRoot.position = gatePosition;

        // Left and right pillars
        for (int side = -1; side <= 1; side += 2)
        {
            GatePart(
                "Gate Pillar",
                new Vector3(
                    side * (gateWidth * 0.5f + 0.3f),
                    gateHeight * 0.5f,
                    0f
                ),
                new Vector3(
                    0.6f,
                    gateHeight,
                    0.8f
                ),
                stoneMaterial,
                gateRoot,
                true
            );
        }

        // Upper frame
        GatePart(
            "Gate Top",
            new Vector3(0f, gateHeight + 0.25f, 0f),
            new Vector3(gateWidth + 1.2f, 0.5f, 0.8f),
            stoneMaterial,
            gateRoot,
            true
        );

        leftDoor = CreateDoor(-1);
        rightDoor = CreateDoor(1);

        // Glowing gate symbol
        GatePart(
            "Gate Symbol",
            new Vector3(0f, gateHeight + 0.25f, -0.45f),
            new Vector3(0.4f, 0.4f, 0.08f),
            runeMaterial,
            gateRoot,
            false
        );

        GameObject glow = new GameObject("Gate Glow");

        glow.transform.SetParent(gateRoot, false);

        glow.transform.localPosition =
            new Vector3(0f, 2f, -0.7f);

        gateLight = glow.AddComponent<Light>();

        gateLight.type = LightType.Point;
        gateLight.color = new Color(1f, 0.2f, 0.03f);
        gateLight.intensity = 2f;
        gateLight.range = 5f;
        gateLight.shadows = LightShadows.None;
    }

    private Transform CreateDoor(int side)
    {
        Transform door = new GameObject(
            side < 0 ? "Left Door" : "Right Door"
        ).transform;

        door.SetParent(gateRoot, false);

        door.localPosition = new Vector3(
            side * gateWidth * 0.25f,
            0f,
            0f
        );

        GatePart(
            "Door Panel",
            new Vector3(0f, gateHeight * 0.5f, 0f),
            new Vector3(
                gateWidth * 0.5f,
                gateHeight,
                0.3f
            ),
            metalMaterial,
            door,
            true
        );

        for (int i = 0; i < 4; i++)
        {
            GatePart(
                "Door Rune " + i,
                new Vector3(
                    0f,
                    0.6f + i * 0.7f,
                    -0.18f
                ),
                new Vector3(0.18f, 0.3f, 0.06f),
                runeMaterial,
                door,
                false
            );
        }

        return door;
    }

    private void UnlockGate()
    {
        gateUnlocked = true;

        runeMaterial.color =
            new Color(0.3f, 1f, 0.35f);

        runeMaterial.SetColor(
            "_EmissionColor",
            new Color(0.15f, 1f, 0.25f) * 3f
        );

        gateLight.color =
            new Color(0.25f, 1f, 0.35f);

        ShowNotification("DUNGEON GATE UNLOCKED!");

        Debug.Log("Dungeon Gate Unlocked!");
    }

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
            gateWidth * 0.5f * smoothProgress;

        leftDoor.localPosition =
            new Vector3(-distance, 0f, 0f);

        rightDoor.localPosition =
            new Vector3(distance, 0f, 0f);
    }

    private void CheckLevelCompletion()
    {
        Vector3 offset =
            player.position - gatePosition;

        // Completion zone directly inside the gate.
        if (Mathf.Abs(offset.x) < gateWidth * 0.5f &&
            Mathf.Abs(offset.y) < 1.5f &&
            Mathf.Abs(offset.z) < 0.65f)
        {
            CompleteLevel();
        }
    }

    private void CompleteLevel()
    {
        if (levelCompleted)
            return;

        levelCompleted = true;

        Debug.Log("Fire Dungeon Completed!");
    }

    private void ShowNotification(string message)
    {
        notification = message;
        notificationTimer = 3f;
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
            GameObject.CreatePrimitive(PrimitiveType.Cube);

        obj.name = partName;

        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;

        obj.GetComponent<Renderer>().sharedMaterial =
            material;

        if (!collision)
        {
            Collider col = obj.GetComponent<Collider>();

            if (col != null)
            {
                col.enabled = false;
                Destroy(col);
            }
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

        GUIStyle title = new GUIStyle(GUI.skin.label);

        title.fontSize = 18;
        title.fontStyle = FontStyle.Bold;
        title.normal.textColor =
            new Color(1f, 0.7f, 0.25f);

        GUIStyle text = new GUIStyle(GUI.skin.label);

        text.fontSize = 14;
        text.normal.textColor = Color.white;

        float x = width - 280f;
        float y = 55f;

        DrawRect(
            new Rect(x, y, 264f, 125f),
            new Color(0.04f, 0.025f, 0.015f, 0.9f)
        );

        GUI.Label(
            new Rect(x + 12f, y + 8f, 240f, 25f),
            "DUNGEON OBJECTIVES",
            title
        );

        GUI.Label(
            new Rect(x + 12f, y + 40f, 240f, 22f),
            "Fire Altars: " +
            ActivatedCount + "/" + altars.Count,
            text
        );

        GUI.Label(
            new Rect(x + 12f, y + 65f, 240f, 22f),
            "Enemies Remaining: " + RemainingEnemies,
            text
        );

        text.normal.textColor = gateUnlocked
            ? Color.green
            : new Color(1f, 0.5f, 0.2f);

        GUI.Label(
            new Rect(x + 12f, y + 90f, 240f, 22f),
            gateUnlocked
                ? "Gate: UNLOCKED"
                : "Gate: LOCKED",
            text
        );

        // Labels above the altars
        if (gameCamera != null)
        {
            GUIStyle altarLabel =
                new GUIStyle(GUI.skin.label);

            altarLabel.fontSize = 13;
            altarLabel.fontStyle = FontStyle.Bold;
            altarLabel.alignment = TextAnchor.MiddleCenter;

            foreach (FireAltar altar in altars)
            {
                if (altar == null)
                    continue;

                Vector3 point =
                    gameCamera.WorldToScreenPoint(
                        altar.transform.position +
                        Vector3.up * 2f
                    );

                if (point.z <= 0f)
                    continue;

                altarLabel.normal.textColor =
                    altar.IsActivated
                        ? Color.green
                        : new Color(1f, 0.65f, 0.2f);

                GUI.Label(
                    new Rect(
                        point.x / scale - 75f,
                        height - point.y / scale,
                        150f,
                        25f
                    ),
                    altar.IsActivated
                        ? "ACTIVATED"
                        : "FIRE ALTAR",
                    altarLabel
                );
            }
        }

        if (notificationTimer > 0f)
        {
            GUIStyle notice =
                new GUIStyle(GUI.skin.label);

            notice.fontSize = 22;
            notice.fontStyle = FontStyle.Bold;
            notice.alignment = TextAnchor.MiddleCenter;
            notice.normal.textColor =
                new Color(1f, 0.8f, 0.3f);

            GUI.Label(
                new Rect(0f, 190f, width, 40f),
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

            GUIStyle complete =
                new GUIStyle(GUI.skin.label);

            complete.fontSize = 42;
            complete.fontStyle = FontStyle.Bold;
            complete.alignment = TextAnchor.MiddleCenter;

            complete.normal.textColor =
                new Color(1f, 0.75f, 0.2f);

            GUI.Label(
                new Rect(
                    0f,
                    height * 0.5f - 100f,
                    width,
                    65f
                ),
                "DUNGEON COMPLETE",
                complete
            );

            text.alignment = TextAnchor.MiddleCenter;
            text.normal.textColor = Color.white;
            text.fontSize = 20;

            GUI.Label(
                new Rect(
                    0f,
                    height * 0.5f - 25f,
                    width,
                    35f
                ),
                "The Awakening of Fire",
                text
            );

            text.fontSize = 16;

            GUI.Label(
                new Rect(
                    0f,
                    height * 0.5f + 25f,
                    width,
                    35f
                ),
                "All objectives completed!",
                text
            );

            GUI.Label(
                new Rect(
                    0f,
                    height * 0.5f + 65f,
                    width,
                    35f
                ),
                "Press R to replay",
                text
            );
        }

        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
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

    private void OnDestroy()
    {
        Destroy(stoneMaterial);
        Destroy(metalMaterial);
        Destroy(runeMaterial);
    }
}
