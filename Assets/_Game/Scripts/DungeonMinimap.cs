
using UnityEngine;

[DisallowMultipleComponent]
public class DungeonMinimap : MonoBehaviour
{
    [Header("Minimap Settings")]
    [SerializeField] private bool showMinimap = true;
    [SerializeField] private int textureResolution = 512;

    [Header("HUD Position")]
    [SerializeField] private float mapX = 16f;
    [SerializeField] private float mapY = 222f;
    [SerializeField] private float mapWidth = 220f;
    [SerializeField] private float mapHeight = 245f;

    [Header("Map Scale")]
    [SerializeField] private float dungeonScale = 2f;
    [SerializeField] private float mapPadding = 3f;

    [Header("Map Colors")]
    [SerializeField] private Color backgroundColor =
        new Color(0.85f, 0.22f, 0.035f, 1f);

    [SerializeField] private Color platformColor =
        new Color(0.48f, 0.40f, 0.32f, 1f);

    [SerializeField] private Color bridgeColor =
        new Color(0.76f, 0.59f, 0.35f, 1f);

    [SerializeField] private Color outlineColor =
        new Color(0.18f, 0.12f, 0.09f, 1f);

    [SerializeField] private Color playerColor =
        new Color(0.1f, 0.85f, 1f, 1f);

    private Transform player;
    private Transform dungeonRoot;

    private Texture2D mapTexture;
    private Texture2D playerDotTexture;

    private GUIStyle titleStyle;
    private GUIStyle northStyle;
    private GUIStyle footerStyle;

    private bool initialized;

    // Exact design boundaries from FireDungeonGenerator.
    // Platform coordinates are multiplied by 2.
    private const float MIN_X = -46f;
    private const float MAX_X = 38f;
    private const float MIN_Z = -56f;
    private const float MAX_Z = 34f;

    private float WorldWidth =>
        MAX_X - MIN_X + mapPadding * 2f;

    private float WorldHeight =>
        MAX_Z - MIN_Z + mapPadding * 2f;

    // =====================================================
    // PLATFORM LAYOUT
    // Keep synchronized with FireDungeonGenerator.
    // =====================================================

    private readonly Vector2[][] platformLayouts =
    {
        // Northern Entrance
        new Vector2[]
        {
            new Vector2(-4f,17f),
            new Vector2(4f,17f),
            new Vector2(5f,12f),
            new Vector2(3f,9f),
            new Vector2(-4f,9f),
            new Vector2(-6f,13f)
        },

        // Central Temple
        new Vector2[]
        {
            new Vector2(-7f,9f),
            new Vector2(7f,9f),
            new Vector2(8f,4f),
            new Vector2(6f,1f),
            new Vector2(7f,-5f),
            new Vector2(4f,-8f),
            new Vector2(-5f,-8f),
            new Vector2(-8f,-5f),
            new Vector2(-8f,4f)
        },

        // Eastern Chamber
        new Vector2[]
        {
            new Vector2(7f,2f),
            new Vector2(14f,3f),
            new Vector2(17f,0f),
            new Vector2(17f,-7f),
            new Vector2(13f,-10f),
            new Vector2(7f,-9f),
            new Vector2(6f,-5f)
        },

        // Eastern Upper Room
        new Vector2[]
        {
            new Vector2(12f,11f),
            new Vector2(18f,11f),
            new Vector2(19f,6f),
            new Vector2(17f,4f),
            new Vector2(12f,5f)
        },

        // Western Chamber
        new Vector2[]
        {
            new Vector2(-9f,3f),
            new Vector2(-16f,4f),
            new Vector2(-18f,1f),
            new Vector2(-17f,-5f),
            new Vector2(-13f,-7f),
            new Vector2(-8f,-5f)
        },

        // Western Lower Room
        new Vector2[]
        {
            new Vector2(-14f,-7f),
            new Vector2(-8f,-8f),
            new Vector2(-8f,-12f),
            new Vector2(-12f,-14f),
            new Vector2(-17f,-12f),
            new Vector2(-18f,-9f)
        },

        // Southern Chamber
        new Vector2[]
        {
            new Vector2(-4f,-12f),
            new Vector2(7f,-12f),
            new Vector2(10f,-16f),
            new Vector2(9f,-23f),
            new Vector2(5f,-26f),
            new Vector2(-3f,-25f),
            new Vector2(-6f,-21f)
        },

        // Southwestern Rocky Island
        new Vector2[]
        {
            new Vector2(-18f,-13f),
            new Vector2(-9f,-13f),
            new Vector2(-7f,-17f),
            new Vector2(-8f,-23f),
            new Vector2(-12f,-28f),
            new Vector2(-18f,-27f),
            new Vector2(-21f,-22f)
        },

        // Southeastern Platform
        new Vector2[]
        {
            new Vector2(9f,-15f),
            new Vector2(17f,-15f),
            new Vector2(19f,-19f),
            new Vector2(18f,-25f),
            new Vector2(14f,-28f),
            new Vector2(9f,-25f)
        },

        // Western Outer Platform
        new Vector2[]
        {
            new Vector2(-22f,-5f),
            new Vector2(-18f,-5f),
            new Vector2(-17f,-11f),
            new Vector2(-20f,-15f),
            new Vector2(-23f,-12f)
        }
    };

