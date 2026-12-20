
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


    private GUIStyle titleStyle;
    private GUIStyle northStyle;
    private GUIStyle footerStyle;

    private bool initialized;

    private float MIN_X, MIN_Z, span;
    private float WorldWidth => span + mapPadding * 2f;
    private float WorldHeight => WorldWidth;
    private FireDungeonGenerator layout;
    private DungeonPuzzleSystem puzzle;
    private CombatSystem battle;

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

        layout = GetComponent<FireDungeonGenerator>();
        puzzle = GetComponent<DungeonPuzzleSystem>();
        battle = GetComponent<CombatSystem>();
        if(GetComponent<CampJourney>().Stage.Frozen)
        {
            platformColor=new Color(.32f,.59f,.76f);
            bridgeColor=new Color(.76f,.93f,1f);
        }
        if(GetComponent<CampJourney>().Stage.Storm)
        {
            platformColor=new Color(.47f,.39f,.62f);
            bridgeColor=new Color(.95f,.71f,.29f);
        }
        if(GetComponent<CampJourney>().Stage.Abyss)
        {
            platformColor=new Color(.43f,.33f,.52f);
            bridgeColor=new Color(1,.38f,.45f);
        }
        dungeonScale = 1;
        Vector2 min = Vector2.zero, max = Vector2.zero;
        for (int i=0; i<layout.SurfaceCount; i++)
            foreach (var v in layout.Outline(i)) { min = Vector2.Min(min,v); max = Vector2.Max(max,v); }
        span = Mathf.Max(max.x-min.x,max.y-min.y);
        MIN_X = (min.x + max.x - span)*.5f;
        MIN_Z = (min.y + max.y - span)*.5f;
        CreateMapTexture();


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

        for (int i=0; i<layout.SurfaceCount; i++)
            FillPolygon(layout.Outline(i), (i == 2 || i == 4) ? bridgeColor : platformColor);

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

    private void Mark(Rect map, Vector3 point, Color tint, float size)
    {
        Vector2 n = WorldToNormalized(new Vector2(point.x,point.z));
        GUI.color = tint;
        GUI.DrawTexture(new Rect(map.x+n.x*map.width-size/2, map.y+(1-n.y)*map.height-size/2,
            size,size),Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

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
            mapTexture == null)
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
        foreach (var foe in battle.Enemies)
            if (foe != null && !foe.Health.IsDead) Mark(mapRect,foe.transform.position,Color.red,7);
        foreach (var a in puzzle.Torches)
            if (!a.IsActivated) Mark(mapRect,a.transform.position,Color.yellow,8);
        var storm=GetComponent<StormboundRuins>();
        if(storm && storm.MarkTarget) Mark(mapRect,storm.Target,storm.Marker,10);
        var ice=GetComponent<FrozenDepths>();
        if(ice && ice.HasObjective) Mark(mapRect,ice.Objective,ice.Marker,10);
        Mark(mapRect,puzzle.ExitPosition,puzzle.GateUnlocked ? Color.green : Color.white,9);
        Vector3 at = player.position;
        Mark(mapRect,at,Color.black,12);
        Mark(mapRect,at,playerColor,9);
        Mark(mapRect,at+player.forward*(span*.045f),playerColor,4);
        GUI.Label(new Rect(x+5,y+mapHeight-23,mapWidth-10,18),
            storm ? "Merah  Musuh    Emas  Petir" : ice ? "Merah  Musuh    Biru  Es" : "Merah  Musuh    Kuning  Obor",footerStyle);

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


    }

    private void OnDestroy()
    {
        ReleaseTextures();

        initialized = false;

        player = null;
        dungeonRoot = null;
    }
}
