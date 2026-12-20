
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

[DisallowMultipleComponent]
public class MobileControlsUI : MonoBehaviour
{
    [Header("Display Settings")]
    public bool showInEditor = true;
    public bool showOnDesktop = false;

    [Header("UI Settings")]
    [Min(100f)]
    public float joystickSize = 220f;

    [Min(80f)]
    public float attackButtonSize = 150f;

    [Min(60f)]
    public float actionButtonSize = 105f;

    [Header("Layout Settings")]
    public Vector2 joystickPosition =
        new Vector2(175f, 175f);

    public float rightButtonMargin = 125f;

    [Header("Colors")]
    public Color goldColor =
        new Color(0.83f, 0.65f, 0.35f, 1f);

    public Color darkColor =
        new Color(0.12f, 0.08f, 0.05f, 0.82f);

    public Color textColor =
        new Color(1f, 0.9f, 0.72f, 1f);

    private Canvas canvas;
    private RectTransform controlsRoot;

    private EventSystem eventSystem;
    private bool ownsEventSystem;

    private Sprite circleSprite;
    private Texture2D circleTexture;
    private Font uiFont;

    private bool initialized;
    private bool uiCreated;

    private const float REFERENCE_WIDTH = 1920f;
    private const float REFERENCE_HEIGHT = 1080f;

    // =====================================================
    // INITIALIZATION
    // =====================================================

    public void Initialize()
    {
        if (initialized)
            return;

        bool shouldShow =
            Application.isMobilePlatform ||
            (Application.isEditor && showInEditor) ||
            (!Application.isEditor && showOnDesktop);

        if (!shouldShow)
        {
            initialized = true;
            return;
        }

        if (!ValidateConfiguration())
            return;

        MobileInput.Reset();

        initialized = true;

        CreateEventSystem();

        if (eventSystem == null)
        {
            Debug.LogError(
                "[MobileControlsUI] EventSystem initialization failed."
            );

            initialized = false;
            return;
        }

        LoadFont();

        circleSprite = CreateCircleSprite();

        if (circleSprite == null)
        {
            Debug.LogError(
                "[MobileControlsUI] Failed to create circle sprite."
            );

            initialized = false;
            return;
        }

        CreateCanvas();

        if (canvas == null || controlsRoot == null)
        {
            Debug.LogError(
                "[MobileControlsUI] Canvas initialization failed."
            );

            initialized = false;
            return;
        }

        CreateJoystick();
        CreateActionButtons();

        uiCreated = true;

        ApplySafeArea();

        Debug.Log(
            "[MobileControlsUI] Mobile controls initialized successfully."
        );
    }

    private bool ValidateConfiguration()
    {
        if (joystickSize < 100f ||
            attackButtonSize < 80f ||
            actionButtonSize < 60f)
        {
            Debug.LogError(
                "[MobileControlsUI] Invalid UI dimensions."
            );

            return false;
        }

        return true;
    }

    // =====================================================
    // EVENT SYSTEM
    // =====================================================

    private void CreateEventSystem()
    {
        eventSystem =
            FindAnyObjectByType<EventSystem>();

        // Create EventSystem only when the scene
        // does not already contain one.

        if (eventSystem == null)
        {
            GameObject obj =
                new GameObject("Mobile EventSystem");

            obj.transform.SetParent(transform, false);

            eventSystem =
                obj.AddComponent<EventSystem>();

            ownsEventSystem = true;
        }

        // Reuse an existing Input System module.
        InputSystemUIInputModule inputModule =
            eventSystem.GetComponent<
                InputSystemUIInputModule>();

        // Remove only the legacy module that conflicts
        // with the Input System UI module.

        StandaloneInputModule oldModule =
            eventSystem.GetComponent<
                StandaloneInputModule>();

        if (oldModule != null)
        {
            oldModule.enabled = false;

            Destroy(oldModule);
        }

        // Create the new Input System module if needed.
        if (inputModule == null)
        {
            inputModule =
                eventSystem.gameObject.AddComponent<
                    InputSystemUIInputModule>();

            inputModule.AssignDefaultActions();

            Debug.Log(
                "[MobileControlsUI] Input System UI module created."
            );
        }

        inputModule.enabled = true;
    }

    // =====================================================
    // FONT
    // =====================================================

    private void LoadFont()
    {
        uiFont = Resources.GetBuiltinResource<Font>(
            "LegacyRuntime.ttf"
        );

        if (uiFont == null)
        {
            uiFont = Resources.GetBuiltinResource<Font>(
                "Arial.ttf"
            );
        }

        if (uiFont == null)
        {
            Debug.LogWarning(
                "[MobileControlsUI] Built-in font not found."
            );
        }
    }

    // =====================================================
    // CANVAS
    // =====================================================

