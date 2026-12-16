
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
    public float joystickSize = 220f;
    public float attackButtonSize = 150f;
    public float actionButtonSize = 105f;

    private Canvas canvas;
    private RectTransform controlsRoot;

    private Sprite circleSprite;
    private Texture2D circleTexture;
    private Font uiFont;

    private bool initialized;

    private Color goldColor =
        new Color(0.83f, 0.65f, 0.35f, 1f);

    private Color darkColor =
        new Color(0.12f, 0.08f, 0.05f, 0.82f);

    public void Initialize()
    {
        if (initialized)
            return;

        initialized = true;

        MobileInput.Reset();

        bool shouldShow =
            Application.isMobilePlatform ||
            (Application.isEditor && showInEditor) ||
            (!Application.isEditor && showOnDesktop);

        if (!shouldShow)
            return;

        CreateEventSystem();

        uiFont = Resources.GetBuiltinResource<Font>(
            "LegacyRuntime.ttf"
        );

        circleSprite = CreateCircleSprite();

        CreateCanvas();
        CreateJoystick();
        CreateActionButtons();
    }

    private void CreateEventSystem()
    {
        EventSystem eventSystem =
            FindFirstObjectByType<EventSystem>();

        if (eventSystem == null)
        {
            GameObject obj =
                new GameObject("Mobile EventSystem");

            obj.transform.SetParent(transform, false);

            eventSystem = obj.AddComponent<EventSystem>();
        }

        StandaloneInputModule oldModule =
            eventSystem.GetComponent<StandaloneInputModule>();

        if (oldModule != null)
        {
            oldModule.enabled = false;
            Destroy(oldModule);
        }

        InputSystemUIInputModule inputModule =
            eventSystem.GetComponent<
                InputSystemUIInputModule>();

        if (inputModule == null)
        {
            inputModule =
                eventSystem.gameObject.AddComponent<
                    InputSystemUIInputModule>();

            inputModule.AssignDefaultActions();
        }

        inputModule.enabled = true;
    }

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

        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.GetComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler =
            canvasObject.GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920f, 1080f);

        scaler.screenMatchMode =
            CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        scaler.matchWidthOrHeight = 0.5f;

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

        ApplySafeArea();
    }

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

    private void CreateJoystick()
    {
        Vector2 bottomLeft = Vector2.zero;

        Image background = CreateCircle(
            "Joystick Background",
            controlsRoot,
            bottomLeft,
            new Vector2(175f, 175f),
            joystickSize,
            goldColor
        );

        Image inner = CreateCircle(
            "Joystick Inner",
            background.rectTransform,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            joystickSize - 8f,
            darkColor
        );

        inner.raycastTarget = false;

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

        joystick.background = background.rectTransform;
        joystick.handle = handle.rectTransform;
    }

    private void CreateActionButtons()
    {
        Vector2 bottomRight = new Vector2(1f, 0f);

        CreateActionButton(
            "ATTACK",
            bottomRight,
            new Vector2(-125f, 155f),
            attackButtonSize,
            MobileActionButton.ActionType.Attack
        );

        CreateActionButton(
            "JUMP",
            bottomRight,
            new Vector2(-300f, 90f),
            actionButtonSize,
            MobileActionButton.ActionType.Jump
        );

        CreateActionButton(
            "DODGE",
            bottomRight,
            new Vector2(-300f, 235f),
            actionButtonSize,
            MobileActionButton.ActionType.Dodge
        );

        CreateActionButton(
            "IGNIS",
            bottomRight,
            new Vector2(-125f, 340f),
            actionButtonSize + 20f,
            MobileActionButton.ActionType.DragonSkill
        );

        CreateActionButton(
            "RUN",
            Vector2.zero,
            new Vector2(355f, 90f),
            95f,
            MobileActionButton.ActionType.Run
        );
    }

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

        Image border = CreateCircle(
            label + " Button",
            controlsRoot,
            anchor,
            position,
            size,
            borderColor
        );

        Image inner = CreateCircle(
            label + " Background",
            border.rectTransform,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            size - 7f,
            darkColor
        );

        inner.raycastTarget = false;

        GameObject textObject =
            new GameObject(
                "Label",
                typeof(RectTransform),
                typeof(Text)
            );

        RectTransform textRect =
            textObject.GetComponent<RectTransform>();

        textRect.SetParent(border.rectTransform, false);

        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text text = textObject.GetComponent<Text>();

        text.text = label;
        text.font = uiFont;
        text.fontSize = label == "ATTACK" ? 25 : 20;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;

        text.color =
            new Color(1f, 0.9f, 0.72f);

        text.raycastTarget = false;

        MobileActionButton button =
            border.gameObject.AddComponent<
                MobileActionButton>();

        button.actionType = action;
        button.buttonImage = inner;
        button.normalColor = darkColor;
    }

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
        rect.pivot = new Vector2(0.5f, 0.5f);

        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(size, size);

        Image image = obj.GetComponent<Image>();

        image.sprite = circleSprite;
        image.color = color;

        return image;
    }

    private Sprite CreateCircleSprite()
    {
        const int size = 128;

        circleTexture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        circleTexture.filterMode = FilterMode.Bilinear;
        circleTexture.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[size * size];

        Vector2 center =
            new Vector2(size * 0.5f, size * 0.5f);

        float radius = size * 0.5f - 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(
                    new Vector2(x + 0.5f, y + 0.5f),
                    center
                );

                float alpha = Mathf.Clamp01(
                    radius - distance + 0.5f
                );

                pixels[y * size + x] = new Color32(
                    255,
                    255,
                    255,
                    (byte)(alpha * 255f)
                );
            }
        }

        circleTexture.SetPixels32(pixels);
        circleTexture.Apply();

        return Sprite.Create(
            circleTexture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f
        );
    }

    private void Update()
    {
        ApplySafeArea();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            MobileInput.Reset();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            MobileInput.Reset();
    }

    private void OnDestroy()
    {
        MobileInput.Reset();

        if (canvas != null)
            Destroy(canvas.gameObject);

        Destroy(circleSprite);
        Destroy(circleTexture);
    }
}
