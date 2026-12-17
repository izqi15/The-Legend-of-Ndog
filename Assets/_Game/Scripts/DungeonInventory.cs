using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Events;

// Owned by this scene's CombatSystem. No shared state between dungeon attempts.
[DisallowMultipleComponent]
public sealed class DungeonInventory : MonoBehaviour
{
    public int Gold { get; private set; }
    public int Materials { get; private set; }
    public int Potions { get; private set; }
    public bool IsOpen => panel != null && panel.activeSelf;
    public bool PickRequested { get; private set; }

    private HealthSystem keeper;
    private DragonCompanion ignis;
    private DungeonPuzzleSystem puzzle;
    private GameObject hud, panel, pickup;
    private Text goldText, materialText, potionText, healthText, pickupText, quickText, toast;
    private Font font;
    private float toastUntil;
    private bool ended;
    private int lastUse = -1;
    private static readonly Color Amber = new Color(1f, .77f, .38f);
    private static readonly Color Ink = new Color(.065f, .045f, .055f, .98f);
    private static readonly Color Copper = new Color(.48f, .19f, .07f, .98f);
    private static readonly Color Row = new Color(.16f, .12f, .12f, .99f);

    public void Initialize(HealthSystem hero)
    {
        keeper = hero;
        if (hud != null) return;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hud = new GameObject("Dungeon Inventory", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        hud.transform.SetParent(transform, false);
        var canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280,720);
        scaler.matchWidthOrHeight = 1f;

        Transform root = hud.transform;
        Vector2 topRight = Vector2.one;
        ActionButton(root, "Inventory  [I]", topRight, -222, -249, 126, 48, Copper, Toggle);
        quickText = ActionButton(root, "Potion  0", topRight, -81, -249, 132, 48,
            new Color(.35f,.075f,.12f), Drink);
        pickupText = ActionButton(root, "Pick up", new Vector2(.5f,0), 0, 145, 340, 56,
            Copper, RequestPickup);
        pickup = pickupText.transform.parent.gameObject;
        pickup.SetActive(false);

        Vector2 center = new Vector2(.5f,.5f);
        panel = Box(root, "Keeper bag", center, 0, 0, 430, 364, Ink).gameObject;
        Transform card = panel.transform;
        Box(card, "Top edge", center, 0, 180, 430, 4, Amber);
        Label(card, "INVENTORY", -72, 144, 230, 38, 24, Amber, TextAnchor.MiddleLeft);
        ActionButton(card, "X", center, 177, 145, 46, 42, Row, Toggle);
        goldText = Entry(card, "GOLD", 91, Amber);
        materialText = Entry(card, "MATERIAL", 36, new Color(.53f,.84f,1f));
        potionText = Entry(card, "POTION", -19, new Color(1f,.46f,.49f));
        healthText = Label(card, "", 0, -70, 410, 36, 16, Color.white);
        ActionButton(card, "Use Potion  +30 HP  [H]", center, 0, -128, 382, 52, Copper, Drink);
        panel.SetActive(false);
        toast = Label(root, "", 0, 209, 400, 42, 18, Amber);
        toast.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1,-2);
        Refresh();
    }

    private void Start()
    {
        // PrototypeSetup creates mobile controls in Start before this new component starts.
        ignis = GetComponent<DragonCompanion>();
        puzzle = GetComponent<DungeonPuzzleSystem>();
        if (EventSystem.current == null && FindFirstObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("Inventory EventSystem", typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
        }
    }

    private bool Playing => !ended && keeper != null && !keeper.IsDead &&
        (puzzle == null || !puzzle.LevelCompleted);

    private void Update()
    {
        if (hud == null) return;
        if (!Playing) { hud.SetActive(false); return; }
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.iKey.wasPressedThisFrame || (IsOpen && kb.escapeKey.wasPressedThisFrame))
                Toggle();
            if (kb.hKey.wasPressedThisFrame) Drink();
        }
        if (Time.unscaledTime > toastUntil && toast.text.Length > 0) toast.text = "";
        if (IsOpen)
        {
            HealthSystem dragon = ignis != null ? ignis.DragonHealth : null;
            healthText.text = "Keeper  " + Stat(keeper) + "      Ignis  " + Stat(dragon);
        }
    }

    private static string Stat(HealthSystem hp)
    {
        if (hp == null) return "-";
        if (hp.IsDead) return "Resting";
        return Mathf.CeilToInt(hp.CurrentHealth) + "/" + Mathf.CeilToInt(hp.MaxHealth);
    }

    private void Toggle()
    {
        if (!Playing) return;
        panel.SetActive(!IsOpen);
        pickup.SetActive(false);
        PickRequested = false;
    }

    public void Offer(string contents)
    {
        bool show = Playing && !IsOpen && !string.IsNullOrEmpty(contents);
        if (pickup.activeSelf != show) pickup.SetActive(show);
        if (show) pickupText.text = "[F] Pick up   " + contents;
        else PickRequested = false;
    }

    private void RequestPickup()
    {
        if (Playing && !IsOpen && pickup.activeSelf) PickRequested = true;
    }

    public bool Store(int gold, int materials, int potions)
    {
        if (!Playing || IsOpen || gold < 0 || materials < 0 || potions < 0) return false;
        Gold += gold;
        Materials += materials;
        Potions += potions;
        Offer(null);
        Refresh();
        return true;
    }

    private void Drink()
    {
        if (!Playing || lastUse == Time.frameCount) return;
        lastUse = Time.frameCount;
        if (Potions == 0) { Tell("No Potions left"); return; }
        HealthSystem dragon = ignis != null && ignis.isActiveAndEnabled ? ignis.DragonHealth : null;
        float a = Restore(keeper);
        float b = Restore(dragon);
        if (a + b <= 0f) { Tell("No healing needed"); return; }
        Potions--;
        Refresh();
        Tell("Keeper +" + Mathf.CeilToInt(a) + " HP    Ignis +" + Mathf.CeilToInt(b) + " HP");
    }

    private static float Restore(HealthSystem hp)
    {
        if (hp == null || hp.IsDead || hp.CurrentHealth >= hp.MaxHealth) return 0f;
        float old = hp.CurrentHealth;
        hp.Heal(30f);
        return hp.CurrentHealth - old;
    }

    private void Tell(string message)
    {
        toast.text = message;
        toastUntil = Time.unscaledTime + 1.6f;
    }

    private void Refresh()
    {
        goldText.text = Gold.ToString();
        materialText.text = Materials.ToString();
        potionText.text = Potions.ToString();
        quickText.text = "Potion  " + Potions + "  [H]";
    }

    public void LoseAttempt()
    {
        ended = true;
        Gold = Materials = Potions = 0;
        PickRequested = false;
        panel.SetActive(false);
        hud.SetActive(false);
    }

    private RectTransform Node(Transform parent, string name, Vector2 anchor,
        float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = new Vector2(x,y);
        rect.sizeDelta = new Vector2(w,h);
        return rect;
    }

    private Image Box(Transform parent, string name, Vector2 anchor, float x, float y,
        float w, float h, Color color)
    {
        var image = Node(parent,name,anchor,x,y,w,h).gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private Text Label(Transform parent, string value, float x, float y, float w, float h,
        int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var t = Node(parent,"Label",new Vector2(.5f,.5f),x,y,w,h).gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.text = value;
        return t;
    }

    private Text ActionButton(Transform parent, string name, Vector2 anchor, float x, float y,
        float w, float h, Color color, UnityAction action)
    {
        Image bg = Box(parent,name,anchor,x,y,w,h,color);
        var btn = bg.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        btn.onClick.AddListener(action);
        return Label(bg.transform,name,0,0,w-6,h,16,Color.white);
    }

    private Text Entry(Transform parent, string title, float y, Color color)
    {
        var row = Box(parent,title,new Vector2(.5f,.5f),0,y,382,48,Row).transform;
        Box(row,"Accent",new Vector2(.5f,.5f),-189,0,4,48,color);
        Label(row,title,-52,0,230,42,16,color,TextAnchor.MiddleLeft);
        return Label(row,"0",123,0,92,42,20,Color.white,TextAnchor.MiddleRight);
    }
}