    // =====================================================
    // INITIALIZE
    // =====================================================

    public void Initialize(
        Transform playerTransform,
        Transform dungeonTransform)
    {
        if (playerTransform == null ||
            dungeonTransform == null)
        {
            Debug.LogError(
                "[DungeonMinimap] Missing player or dungeon reference."
            );

            return;
        }

        ReleaseTextures();

        player = playerTransform;
        dungeonRoot = dungeonTransform;

        CreateMapTexture();
        CreatePlayerTexture();

        initialized = true;

        Debug.Log(
            "[DungeonMinimap] Initialized. Dungeon scale: " +
            dungeonScale
        );
    }

    // =====================================================
    // COORDINATE CONVERSION
    // =====================================================

    private Vector2 DesignToWorld(Vector2 design)
    {
        return design * dungeonScale;
    }

    private Vector2 WorldToNormalized(Vector2 localPosition)
    {
        float nx =
            (localPosition.x - (MIN_X - mapPadding)) /
            WorldWidth;

        float nz =
            (localPosition.y - (MIN_Z - mapPadding)) /
            WorldHeight;

        return new Vector2(
            Mathf.Clamp01(nx),
            Mathf.Clamp01(nz)
        );
    }

    private Vector2 WorldToTexturePixel(Vector2 position)
    {
        Vector2 normalized =
            WorldToNormalized(position);

        return new Vector2(
            normalized.x * (mapTexture.width - 1),
            normalized.y * (mapTexture.height - 1)
        );
    }

    private Vector2 DesignToTexturePixel(Vector2 position)
    {
        return WorldToTexturePixel(
            DesignToWorld(position)
        );
    }

    // =====================================================
    // MAP TEXTURE
    // =====================================================

    private void CreateMapTexture()
    {
        int resolution = Mathf.Max(
            128,
            textureResolution
        );

        mapTexture = new Texture2D(
            resolution,
            resolution,
            TextureFormat.RGBA32,
            false
        );

        mapTexture.name = "Fire Dungeon Minimap";

        mapTexture.filterMode = FilterMode.Bilinear;
        mapTexture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels =
            new Color[resolution * resolution];

        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = backgroundColor;

        mapTexture.SetPixels(pixels);

        // Draw bridges.
        DrawBridge(
            new Vector2(0f, 5.5f),
            new Vector2(0f, 9.5f),
            1.4f
        );

        DrawBridge(
            new Vector2(5.5f, -3f),
            new Vector2(8.5f, -3f),
            1.4f
        );

        DrawBridge(
            new Vector2(-5.5f, -3f),
            new Vector2(-10f, -3f),
            1.4f
        );

        DrawBridge(
            new Vector2(2f, -7f),
            new Vector2(2f, -12.5f),
            1.4f
        );

        DrawBridge(
            new Vector2(-13f, -6f),
            new Vector2(-13f, -8f),
            1.4f
        );

        DrawBridge(
            new Vector2(8f, -18f),
            new Vector2(10f, -20f),
            1.4f
        );

        DrawBridge(
            new Vector2(-4f, -20f),
            new Vector2(-9f, -20f),
            1.4f
        );

        DrawBridge(
            new Vector2(6f, 7f),
            new Vector2(12f, 8f),
            1.4f
        );

        // Draw platforms after bridges.
        foreach (Vector2[] polygon in platformLayouts)
        {
            FillPolygon(
                polygon,
                platformColor
            );
        }

        mapTexture.Apply(false, false);
    }

    // =====================================================
    // POLYGON DRAWING
    // =====================================================