    private void CreateCanvas()
    {
        GameObject canvasObject =
            new GameObject(
                "Mobile Controls Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster)
            );

        canvasObject.transform.SetParent(
            transform,
            false
        );

        canvas =
            canvasObject.GetComponent<Canvas>();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        canvas.sortingOrder = 20;

        canvas.pixelPerfect = false;

        CanvasScaler scaler =
            canvasObject.GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(
                REFERENCE_WIDTH,
                REFERENCE_HEIGHT
            );

        scaler.screenMatchMode =
            CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        scaler.matchWidthOrHeight = 0.5f;

        scaler.referencePixelsPerUnit = 100f;

        GraphicRaycaster raycaster =
            canvasObject.GetComponent<GraphicRaycaster>();

        raycaster.ignoreReversedGraphics = true;

        // Safe Area Root
        GameObject rootObject =
            new GameObject(
                "Safe Area",
                typeof(RectTransform)
            );

        controlsRoot =
            rootObject.GetComponent<RectTransform>();

        controlsRoot.SetParent(
            canvasObject.transform,
            false
        );

        controlsRoot.anchorMin = Vector2.zero;
        controlsRoot.anchorMax = Vector2.one;

        controlsRoot.pivot =
            new Vector2(0.5f, 0.5f);

        controlsRoot.offsetMin = Vector2.zero;
        controlsRoot.offsetMax = Vector2.zero;
    }

    // =====================================================
    // SAFE AREA
    // =====================================================

    private void ApplySafeArea()
    {
        if (controlsRoot == null ||
            Screen.width <= 0 ||
            Screen.height <= 0)
            return;

        Rect safeArea = Screen.safeArea;

        controlsRoot.anchorMin = new Vector2(
            safeArea.xMin / Screen.width,
            safeArea.yMin / Screen.height
        );

        controlsRoot.anchorMax = new Vector2(
            safeArea.xMax / Screen.width,
            safeArea.yMax / Screen.height
        );

        controlsRoot.offsetMin = Vector2.zero;
        controlsRoot.offsetMax = Vector2.zero;
    }

    // =====================================================
    // VIRTUAL JOYSTICK
    // =====================================================

    private void CreateJoystick()
    {
        Image background = CreateCircle(
            "Joystick Background",
            controlsRoot,
            Vector2.zero,
            joystickPosition,
            joystickSize,
            goldColor
        );

        background.raycastTarget = true;

        // Inner background
        Image inner = CreateCircle(
            "Joystick Inner",
            background.rectTransform,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            joystickSize - 8f,
            darkColor
        );

        inner.raycastTarget = false;

        // Joystick handle
        Image handle = CreateCircle(
            "Joystick Handle",
            background.rectTransform,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            joystickSize * 0.43f,
            new Color(0.72f, 0.55f, 0.32f, 0.95f)
        );

        handle.raycastTarget = false;

        VirtualJoystick joystick =
            background.gameObject.AddComponent<
                VirtualJoystick>();

        joystick.background =
            background.rectTransform;

        joystick.handle =
            handle.rectTransform;

        Debug.Log(
            "[MobileControlsUI] Virtual joystick created."
        );
    }

    // =====================================================
    // ACTION BUTTONS
    // =====================================================

    private void CreateActionButtons()
    {
        Vector2 bottomRight =
            new Vector2(1f, 0f);

        // Attack
        CreateActionButton(
            "ATTACK",
            bottomRight,
            new Vector2(-rightButtonMargin, 155f),
            attackButtonSize,
            MobileActionButton.ActionType.Attack
        );

        // Jump
        CreateActionButton(
            "JUMP",
            bottomRight,
            new Vector2(-300f, 90f),
            actionButtonSize,
            MobileActionButton.ActionType.Jump
        );

        // Dodge
        CreateActionButton(
            "DODGE",
            bottomRight,
            new Vector2(-300f, 235f),
            actionButtonSize,
            MobileActionButton.ActionType.Dodge
        );

        // Ignis Skill
        CreateActionButton(
            "IGNIS",
            bottomRight,
            new Vector2(-rightButtonMargin, 340f),
            actionButtonSize + 20f,
            MobileActionButton.ActionType.DragonSkill
        );

        if (GetComponent<DragonCompanion>())
            CreateActionButton("GANTI",bottomRight,new Vector2(-300f,377f),
                actionButtonSize,MobileActionButton.ActionType.SwitchDragon);

    }

    // =====================================================
    // CREATE ACTION BUTTON
    // =====================================================

