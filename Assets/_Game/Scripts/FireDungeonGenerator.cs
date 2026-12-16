
using UnityEngine;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class FireDungeonGenerator : MonoBehaviour
{
    // Fixed map scale: exactly 2x.
    private const float MAP_SCALE = 2f;

    [Header("Platform Settings")]
    [SerializeField] private float platformThickness = 3f;
    [SerializeField] private float stoneTileSize = 1.5f;
    [SerializeField] private bool generateStoneTiles = true;

    [Header("Stair Settings")]
    [SerializeField] private float stairWidth = 2.8f;
    [SerializeField] private float stairDepth = 0.55f;
    [SerializeField] private float stairRiser = 0.18f;

    [Header("Lava Settings")]
    [SerializeField] private float lavaSizeX = 180f;
    [SerializeField] private float lavaSizeZ = 240f;
    [SerializeField] private float lavaLevel = -3.7f;
    [SerializeField] private float lavaGlow = 2.5f;
    [SerializeField] private int emberCount = 35;
    [SerializeField] private int basaltCount = 65;

    [Header("Lighting")]
    [SerializeField] private float torchIntensity = 3.5f;
    [SerializeField] private bool generateTorches = true;

    private Transform dungeon;
    private Transform lavaRoot;

    private System.Random random;

    private Material stone;
    private Material[] stoneVariants;
    private Material darkStone;
    private Material trim;
    private Material metal;
    private Material lavaMaterial;
    private Material flameMaterial;

    private Renderer lavaRenderer;
    private MaterialPropertyBlock lavaProperties;

    // Only meshes and materials created by this generator.
    private readonly List<Mesh> generatedMeshes =
        new List<Mesh>();

    private readonly List<Material> generatedMaterials =
        new List<Material>();

    private readonly List<PlatformData> platforms =
        new List<PlatformData>();

    private struct PlatformData
    {
        public string name;
        public Vector2[] points;
        public float height;
    }

    // =====================================================
    // PLATFORM LAYOUT
    // X = horizontal
    // Z = vertical
    // All horizontal coordinates use MAP_SCALE = 2.
    // =====================================================

    private void DefinePlatforms()
    {
        platforms.Clear();

        // NORTH: Entrance platform
        AddPlatform(
            "Northern Entrance",
            new Vector2[]
            {
                new Vector2(-4f, 17f),
                new Vector2(4f, 17f),
                new Vector2(5f, 12f),
                new Vector2(3f, 9f),
                new Vector2(-4f, 9f),
                new Vector2(-6f, 13f)
            },
            0.8f
        );

        // CENTER: Main temple
        AddPlatform(
            "Central Temple",
            new Vector2[]
            {
                new Vector2(-7f, 9f),
                new Vector2(7f, 9f),
                new Vector2(8f, 4f),
                new Vector2(6f, 1f),
                new Vector2(7f, -5f),
                new Vector2(4f, -8f),
                new Vector2(-5f, -8f),
                new Vector2(-8f, -5f),
                new Vector2(-8f, 4f)
            },
            0f
        );

        // EAST: Large chamber
        AddPlatform(
            "Eastern Chamber",
            new Vector2[]
            {
                new Vector2(7f, 2f),
                new Vector2(14f, 3f),
                new Vector2(17f, 0f),
                new Vector2(17f, -7f),
                new Vector2(13f, -10f),
                new Vector2(7f, -9f),
                new Vector2(6f, -5f)
            },
            0.65f
        );

        // EAST: Upper room
        AddPlatform(
            "Eastern Upper Room",
            new Vector2[]
            {
                new Vector2(12f, 11f),
                new Vector2(18f, 11f),
                new Vector2(19f, 6f),
                new Vector2(17f, 4f),
                new Vector2(12f, 5f)
            },
            1f
        );

        // WEST: Middle chamber
        AddPlatform(
            "Western Chamber",
            new Vector2[]
            {
                new Vector2(-9f, 3f),
                new Vector2(-16f, 4f),
                new Vector2(-18f, 1f),
                new Vector2(-17f, -5f),
                new Vector2(-13f, -7f),
                new Vector2(-8f, -5f)
            },
            0.35f
        );

        // WEST: Lower room
        AddPlatform(
            "Western Lower Room",
            new Vector2[]
            {
                new Vector2(-14f, -7f),
                new Vector2(-8f, -8f),
                new Vector2(-8f, -12f),
                new Vector2(-12f, -14f),
                new Vector2(-17f, -12f),
                new Vector2(-18f, -9f)
            },
            0.2f
        );

        // SOUTH: Lower chamber
        AddPlatform(
            "Southern Chamber",
            new Vector2[]
            {
                new Vector2(-4f, -12f),
                new Vector2(7f, -12f),
                new Vector2(10f, -16f),
                new Vector2(9f, -23f),
                new Vector2(5f, -26f),
                new Vector2(-3f, -25f),
                new Vector2(-6f, -21f)
            },
            0.55f
        );

        // SOUTH WEST: Rocky island
        AddPlatform(
            "Southwestern Rocky Island",
            new Vector2[]
            {
                new Vector2(-18f, -13f),
                new Vector2(-9f, -13f),
                new Vector2(-7f, -17f),
                new Vector2(-8f, -23f),
                new Vector2(-12f, -28f),
                new Vector2(-18f, -27f),
                new Vector2(-21f, -22f)
            },
            0.25f
        );

        // SOUTH EAST: Isolated platform
        AddPlatform(
            "Southeastern Platform",
            new Vector2[]
            {
                new Vector2(9f, -15f),
                new Vector2(17f, -15f),
                new Vector2(19f, -19f),
                new Vector2(18f, -25f),
                new Vector2(14f, -28f),
                new Vector2(9f, -25f)
            },
            0.9f
        );

        // WESTERN OUTER PLATFORM
        AddPlatform(
            "Western Outer Platform",
            new Vector2[]
            {
                new Vector2(-22f, -5f),
                new Vector2(-18f, -5f),
                new Vector2(-17f, -11f),
                new Vector2(-20f, -15f),
                new Vector2(-23f, -12f)
            },
            0.15f
        );
    }

    private void AddPlatform(
        string platformName,
        Vector2[] points,
        float height)
    {
        platforms.Add(new PlatformData
        {
            name = platformName,
            points = points,
            height = height
        });
    }

    // =====================================================
    // SCALE HELPERS
    // =====================================================

    private Vector2 ScalePoint(Vector2 point)
    {
        return point * MAP_SCALE;
    }

    private Vector3 ScalePosition(
        Vector2 point,
        float height)
    {
        return new Vector3(
            point.x * MAP_SCALE,
            height,
            point.y * MAP_SCALE
        );
    }

    // =====================================================
    // GENERATION
    // =====================================================

    public void Generate()
    {
        if (dungeon != null)
            return;

        random = new System.Random(2026);

        DefinePlatforms();

        Transform existing =
            transform.Find("Chapter 1 - Fire Dungeon");

        if (existing != null)
        {
            Debug.LogWarning(
                "[FireDungeon] Old generated dungeon found. " +
                "Remove it before generating a new one."
            );

            return;
        }

        dungeon = new GameObject(
            "Chapter 1 - Fire Dungeon"
        ).transform;

        dungeon.SetParent(transform, false);
        dungeon.localScale = Vector3.one;

        lavaRoot = new GameObject(
            "Living Lava"
        ).transform;

        lavaRoot.SetParent(dungeon, false);

        CreateMaterials();
        CreateLava();
        CreatePlatforms();
        CreateBridges();

        CreateLavaEmbers();
        CreateBasaltRocks();

        if (generateTorches)
            CreateTorches();

        SetupLighting();

        Debug.Log(
            "[FireDungeon] Generation complete. Map scale: 2x."
        );
    }

    // =====================================================
    // MATERIAL MANAGEMENT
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
                "[FireDungeon] No compatible material shader found."
            );

            return null;
        }

        Material material = new Material(shader);

        material.color = color;

        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.22f);

        if (emission > 0f)
        {
            material.EnableKeyword("_EMISSION");

            material.SetColor(
                "_EmissionColor",
                color * emission
            );
        }

        generatedMaterials.Add(material);

        return material;
    }

    private void CreateMaterials()
    {
        stone = MakeMaterial(
            new Color(0.24f, 0.20f, 0.17f)
        );

        darkStone = MakeMaterial(
            new Color(0.10f, 0.075f, 0.06f)
        );

        trim = MakeMaterial(
            new Color(0.52f, 0.34f, 0.17f)
        );

        metal = MakeMaterial(
            new Color(0.13f, 0.12f, 0.11f)
        );

        flameMaterial = MakeMaterial(
            new Color(1f, 0.43f, 0.04f),
            3f
        );

        lavaMaterial = MakeMaterial(
            new Color(1f, 0.25f, 0.015f),
            2.5f
        );

        stoneVariants = new Material[5];

        for (int i = 0; i < stoneVariants.Length; i++)
        {
            float shade = 0.20f + i * 0.025f;

            stoneVariants[i] = MakeMaterial(
                new Color(
                    shade,
                    shade * 0.86f,
                    shade * 0.73f
                )
            );
        }
    }

    // =====================================================
    // LAVA
    // =====================================================

    private void CreateLava()
    {
        GameObject lavaObject =
            GameObject.CreatePrimitive(
                PrimitiveType.Cube
            );

        lavaObject.name = "Animated Lava Ocean";

        lavaObject.transform.SetParent(
            lavaRoot,
            false
        );

        lavaObject.transform.localPosition =
            new Vector3(0f, lavaLevel, 0f);

        lavaObject.transform.localScale =
            new Vector3(
                lavaSizeX,
                0.5f,
                lavaSizeZ
            );

        lavaRenderer =
            lavaObject.GetComponent<Renderer>();

        lavaRenderer.sharedMaterial = lavaMaterial;

        Collider collider =
            lavaObject.GetComponent<Collider>();

        if (collider != null)
        {
            collider.enabled = false;
            Destroy(collider);
        }

        lavaProperties =
            new MaterialPropertyBlock();
    }

    private void AnimateLava()
    {
        if (lavaRenderer == null)
            return;

        float pulse =
            0.85f +
            Mathf.Sin(Time.time * 1.8f) * 0.18f;

        float secondary =
            Mathf.Sin(Time.time * 3.4f) * 0.08f;

        Color glow = new Color(
            1f,
            0.25f + secondary,
            0.015f
        ) * lavaGlow * pulse;

        lavaProperties.SetColor(
            "_EmissionColor",
            glow
        );

        lavaRenderer.SetPropertyBlock(
            lavaProperties
        );
    }

    // =====================================================
    // PLATFORM GENERATION
    // =====================================================

    private void CreatePlatforms()
    {
        foreach (PlatformData data in platforms)
        {
            CreatePlatform(data);
        }
    }

    private void CreatePlatform(PlatformData data)
    {
        GameObject obj =
            new GameObject(data.name);

        obj.transform.SetParent(dungeon, false);

        Mesh mesh = CreateExtrudedPolygon(
            data.points,
            data.height,
            data.height - platformThickness
        );

        if (mesh == null)
            return;

        MeshFilter filter =
            obj.AddComponent<MeshFilter>();

        filter.sharedMesh = mesh;

        MeshRenderer renderer =
            obj.AddComponent<MeshRenderer>();

        renderer.sharedMaterial = stone;

        MeshCollider collider =
            obj.AddComponent<MeshCollider>();

        collider.sharedMesh = mesh;

        if (generateStoneTiles)
            CreatePlatformTiles(data);
    }

    // =====================================================
    // EXTRUDED POLYGON MESH
    // Uses ear clipping to support concave polygons.
    // =====================================================

    private Mesh CreateExtrudedPolygon(
        Vector2[] polygon,
        float top,
        float bottom)
    {
        if (polygon == null || polygon.Length < 3)
            return null;

        List<int> topTriangles =
            TriangulatePolygon(polygon);

        if (topTriangles.Count == 0)
        {
            Debug.LogError(
                "[FireDungeon] Platform triangulation failed."
            );

            return null;
        }

        int count = polygon.Length;

        List<Vector3> vertices =
            new List<Vector3>();

        List<int> triangles =
            new List<int>();

        // Top perimeter
        for (int i = 0; i < count; i++)
            vertices.Add(ScalePosition(polygon[i], top));

        // Bottom perimeter
        for (int i = 0; i < count; i++)
            vertices.Add(ScalePosition(polygon[i], bottom));

        // Top surface
        float area = CalculatePolygonArea(polygon);
        bool ccw = area > 0f;

        for (int i = 0; i < topTriangles.Count; i += 3)
        {
            int a = topTriangles[i];
            int b = topTriangles[i + 1];
            int c = topTriangles[i + 2];

            triangles.Add(a);

            // Ensure normal faces upward.
            if (ccw)
            {
                triangles.Add(c);
                triangles.Add(b);
            }
            else
            {
                triangles.Add(b);
                triangles.Add(c);
            }
        }

        // Bottom surface, reverse winding.
        for (int i = 0; i < topTriangles.Count; i += 3)
        {
            int a = topTriangles[i] + count;
            int b = topTriangles[i + 1] + count;
            int c = topTriangles[i + 2] + count;

            triangles.Add(a);
            triangles.Add(c);
            triangles.Add(b);
        }

        // Side faces.
        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;

            int topA = i;
            int topB = next;

            int bottomA = i + count;
            int bottomB = next + count;

            if (ccw)
            {
                triangles.Add(topA);
                triangles.Add(bottomA);
                triangles.Add(topB);

                triangles.Add(topB);
                triangles.Add(bottomA);
                triangles.Add(bottomB);
            }
            else
            {
                triangles.Add(topA);
                triangles.Add(topB);
                triangles.Add(bottomA);

                triangles.Add(topB);
                triangles.Add(bottomB);
                triangles.Add(bottomA);
            }
        }

        Mesh mesh = new Mesh();

        mesh.name = "Generated Fire Platform Mesh";

        mesh.indexFormat =
            UnityEngine.Rendering.IndexFormat.UInt32;

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        generatedMeshes.Add(mesh);

        return mesh;
    }

    // =====================================================
    // EAR CLIPPING TRIANGULATION
    // =====================================================

    private List<int> TriangulatePolygon(
        Vector2[] polygon)
    {
        List<int> result = new List<int>();

        List<int> remaining = new List<int>();

        for (int i = 0; i < polygon.Length; i++)
            remaining.Add(i);

        bool ccw = CalculatePolygonArea(polygon) > 0f;

        int safety = polygon.Length * polygon.Length;

        while (remaining.Count > 3 && safety-- > 0)
        {
            bool clipped = false;

            for (int i = 0; i < remaining.Count; i++)
            {
                int previous =
                    remaining[
                        (i - 1 + remaining.Count) %
                        remaining.Count
                    ];

                int current = remaining[i];

                int next =
                    remaining[
                        (i + 1) % remaining.Count
                    ];

                Vector2 a = polygon[previous];
                Vector2 b = polygon[current];
                Vector2 c = polygon[next];

                float cross = Cross(b - a, c - b);

                if (ccw ? cross <= 0.0001f :
                    cross >= -0.0001f)
                    continue;

                bool containsPoint = false;

                foreach (int index in remaining)
                {
                    if (index == previous ||
                        index == current ||
                        index == next)
                        continue;

                    if (PointInTriangle(
                        polygon[index],
                        a, b, c))
                    {
                        containsPoint = true;
                        break;
                    }
                }

                if (containsPoint)
                    continue;

                result.Add(previous);
                result.Add(current);
                result.Add(next);

                remaining.RemoveAt(i);

                clipped = true;
                break;
            }

            if (!clipped)
            {
                Debug.LogError(
                    "[FireDungeon] Cannot triangulate polygon. " +
                    "Check for self-intersections."
                );

                return new List<int>();
            }
        }

        if (remaining.Count == 3)
        {
            result.Add(remaining[0]);
            result.Add(remaining[1]);
            result.Add(remaining[2]);
        }

        return result;
    }

    private float CalculatePolygonArea(Vector2[] polygon)
    {
        float area = 0f;

        for (int i = 0; i < polygon.Length; i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[(i + 1) % polygon.Length];

            area += a.x * b.y - b.x * a.y;
        }

        return area * 0.5f;
    }

    private float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }

    private bool PointInTriangle(
        Vector2 p,
        Vector2 a,
        Vector2 b,
        Vector2 c)
    {
        float d1 = Cross(b - a, p - a);
        float d2 = Cross(c - b, p - b);
        float d3 = Cross(a - c, p - c);

        bool negative =
            d1 < -0.0001f ||
            d2 < -0.0001f ||
            d3 < -0.0001f;

        bool positive =
            d1 > 0.0001f ||
            d2 > 0.0001f ||
            d3 > 0.0001f;

        return !(negative && positive);
    }

    // =====================================================
    // POLYGON TEST
    // =====================================================

    private bool InsidePolygon(
        Vector2 worldPoint,
        Vector2[] localPolygon)
    {
        bool inside = false;

        for (
            int i = 0, j = localPolygon.Length - 1;
            i < localPolygon.Length;
            j = i++
        )
        {
            Vector2 a = ScalePoint(localPolygon[i]);
            Vector2 b = ScalePoint(localPolygon[j]);

            bool intersect =
                ((a.y > worldPoint.y) !=
                 (b.y > worldPoint.y)) &&
                (worldPoint.x <
                 (b.x - a.x) *
                 (worldPoint.y - a.y) /
                 (b.y - a.y) + a.x);

            if (intersect)
                inside = !inside;
        }

        return inside;
    }

    // =====================================================
    // FLOOR TILES
    // =====================================================

    private void CreatePlatformTiles(PlatformData data)
    {
        float step = Mathf.Max(0.5f, stoneTileSize);

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minZ = float.MaxValue;
        float maxZ = float.MinValue;

        foreach (Vector2 point in data.points)
        {
            Vector2 p = ScalePoint(point);

            minX = Mathf.Min(minX, p.x);
            maxX = Mathf.Max(maxX, p.x);

            minZ = Mathf.Min(minZ, p.y);
            maxZ = Mathf.Max(maxZ, p.y);
        }

        for (float x = minX; x < maxX; x += step)
        {
            for (float z = minZ; z < maxZ; z += step)
            {
                Vector2 center = new Vector2(
                    x + step * 0.5f,
                    z + step * 0.5f
                );

                if (!InsidePolygon(center, data.points))
                    continue;

                Material selected =
                    stoneVariants[
                        random.Next(stoneVariants.Length)
                    ];

                Block(
                    "Dungeon Floor Tile",
                    new Vector3(
                        center.x,
                        data.height + 0.025f,
                        center.y
                    ),
                    new Vector3(
                        step - 0.04f,
                        0.04f,
                        step - 0.04f
                    ),
                    selected,
                    false
                );
            }
        }
    }

    // =====================================================
    // PLATFORM EDGES
    // =====================================================

    private void CreatePlatformEdgeDetails(
        PlatformData data)
    {
        for (int i = 0; i < data.points.Length; i++)
        {
            Vector2 a = ScalePoint(data.points[i]);

            Vector2 b = ScalePoint(
                data.points[
                    (i + 1) % data.points.Length
                ]
            );

            Vector2 direction = b - a;

            if (direction.magnitude < 0.5f)
                continue;

            Vector2 midpoint = (a + b) * 0.5f;

            GameObject edge = Block(
                "Rocky Platform Edge",
                new Vector3(
                    midpoint.x,
                    data.height - 0.12f,
                    midpoint.y
                ),
                new Vector3(
                    0.35f,
                    0.35f,
                    direction.magnitude
                ),
                darkStone,
                false
            );

            edge.transform.localRotation =
                Quaternion.LookRotation(
                    new Vector3(
                        direction.x,
                        0f,
                        direction.y
                    )
                );
        }
    }

    // =====================================================
    // BRIDGES AND STAIRS
    // Each call uses exactly 5 arguments.
    // =====================================================

    private void CreateBridges()
    {
        CreateStairs(
            "Northern Entrance Stairs",
            new Vector2(0f, 5.5f),
            0f,
            new Vector2(0f, 9.5f),
            0.8f
        );

        CreateStairs(
            "Eastern Bridge Stairs",
            new Vector2(5.5f, -3f),
            0f,
            new Vector2(8.5f, -3f),
            0.65f
        );

        CreateStairs(
            "Western Bridge Stairs",
            new Vector2(-5.5f, -3f),
            0f,
            new Vector2(-10f, -3f),
            0.35f
        );

        CreateStairs(
            "Southern Grand Staircase",
            new Vector2(2f, -7f),
            0f,
            new Vector2(2f, -12.5f),
            0.55f
        );

        CreateStairs(
            "Western Lower Staircase",
            new Vector2(-13f, -6f),
            0.35f,
            new Vector2(-13f, -8f),
            0.2f
        );

        CreateStairs(
            "Southeast Bridge",
            new Vector2(8f, -18f),
            0.55f,
            new Vector2(10f, -20f),
            0.9f
        );

        CreateStairs(
            "Southwestern Bridge",
            new Vector2(-4f, -20f),
            0.55f,
            new Vector2(-9f, -20f),
            0.25f
        );

        CreateStairs(
            "Upper Eastern Access",
            new Vector2(6f, 7f),
            0f,
            new Vector2(12f, 8f),
            1f
        );
    }

    // =====================================================
    // STAIR GENERATOR
    // =====================================================

    private void CreateStairs(
        string stairName,
        Vector2 start,
        float startHeight,
        Vector2 end,
        float endHeight)
    {
        Vector3 startWorld =
            ScalePosition(start, startHeight);

        Vector3 endWorld =
            ScalePosition(end, endHeight);

        Vector3 direction =
            endWorld - startWorld;

        direction.y = 0f;

        float distance = direction.magnitude;

        if (distance < 0.1f)
            return;

        direction.Normalize();

        float width = stairWidth * MAP_SCALE;
        float depth = stairDepth * MAP_SCALE;

        int steps = Mathf.Max(
            2,
            Mathf.CeilToInt(distance / depth)
        );

        float stepDepth = distance / steps;

        float totalRise = endHeight - startHeight;

        for (int i = 0; i < steps; i++)
        {
            float t = (i + 1f) / steps;

            float height =
                startHeight + totalRise * t;

            Vector3 position =
                startWorld +
                direction * (stepDepth * (i + 0.5f));

            float riser = Mathf.Max(
                0.12f,
                Mathf.Abs(totalRise) / steps +
                stairRiser
            );

            position.y = height - riser * 0.5f;

            GameObject step = Block(
                stairName + " Step " + i,
                position,
                new Vector3(
                    width,
                    riser,
                    stepDepth + 0.08f
                ),
                stoneVariants[
                    i % stoneVariants.Length
                ],
                true
            );

            step.transform.rotation =
                Quaternion.LookRotation(direction);
        }

        Vector3 midpoint =
            (startWorld + endWorld) * 0.5f;

        Vector3 right =
            Vector3.Cross(
                direction,
                Vector3.up
            ).normalized;

        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 sidePosition =
                midpoint +
                right * (width * 0.5f) * side;

            Block(
                stairName + " Side Support",
                sidePosition + Vector3.down * 0.3f,
                new Vector3(
                    0.3f,
                    0.6f,
                    distance
                ),
                darkStone,
                false
            ).transform.rotation =
                Quaternion.LookRotation(direction);
        }
    }

    // =====================================================
    // LAVA EMBERS
    // =====================================================

    private void CreateLavaEmbers()
    {
        for (int i = 0; i < emberCount; i++)
        {
            Vector2 position = FindLavaPosition();

            CreateEmberSystem(
                new Vector3(
                    position.x,
                    lavaLevel + 0.6f,
                    position.y
                )
            );
        }
    }

    private void CreateEmberSystem(Vector3 position)
    {
        GameObject obj =
            new GameObject("Floating Lava Embers");

        obj.transform.SetParent(lavaRoot, false);
        obj.transform.localPosition = position;

        ParticleSystem ps =
            obj.AddComponent<ParticleSystem>();

        ps.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        var main = ps.main;

        main.loop = true;
        main.startLifetime = 2f;
        main.startSpeed = 0.45f;
        main.startSize = 0.12f;

        main.startColor =
            new Color(1f, 0.45f, 0.04f);

        main.maxParticles = 35;
        main.gravityModifier = -0.08f;

        var emission = ps.emission;
        emission.rateOverTime = 7f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 1.3f;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.y = 0.4f;

        var renderer =
            obj.GetComponent<ParticleSystemRenderer>();

        Shader shader = Shader.Find(
            "Universal Render Pipeline/Particles/Unlit"
        );

        if (shader == null)
            shader = Shader.Find(
                "Particles/Standard Unlit"
            );

        if (shader != null)
        {
            Material particleMaterial =
                new Material(shader);

            particleMaterial.color =
                new Color(1f, 0.45f, 0.03f);

            generatedMaterials.Add(particleMaterial);

            renderer.sharedMaterial =
                particleMaterial;
        }

        ps.Play();
    }

    // =====================================================
    // BASALT ROCKS
    // =====================================================

    private void CreateBasaltRocks()
    {
        for (int i = 0; i < basaltCount; i++)
        {
            Vector2 p = FindLavaPosition();

            float size = Range(0.4f, 1.2f);

            GameObject rock = Primitive(
                "Floating Basalt",
                PrimitiveType.Sphere,
                new Vector3(
                    p.x,
                    lavaLevel + 0.12f,
                    p.y
                ),
                new Vector3(
                    size * 1.5f,
                    size * 0.25f,
                    size
                ),
                darkStone,
                false
            );

            rock.transform.rotation =
                Quaternion.Euler(
                    Range(0f, 20f),
                    Range(0f, 360f),
                    Range(0f, 20f)
                );
        }
    }

    private Vector2 FindLavaPosition()
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            Vector2 p = new Vector2(
                Range(-lavaSizeX * 0.48f, lavaSizeX * 0.48f),
                Range(-lavaSizeZ * 0.48f, lavaSizeZ * 0.48f)
            );

            if (!IsOnPlatform(p))
                return p;
        }

        return new Vector2(
            lavaSizeX * 0.45f,
            lavaSizeZ * 0.45f
        );
    }

    private bool IsOnPlatform(Vector2 point)
    {
        foreach (PlatformData platform in platforms)
        {
            if (InsidePolygon(point, platform.points))
                return true;
        }

        return false;
    }

    // =====================================================
    // TORCHES
    // =====================================================

    private void CreateTorches()
    {
        foreach (PlatformData platform in platforms)
        {
            Vector2 center = Vector2.zero;

            foreach (Vector2 p in platform.points)
                center += p;

            center /= platform.points.Length;

            CreateTorch(
                ScalePosition(center, platform.height)
            );
        }
    }

    private void CreateTorch(Vector3 position)
    {
        Block(
            "Torch Stand",
            position + Vector3.up * 0.8f,
            new Vector3(0.18f, 1.6f, 0.18f),
            metal
        );

        Primitive(
            "Torch Flame",
            PrimitiveType.Sphere,
            position + Vector3.up * 1.9f,
            new Vector3(0.35f, 0.65f, 0.35f),
            flameMaterial,
            false
        );

        GameObject lightObject =
            new GameObject("Torch Light");

        lightObject.transform.SetParent(dungeon, false);

        lightObject.transform.position =
            position + Vector3.up * 2f;

        Light light =
            lightObject.AddComponent<Light>();

        light.type = LightType.Point;
        light.color = new Color(1f, 0.38f, 0.06f);
        light.intensity = torchIntensity;
        light.range = 8f;
        light.shadows = LightShadows.None;
    }

    // =====================================================
    // LIGHTING
    // =====================================================

    private void SetupLighting()
    {
        RenderSettings.ambientMode =
            UnityEngine.Rendering.AmbientMode.Flat;

        RenderSettings.ambientLight =
            new Color(0.30f, 0.22f, 0.17f);

        Light[] lights =
            FindObjectsByType<Light>(
                FindObjectsSortMode.None
            );

        foreach (Light light in lights)
        {
            if (light.type == LightType.Directional)
            {
                light.color =
                    new Color(1f, 0.78f, 0.55f);

                light.intensity = 0.8f;
                light.shadows = LightShadows.Soft;
            }
        }
    }

    // =====================================================
    // PRIMITIVES
    // =====================================================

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

        Renderer renderer =
            obj.GetComponent<Renderer>();

        if (renderer != null)
            renderer.sharedMaterial = material;

        if (!collision)
        {
            Collider col =
                obj.GetComponent<Collider>();

            if (col != null)
            {
                col.enabled = false;
                Destroy(col);
            }
        }

        return obj;
    }

    // =====================================================
    // RANDOM
    // =====================================================

    private float Range(float min, float max)
    {
        return min +
            (float)random.NextDouble() * (max - min);
    }

    // =====================================================
    // UPDATE
    // =====================================================

    private void Update()
    {
        AnimateLava();
    }

    // =====================================================
    // CLEANUP
    // =====================================================

    private void OnDestroy()
    {
        // Destroy only generated meshes.
        foreach (Mesh mesh in generatedMeshes)
        {
            if (mesh != null)
                Destroy(mesh);
        }

        generatedMeshes.Clear();

        // Destroy only generated materials.
        foreach (Material material in generatedMaterials)
        {
            if (material != null)
                Destroy(material);
        }

        generatedMaterials.Clear();

        // Never destroy Unity primitive shared meshes.
        // Unity owns those built-in meshes.
    }
}