    private void FillPolygon(
        Vector2[] polygon,
        Color color)
    {
        Vector2[] points =
            new Vector2[polygon.Length];

        for (int i = 0; i < polygon.Length; i++)
        {
            points[i] =
                DesignToTexturePixel(polygon[i]);
        }

        int minX = mapTexture.width - 1;
        int maxX = 0;
        int minY = mapTexture.height - 1;
        int maxY = 0;

        foreach (Vector2 point in points)
        {
            minX = Mathf.Min(
                minX,
                Mathf.FloorToInt(point.x)
            );

            maxX = Mathf.Max(
                maxX,
                Mathf.CeilToInt(point.x)
            );

            minY = Mathf.Min(
                minY,
                Mathf.FloorToInt(point.y)
            );

            maxY = Mathf.Max(
                maxY,
                Mathf.CeilToInt(point.y)
            );
        }

        minX = Mathf.Clamp(minX, 0, mapTexture.width - 1);
        maxX = Mathf.Clamp(maxX, 0, mapTexture.width - 1);
        minY = Mathf.Clamp(minY, 0, mapTexture.height - 1);
        maxY = Mathf.Clamp(maxY, 0, mapTexture.height - 1);

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                if (PointInPolygon(
                    new Vector2(x + 0.5f, y + 0.5f),
                    points))
                {
                    mapTexture.SetPixel(
                        x,
                        y,
                        color
                    );
                }
            }
        }
    }

    private bool PointInPolygon(
        Vector2 point,
        Vector2[] polygon)
    {
        bool inside = false;

        for (
            int i = 0, j = polygon.Length - 1;
            i < polygon.Length;
            j = i++
        )
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[j];

            bool intersect =
                ((a.y > point.y) != (b.y > point.y)) &&
                (point.x <
                 (b.x - a.x) *
                 (point.y - a.y) /
                 (b.y - a.y) + a.x);

            if (intersect)
                inside = !inside;
        }

        return inside;
    }

    // =====================================================
    // BRIDGES
    // =====================================================

    private void DrawBridge(
        Vector2 start,
        Vector2 end,
        float width)
    {
        Vector2 a = DesignToTexturePixel(start);
        Vector2 b = DesignToTexturePixel(end);

        float pixelWidth =
            width * dungeonScale *
            mapTexture.width / WorldWidth;

        Vector2 direction = b - a;

        int steps = Mathf.Max(
            1,
            Mathf.CeilToInt(direction.magnitude * 2f)
        );

        int radius = Mathf.Max(
            1,
            Mathf.RoundToInt(pixelWidth * 0.5f)
        );

        for (int i = 0; i <= steps; i++)
        {
            Vector2 p = Vector2.Lerp(
                a,
                b,
                i / (float)steps
            );

            DrawCircle(
                Mathf.RoundToInt(p.x),
                Mathf.RoundToInt(p.y),
                radius,
                bridgeColor
            );
        }
    }

    private void DrawCircle(
        int centerX,
        int centerY,
        int radius,
        Color color)
    {
        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                if (x * x + y * y > radius * radius)
                    continue;

                int px = centerX + x;
                int py = centerY + y;

                if (px < 0 || py < 0 ||
                    px >= mapTexture.width ||
                    py >= mapTexture.height)
                    continue;

                mapTexture.SetPixel(px, py, color);
            }
        }
    }

    // =====================================================
    // PLAYER MARKER TEXTURE
    // =====================================================

    private void CreatePlayerTexture()
    {
        const int size = 64;

        playerDotTexture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        playerDotTexture.name = "Player Minimap Marker";

        playerDotTexture.filterMode =
            FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];

        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.clear;

        Vector2 center = new Vector2(32f, 32f);

        Vector2 arrowTip = new Vector2(32f, 59f);
        Vector2 arrowLeft = new Vector2(21f, 35f);
        Vector2 arrowRight = new Vector2(43f, 35f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y);

                float distance =
                    Vector2.Distance(p, center);

                Color pixel = Color.clear;

                if (distance <= 16f)
                    pixel = Color.white;

                if (distance <= 12f)
                    pixel = playerColor;

                if (PointInTriangle(
                    p,
                    arrowTip,
                    arrowLeft,
                    arrowRight))
                {
                    pixel = Color.white;
                }

                pixels[y * size + x] = pixel;
            }
        }

        playerDotTexture.SetPixels(pixels);
        playerDotTexture.Apply(false, false);
    }

    private bool PointInTriangle(
        Vector2 p,
        Vector2 a,
        Vector2 b,
        Vector2 c)
    {
        float d1 = Cross(p - a, b - a);
        float d2 = Cross(p - b, c - b);
        float d3 = Cross(p - c, a - c);

        bool negative =
            d1 < 0f || d2 < 0f || d3 < 0f;

        bool positive =
            d1 > 0f || d2 > 0f || d3 > 0f;

        return !(negative && positive);
    }

    private float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }

    // =====================================================
    // GET PLAYER POSITION
    // =====================================================

    private Vector2 GetPlayerMapPosition()
    {
        if (player == null || dungeonRoot == null)
            return new Vector2(0.5f, 0.5f);

        Vector3 localPosition =
            dungeonRoot.InverseTransformPoint(
                player.position
            );

        return WorldToNormalized(
            new Vector2(
                localPosition.x,
                localPosition.z
            )
        );
    }

    // =====================================================
    // GET PLAYER DIRECTION
    // =====================================================

    private float GetPlayerMapRotation()
    {
        if (player == null || dungeonRoot == null)
            return 0f;

        Vector3 localForward =
            dungeonRoot.InverseTransformDirection(
                player.forward
            );

        Vector2 direction = new Vector2(
            localForward.x,
            localForward.z
        );

        if (direction.sqrMagnitude < 0.001f)
            return 0f;

        // North-up map. Marker arrow points north by default.
        return Mathf.Atan2(
            direction.x,
            direction.y
        ) * Mathf.Rad2Deg;
    }

    // =====================================================
    // GUI STYLES
    // =====================================================

    private void CreateStyles()
    {
        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };

        titleStyle.normal.textColor =
            new Color(1f, 0.77f, 0.42f);

        northStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleRight
        };

        northStyle.normal.textColor = Color.white;

        footerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 10,
            alignment = TextAnchor.MiddleCenter
        };

        footerStyle.normal.textColor =
            new Color(1f, 0.85f, 0.65f);
    }

    // =====================================================
    // GUI
    // =====================================================

    private void OnGUI()
    {
        if (!showMinimap ||
            !initialized ||
            player == null ||
            dungeonRoot == null ||
            mapTexture == null ||
            playerDotTexture == null)
            return;

        if (titleStyle == null)
            CreateStyles();

        Matrix4x4 oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;

        float scale = Mathf.Max(
            0.5f,
            Screen.height / 720f
        );

        GUI.matrix = Matrix4x4.Scale(
            new Vector3(scale, scale, 1f)
        );

        float x = mapX;
        float y = mapY;

        Rect panelRect = new Rect(
            x,
            y,
            mapWidth,
            mapHeight
        );

        // Background panel
        GUI.color = new Color(
            0.035f,
            0.025f,
            0.018f,
            0.94f
        );

        GUI.DrawTexture(
            panelRect,
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;

        // Title
        GUI.Label(
            new Rect(
                x + 10f,
                y + 5f,
                mapWidth - 55f,
                22f
            ),
            "DUNGEON MAP",
            titleStyle
        );

        GUI.Label(
            new Rect(
                x + mapWidth - 45f,
                y + 5f,
                35f,
                22f
            ),
            "N ↑",
            northStyle
        );

        // Map display area.
        Rect mapRect = new Rect(
            x + 9f,
            y + 30f,
            mapWidth - 18f,
            mapHeight - 56f
        );

        // Lava background.
        GUI.color = backgroundColor;

        GUI.DrawTexture(
            mapRect,
            Texture2D.whiteTexture
        );

        // Dungeon layout.
        GUI.color = Color.white;

        GUI.DrawTexture(
            mapRect,
            mapTexture,
            ScaleMode.StretchToFill
        );

        // =============================================
        // PLAYER MARKER
        // =============================================

        Vector2 playerPosition =
            GetPlayerMapPosition();

        // Important:
        // Texture pixel coordinates use bottom-left origin.
        // GUI coordinates use top-left origin.
        float markerX =
            mapRect.x +
            playerPosition.x * mapRect.width;

        float markerY =
            mapRect.y +
            (1f - playerPosition.y) * mapRect.height;

        float markerSize = 23f;

        Rect markerRect = new Rect(
            markerX - markerSize * 0.5f,
            markerY - markerSize * 0.5f,
            markerSize,
            markerSize
        );

        // Rotate arrow using dungeon-local player direction.
        Matrix4x4 markerMatrix = GUI.matrix;

        GUIUtility.RotateAroundPivot(
            GetPlayerMapRotation(),
            markerRect.center
        );

        GUI.DrawTexture(
            markerRect,
            playerDotTexture
        );

        GUI.matrix = markerMatrix;

        // =============================================
        // FOOTER
        // =============================================

        GUI.Label(
            new Rect(
                x + 5f,
                y + mapHeight - 23f,
                mapWidth - 10f,
                18f
            ),
            "PLAYER POSITION",
            footerStyle
        );

        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
    }

    // =====================================================
    // CLEANUP
    // =====================================================

    private void ReleaseTextures()
    {
        if (mapTexture != null)
        {
            Destroy(mapTexture);
            mapTexture = null;
        }

        if (playerDotTexture != null)
        {
            Destroy(playerDotTexture);
            playerDotTexture = null;
        }
    }

    private void OnDestroy()
    {
        ReleaseTextures();

        initialized = false;

        player = null;
        dungeonRoot = null;
    }
}