    private void CreateActionButton(
        string label,
        Vector2 anchor,
        Vector2 position,
        float size,
        MobileActionButton.ActionType action)
    {
        Color borderColor =
            action ==
            MobileActionButton.ActionType.DragonSkill
                ? new Color(1f, 0.45f, 0.05f)
                : goldColor;

        // Outer ring
        Image border = CreateCircle(
            label + " Button",
            controlsRoot,
            anchor,
            position,
            size,
            borderColor
        );

        border.raycastTarget = true;

        // Inner button
        Image inner = CreateCircle(
            label + " Background",
            border.rectTransform,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            size - 7f,
            darkColor
        );

        inner.raycastTarget = false;

        // Label
        GameObject textObject =
            new GameObject(
                "Label",
                typeof(RectTransform),
                typeof(Text)
            );

        RectTransform textRect =
            textObject.GetComponent<RectTransform>();

        textRect.SetParent(
            border.rectTransform,
            false
        );

        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;

        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text text =
            textObject.GetComponent<Text>();

        text.text = label=="ATTACK" ? "SERANG" : label=="JUMP" ? "LOMPAT" :
            label=="DODGE" ? "ELAK" : label;
        text.resizeTextForBestFit=true;
        text.resizeTextMinSize=11;
        text.resizeTextMaxSize=label=="ATTACK" ? 25 : 20;

        text.font = uiFont;

        text.fontSize =
            label == "ATTACK" ? 25 : 20;

        text.fontStyle = FontStyle.Bold;

        text.alignment =
            TextAnchor.MiddleCenter;

        text.color = textColor;

        text.raycastTarget = false;

        text.horizontalOverflow =
            HorizontalWrapMode.Overflow;

        text.verticalOverflow =
            VerticalWrapMode.Overflow;

        // Action handler
        MobileActionButton button =
            border.gameObject.AddComponent<
                MobileActionButton>();

        button.actionType = action;

        button.buttonImage = inner;

        button.normalColor = darkColor;

        button.pressedColor =
            new Color(1f, 0.5f, 0.1f, 0.95f);
    }

    // =====================================================
    // CIRCLE IMAGE
    // =====================================================

    private Image CreateCircle(
        string objectName,
        Transform parent,
        Vector2 anchor,
        Vector2 position,
        float size,
        Color color)
    {
        GameObject obj =
            new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(Image)
            );

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.SetParent(parent, false);

        rect.anchorMin = anchor;
        rect.anchorMax = anchor;

        rect.pivot =
            new Vector2(0.5f, 0.5f);

        rect.anchoredPosition = position;

        rect.sizeDelta =
            new Vector2(size, size);

        Image image =
            obj.GetComponent<Image>();

        image.sprite = circleSprite;

        image.color = color;

        image.type = Image.Type.Simple;

        image.preserveAspect = true;

        return image;
    }

    // =====================================================
    // CIRCLE SPRITE GENERATOR
    // =====================================================

    private Sprite CreateCircleSprite()
    {
        const int textureSize = 128;

        circleTexture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false
        );

        circleTexture.name =
            "Mobile Controls Circle Texture";

        circleTexture.filterMode =
            FilterMode.Bilinear;

        circleTexture.wrapMode =
            TextureWrapMode.Clamp;

        Color32[] pixels =
            new Color32[
                textureSize * textureSize
            ];

        Vector2 center =
            new Vector2(
                textureSize * 0.5f,
                textureSize * 0.5f
            );

        float radius =
            textureSize * 0.5f - 2f;

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float distance =
                    Vector2.Distance(
                        new Vector2(
                            x + 0.5f,
                            y + 0.5f
                        ),
                        center
                    );

                float alpha =
                    Mathf.Clamp01(
                        radius - distance + 0.5f
                    );

                pixels[
                    y * textureSize + x
                ] = new Color32(
                    255,
                    255,
                    255,
                    (byte)(alpha * 255f)
                );
            }
        }

        circleTexture.SetPixels32(pixels);

        circleTexture.Apply(
            false,
            true
        );

        circleSprite = Sprite.Create(
            circleTexture,
            new Rect(
                0,
                0,
                textureSize,
                textureSize
            ),
            new Vector2(0.5f, 0.5f),
            100f
        );

        circleSprite.name =
            "Mobile Controls Circle";

        return circleSprite;
    }

    // =====================================================
    // UPDATE
    // =====================================================

    private void Update()
    {
        if (!initialized || !uiCreated)
            return;

        ApplySafeArea();
    }

    // =====================================================
    // APPLICATION FOCUS
    // =====================================================

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            MobileInput.Reset();
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            MobileInput.Reset();
        }
    }

    // =====================================================
    // CLEANUP
    // =====================================================

    private void OnDestroy()
    {
        MobileInput.Reset();

        if (circleSprite != null)
        {
            Destroy(circleSprite);
            circleSprite = null;
        }

        if (circleTexture != null)
        {
            Destroy(circleTexture);
            circleTexture = null;
        }

        // Only destroy an EventSystem created
        // by this component.
        if (ownsEventSystem && eventSystem != null)
        {
            Destroy(eventSystem.gameObject);
        }

        canvas = null;
        controlsRoot = null;
        eventSystem = null;
    }
}
