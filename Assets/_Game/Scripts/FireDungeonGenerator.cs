
using UnityEngine;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class FireDungeonGenerator : MonoBehaviour
{
    private const float MAP_SCALE = 1f;

    [Header("Platform Settings")]
    [SerializeField] private float platformThickness = 3f;
    [SerializeField] private float stoneTileSize = 1.5f;
    [SerializeField] private bool generateStoneTiles = true;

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
    private ChapterOne stage;
    private GameObject seal;
    private CombatSystem battle;
    public int SurfaceCount => platforms.Count;
    public Vector2[] Outline(int i) => platforms[i].points;

    private void DefinePlatforms()
    {
        stage = GetComponent<CampJourney>().Stage;
        platforms.Clear();
        Room(stage.IsBoss ? ChapterOne.Arena : ChapterOne.FirstRoom, 0, stage.CenterZ, stage.HalfWidth);
        if (stage.IsBoss) return;
        var next = stage.NextRoom;
        Room(ChapterOne.SecondRoom, next.X, next.Z, stage.HalfWidth);
        Vector2 d = (new Vector2(next.X, next.Z) - new Vector2(0,6)).normalized;
        Vector2 side = new Vector2(-d.y, d.x) * stage.BridgeHalfWidth;
        Vector2 from = new Vector2(0,6) + d * 10;
        Vector2 to = new Vector2(next.X,next.Z) - d * 10;
        AddPlatform("Causeway", new[] {from-side, from+side, to+side, to-side}, 0);
        if(stage.Triple)
        {
            var room=stage.Spire;
            Room(ChapterOne.ThirdRoom,room.X,room.Z,10);
            Vector2 axis=Vector2.right*stage.Turn;
            Vector2 width=Vector2.up*2;
            Vector2 a=new Vector2(0,room.Z)+axis*10;
            Vector2 b=new Vector2(room.X,room.Z)-axis*10;
            AddPlatform("Lightning span",new[]{a-width,a+width,b+width,b-width},0);
        }
    }

    private void Room(string id, int x, int z, int r)
    {
        int cut = stage.Number == 3 ? 5 : stage.IsBoss ? 7 : 3;
        int k = r-cut;
        AddPlatform(id, new[] {
            new Vector2(x-k,z+r), new Vector2(x+k,z+r), new Vector2(x+r,z+k), new Vector2(x+r,z-k),
            new Vector2(x+k,z-r), new Vector2(x-k,z-r), new Vector2(x-r,z-k), new Vector2(x-r,z+k)
        }, 0);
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
            transform.Find(stage.RootName);

        if (existing != null)
        {
            Debug.LogWarning(
                "[FireDungeon] Old generated dungeon found. " +
                "Remove it before generating a new one."
            );

            return;
        }

        dungeon = new GameObject(
            stage.RootName
        ).transform;

        dungeon.SetParent(transform, false);
        dungeon.localScale = Vector3.one;

        lavaRoot = new GameObject(
            "Living Lava"
        ).transform;

        lavaRoot.SetParent(dungeon, false);

        CreateMaterials();
        if(stage.Frozen)
        {
            stone.color=new Color(.17f,.38f,.53f);
            darkStone.color=new Color(.13f,.28f,.43f);
            for(int i=0;i<stoneVariants.Length;i++)
                stoneVariants[i].color=Color.Lerp(new Color(.28f,.52f,.68f),new Color(.56f,.79f,.88f),i*.25f);
            if(stage.Number==9 || stage.Cryomor)
            {
                darkStone.color=new Color(.09f,.11f,.27f);
                for(int i=0;i<stoneVariants.Length;i++)
                    stoneVariants[i].color=Color.Lerp(new Color(.12f,.21f,.38f),new Color(.3f,.43f,.61f),i*.25f);
            }
            flameMaterial.color=Color.cyan;
            flameMaterial.SetColor("_EmissionColor",new Color(.2f,1.3f,1.8f));
        }
        else if(stage.Abyss)
        {
            stone.color=new Color(.12f,.08f,.15f);
            darkStone.color=new Color(.17f,.1f,.18f);
            metal.color=new Color(.46f,.15f,.21f);
            for(int i=0;i<stoneVariants.Length;i++)
                stoneVariants[i].color=Color.Lerp(new Color(.17f,.14f,.23f),new Color(.32f,.25f,.34f),i*.25f);
            flameMaterial.color=new Color(1,.12f,.32f);
            flameMaterial.SetColor("_EmissionColor",new Color(2,.08f,.43f));
        }
        else if(stage.RuinsLayout)
        {
            stone.color=new Color(.18f,.16f,.27f);
            darkStone.color=new Color(.26f,.21f,.36f);
            metal.color=new Color(.33f,.19f,.08f);
            for(int i=0;i<stoneVariants.Length;i++)
                stoneVariants[i].color=Color.Lerp(new Color(.255f,.23f,.35f), new Color(.38f,.365f,.47f),i*.25f);
            flameMaterial.color=new Color(1,.72f,.09f);
            flameMaterial.SetColor("_EmissionColor",new Color(2,1.16f,.12f));
        }
        else CreateLava();
        CreatePlatforms();
        CreateBridges();

        if(stage.Frozen)
        {
            SetupLighting();
            RenderSettings.ambientLight=new Color(.47f,.62f,.79f);
            foreach(var sun in FindObjectsByType<Light>())
                if(sun.type==LightType.Directional) sun.color=new Color(.75f,.91f,1f);
            gameObject.AddComponent<FrozenDepths>().Build(dungeon);
            return;
        }
        if(stage.RuinsLayout)
        {
            SetupLighting();
            RenderSettings.ambientLight=new Color(.48f,.43f,.63f);
            foreach(var sun in FindObjectsByType<Light>())
                if(sun.type==LightType.Directional) sun.color=new Color(.84f,.8f,1);
            if(stage.Abyss) RenderSettings.ambientLight=new Color(.42f,.33f,.49f);
            gameObject.AddComponent<StormboundRuins>().Build(dungeon,stage);
            return;
        }
        CreateLavaEmbers();
        CreateBasaltRocks();

        if (generateTorches)
            CreateTorches();

        SetupLighting();

        Debug.Log(
            "[FireDungeon] Generation complete. Chapter 1."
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
        CreatePlatformEdgeDetails(data);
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
    // The first wave seals the path to room two.
    private void CreateBridges()
    {
        if (stage.IsBoss) return;
        var mid = new Vector3(stage.NextRoom.X * .5f,0,(6+stage.NextRoom.Z)*.5f);
        var across = stage.Direction == 0 ? Vector3.right : Vector3.forward;
        seal = new GameObject("First wave portcullis");
        seal.transform.SetParent(dungeon,false);
        seal.transform.localPosition = mid;
        var collider = seal.AddComponent<BoxCollider>();
        float width = stage.BridgeHalfWidth * 2 + 1;
        collider.size = new Vector3(.55f, 5, .55f) + across * width;
        collider.center = Vector3.up * 2.5f;
        for (int i = -stage.BridgeHalfWidth * 2; i <= stage.BridgeHalfWidth * 2; i++)
        {
            var bar = Block("Ember seal", mid + across*(i*.5f) + Vector3.up*1.6f,
                new Vector3(.14f,3.2f,.14f), i%2 == 0 ? flameMaterial : metal,false);
            bar.transform.SetParent(seal.transform,true);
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
        foreach (var p in platforms)
        {
            if (p.name == "Causeway") continue;
            Vector2 center = Vector2.zero;
            foreach (var v in p.points) center += v;
            center /= p.points.Length;
            for (int i = 0; i < p.points.Length; i += 2)
            {
                Vector2 v = Vector2.Lerp(p.points[i],center,.09f);
                CreateTorch(ScalePosition(v,0));
            }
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
            FindObjectsByType<Light>();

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
        if (seal != null)
        {
            if (battle == null) battle = GetComponent<CombatSystem>();
            if (battle != null && battle.FirstRoomLeft == 0 && (!stage.HasEgg || battle.Remaining==0)) { Destroy(seal); seal = null; }
        }
        if(stage!=null && !stage.Frozen && !stage.RuinsLayout) AnimateLava();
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
