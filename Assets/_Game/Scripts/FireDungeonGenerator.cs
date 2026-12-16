
using UnityEngine;

[DisallowMultipleComponent]
public class FireDungeonGenerator : MonoBehaviour
{
    [Header("Dungeon Settings")]
    [SerializeField] private int seed = 2026;

    [Header("Lighting Settings")]
    [SerializeField] private float torchIntensity = 5f;
    [SerializeField] private float lavaGlow = 2f;

    private Transform dungeon;
    private System.Random random;

    private Material[] stone;
    private Material wall;
    private Material trim;
    private Material metal;
    private Material lava;
    private Material crystal;
    private Material flame;
    private Material rune;

    public void Generate()
    {
        if (dungeon != null) return;

        random = new System.Random(seed);

        dungeon = new GameObject(
            "Chapter 1 - Fire Dungeon"
        ).transform;

        dungeon.SetParent(transform, false);

        CreateMaterials();
        SetupLighting();
        CreateFoundation();
        CreateFloor();
        CreateLava();
        CreateWalls();
        CreatePillars();
        CreateTorches();
        CreateCrystals();
        CreateEntrance();
        CreateRunes();
        CreateDebris();
    }

    private void CreateMaterials()
    {
        stone = new Material[5];

        for (int i = 0; i < stone.Length; i++)
        {
            float shade = 0.19f + i * 0.025f;

            stone[i] = MakeMaterial(
                new Color(shade, shade * 0.9f, shade * 0.8f)
            );
        }

        wall = MakeMaterial(
            new Color(0.17f, 0.14f, 0.12f)
        );

        trim = MakeMaterial(
            new Color(0.35f, 0.26f, 0.18f)
        );

        metal = MakeMaterial(
            new Color(0.09f, 0.08f, 0.07f)
        );

        lava = MakeMaterial(
            new Color(1f, 0.18f, 0.015f),
            lavaGlow
        );

        crystal = MakeMaterial(
            new Color(1f, 0.27f, 0.025f),
            1.5f
        );

        flame = MakeMaterial(
            new Color(1f, 0.65f, 0.08f),
            3f
        );

        rune = MakeMaterial(
            new Color(1f, 0.35f, 0.04f),
            2f
        );
    }

    private Material MakeMaterial(
        Color color,
        float emission = 0f)
    {
        Shader shader = Shader.Find(
            "Universal Render Pipeline/Lit"
        );

        if (shader == null)
            shader = Shader.Find("Standard");

        Material material = new Material(shader);

        material.color = color;

        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.15f);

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

    private void SetupLighting()
    {
        RenderSettings.ambientMode =
            UnityEngine.Rendering.AmbientMode.Flat;

        RenderSettings.ambientLight =
            new Color(0.32f, 0.27f, 0.24f);

        Light[] lights = FindObjectsByType<Light>(
            FindObjectsSortMode.None
        );

        foreach (Light light in lights)
        {
            if (light.type == LightType.Directional)
            {
                light.color =
                    new Color(1f, 0.82f, 0.65f);

                light.intensity = 0.8f;
                light.shadows = LightShadows.Soft;

                light.transform.rotation =
                    Quaternion.Euler(50f, -35f, 0f);
            }
        }

        Camera cam = Camera.main;

        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;

            cam.backgroundColor =
                new Color(0.035f, 0.025f, 0.02f);
        }
    }

    private void CreateFoundation()
    {
        Block(
            "Dungeon Foundation",
            new Vector3(0, -1.1f, 0),
            new Vector3(26, 1.5f, 28),
            wall
        );
    }

    private void CreateFloor()
    {
        // Lantai batu utama.
        Block(
            "Walkable Floor",
            new Vector3(0, -0.2f, 0),
            new Vector3(16, 0.4f, 24),
            wall
        );

        // Ubin batu dekoratif.
        for (int x = -4; x < 4; x++)
        {
            for (int z = -6; z < 6; z++)
            {
                Material selected =
                    stone[random.Next(stone.Length)];

                Block(
                    "Stone Tile",
                    new Vector3(
                        x * 2f + 1f,
                        0.015f,
                        z * 2f + 1f
                    ),
                    new Vector3(1.94f, 0.03f, 1.94f),
                    selected,
                    false
                );
            }
        }
    }

    private void CreateLava()
    {
        for (int side = -1; side <= 1; side += 2)
        {
            Block(
                "Lava River",
                new Vector3(side * 10f, -0.15f, 0),
                new Vector3(3.5f, 0.12f, 24),
                lava,
                false
            );

            Block(
                "Lava Safety Border",
                new Vector3(side * 8f, 0.35f, 0),
                new Vector3(0.55f, 0.7f, 24),
                trim
            );

            for (int z = -8; z <= 8; z += 8)
            {
                CreateLight(
                    new Vector3(side * 10f, 0.8f, z),
                    new Color(1f, 0.22f, 0.03f),
                    3f,
                    6f
                );
            }
        }
    }

    private void CreateWalls()
    {
        for (int side = -1; side <= 1; side += 2)
        {
            for (int z = -6; z < 6; z++)
            {
                for (int row = 0; row < 3; row++)
                {
                    Block(
                        "Side Wall Stone",
                        new Vector3(
                            side * 12f,
                            row + 0.5f,
                            z * 2f + 1f
                        ),
                        new Vector3(1.2f, 0.96f, 1.96f),
                        stone[random.Next(stone.Length)]
                    );
                }
            }

            Block(
                "Wall Crown",
                new Vector3(side * 12f, 3.1f, 0),
                new Vector3(1.5f, 0.25f, 24),
                trim
            );
        }

        // Dinding belakang.
        Block(
            "North Wall",
            new Vector3(0, 2f, 12.5f),
            new Vector3(25, 4f, 1f),
            wall
        );

        // Dinding depan dibuat rendah agar kamera
        // tidak terhalang.
        Block(
            "South Wall",
            new Vector3(0, 0.4f, -12.5f),
            new Vector3(25, 0.8f, 1f),
            wall
        );
    }

    private void CreatePillars()
    {
        for (int side = -1; side <= 1; side += 2)
        {
            for (int z = -8; z <= 8; z += 8)
            {
                Vector3 position =
                    new Vector3(side * 6.5f, 0, z);

                Block(
                    "Pillar Base",
                    position + Vector3.up * 0.2f,
                    new Vector3(1.8f, 0.4f, 1.8f),
                    trim
                );

                Block(
                    "Pillar Body",
                    position + Vector3.up * 1.7f,
                    new Vector3(1.2f, 3f, 1.2f),
                    wall
                );

                Block(
                    "Pillar Capital",
                    position + Vector3.up * 3.3f,
                    new Vector3(1.7f, 0.35f, 1.7f),
                    trim
                );

                Block(
                    "Pillar Glowing Rune",
                    position + new Vector3(0, 1.8f, -0.62f),
                    new Vector3(0.35f, 0.8f, 0.04f),
                    rune,
                    false
                );
            }
        }
    }

    private void CreateTorches()
    {
        for (int side = -1; side <= 1; side += 2)
        {
            for (int z = -8; z <= 8; z += 8)
            {
                Vector3 position =
                    new Vector3(side * 5.5f, 0, z);

                Block(
                    "Torch Stand",
                    position + Vector3.up * 0.8f,
                    new Vector3(0.16f, 1.6f, 0.16f),
                    metal
                );

                Block(
                    "Torch Bowl",
                    position + Vector3.up * 1.65f,
                    new Vector3(0.55f, 0.2f, 0.55f),
                    trim,
                    false
                );

                GameObject fire = Primitive(
                    "Torch Flame",
                    PrimitiveType.Sphere,
                    position + Vector3.up * 1.95f,
                    new Vector3(0.32f, 0.65f, 0.32f),
                    flame,
                    false
                );

                fire.transform.rotation =
                    Quaternion.Euler(0, 0, 12f);

                CreateLight(
                    position + Vector3.up * 2.2f,
                    new Color(1f, 0.42f, 0.08f),
                    torchIntensity,
                    7f
                );

                CreateEmbers(
                    position + Vector3.up * 1.9f
                );
            }
        }
    }

    private void CreateEmbers(Vector3 position)
    {
        GameObject obj = new GameObject("Fire Embers");

        obj.transform.SetParent(dungeon, false);
        obj.transform.localPosition = position;

        ParticleSystem ps =
            obj.AddComponent<ParticleSystem>();

        ps.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        var main = ps.main;
        main.loop = true;
        main.startLifetime = 1.2f;
        main.startSpeed = 0.65f;
        main.startSize = 0.055f;
        main.startColor =
            new Color(1f, 0.45f, 0.05f);
        main.maxParticles = 40;
        main.gravityModifier = -0.15f;

        var emission = ps.emission;
        emission.rateOverTime = 12f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 15f;
        shape.radius = 0.12f;

        obj.transform.localRotation =
            Quaternion.Euler(-90f, 0, 0);

        var renderer =
            obj.GetComponent<ParticleSystemRenderer>();

        Shader particleShader = Shader.Find(
            "Universal Render Pipeline/Particles/Unlit"
        );

        if (particleShader != null)
        {
            renderer.sharedMaterial =
                new Material(particleShader);
        }

        ps.Play();
    }

    private void CreateCrystals()
    {
        for (int side = -1; side <= 1; side += 2)
        {
            for (int z = -6; z <= 6; z += 6)
            {
                Vector3 center =
                    new Vector3(side * 7f, 0, z);

                for (int i = 0; i < 3; i++)
                {
                    float height = Range(0.5f, 1.3f);

                    GameObject gem = Block(
                        "Fire Crystal",
                        center + new Vector3(
                            Range(-0.3f, 0.3f),
                            height * 0.45f,
                            Range(-0.3f, 0.3f)
                        ),
                        new Vector3(
                            0.28f,
                            height,
                            0.28f
                        ),
                        crystal,
                        false
                    );

                    gem.transform.rotation =
                        Quaternion.Euler(
                            Range(-20f, 20f),
                            45f,
                            Range(-20f, 20f)
                        );
                }
            }
        }
    }

    private void CreateEntrance()
    {
        Vector3 center = new Vector3(0, 0, 11.5f);

        for (int side = -1; side <= 1; side += 2)
        {
            Block(
                "Gate Column",
                center + new Vector3(side * 2f, 2f, 0),
                new Vector3(1f, 4f, 1.2f),
                trim
            );
        }

        Block(
            "Gate Lintel",
            center + Vector3.up * 4.2f,
            new Vector3(5f, 0.65f, 1.3f),
            trim
        );

        Block(
            "Sealed Ancient Gate",
            center + Vector3.up * 1.8f,
            new Vector3(3f, 3.6f, 0.35f),
            metal
        );

        GameObject symbol = Block(
            "Fire Gate Symbol",
            center + new Vector3(0, 2.2f, -0.22f),
            new Vector3(0.8f, 0.8f, 0.08f),
            rune,
            false
        );

        symbol.transform.rotation =
            Quaternion.Euler(0, 0, 45f);

        CreateLight(
            center + new Vector3(0, 2.5f, -1f),
            new Color(1f, 0.2f, 0.02f),
            4f,
            6f
        );
    }

    private void CreateRunes()
    {
        const int segments = 24;
        const float radius = 2.2f;

        for (int i = 0; i < segments; i++)
        {
            float angle =
                i * Mathf.PI * 2f / segments;

            Vector3 position = new Vector3(
                Mathf.Cos(angle) * radius,
                0.045f,
                Mathf.Sin(angle) * radius
            );

            GameObject piece = Block(
                "Ancient Rune Circle",
                position,
                new Vector3(0.5f, 0.02f, 0.075f),
                rune,
                false
            );

            piece.transform.rotation =
                Quaternion.Euler(
                    0,
                    -angle * Mathf.Rad2Deg - 90f,
                    0
                );
        }

        GameObject symbol = Block(
            "Spawn Rune",
            new Vector3(0, 0.045f, 0),
            new Vector3(0.7f, 0.02f, 0.7f),
            rune,
            false
        );

        symbol.transform.rotation =
            Quaternion.Euler(0, 45f, 0);
    }

    private void CreateDebris()
    {
        for (int i = 0; i < 24; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float size = Range(0.15f, 0.4f);

            GameObject rock = Block(
                "Stone Debris",
                new Vector3(
                    side * Range(6.8f, 7.5f),
                    size * 0.3f,
                    Range(-11f, 11f)
                ),
                new Vector3(size, size * 0.6f, size),
                wall,
                false
            );

            rock.transform.rotation =
                Quaternion.Euler(
                    Range(0, 30),
                    Range(0, 360),
                    Range(0, 30)
                );
        }
    }

    private void CreateLight(
        Vector3 position,
        Color color,
        float intensity,
        float range)
    {
        GameObject obj = new GameObject("Fire Light");

        obj.transform.SetParent(dungeon, false);
        obj.transform.localPosition = position;

        Light light = obj.AddComponent<Light>();

        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;

        // Hemat performa untuk target mobile.
        light.shadows = LightShadows.None;
    }

    private GameObject Block(
        string objectName,
        Vector3 position,
        Vector3 scale,
        Material material,
        bool collision = true)
    {
        return Primitive(
            objectName,
            PrimitiveType.Cube,
            position,
            scale,
            material,
            collision
        );
    }

    private GameObject Primitive(
        string objectName,
        PrimitiveType type,
        Vector3 position,
        Vector3 scale,
        Material material,
        bool collision)
    {
        GameObject obj =
            GameObject.CreatePrimitive(type);

        obj.name = objectName;
        obj.transform.SetParent(dungeon, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;

        obj.GetComponent<Renderer>().sharedMaterial =
            material;

        if (!collision)
        {
            Collider collider = obj.GetComponent<Collider>();

            if (collider != null)
            {
                collider.enabled = false;
                Destroy(collider);
            }
        }

        return obj;
    }

    private float Range(float min, float max)
    {
        return min +
            (float)random.NextDouble() * (max - min);
    }

    private void OnDestroy()
    {
        if (stone != null)
        {
            foreach (Material material in stone)
                if (material != null) Destroy(material);
        }

        Material[] materials =
        {
            wall, trim, metal, lava,
            crystal, flame, rune
        };

        foreach (Material material in materials)
            if (material != null) Destroy(material);
    }
}
