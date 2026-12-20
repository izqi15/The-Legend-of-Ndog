using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;

[DisallowMultipleComponent]
// Reset explicitly at SubsystemRegistration. Keep state across scene reloads.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public sealed class CampJourney : MonoBehaviour
{
    public bool InCamp { get; private set; }
    public bool Replay { get; private set; }
    public NdogProgress Profile { get; private set; }
    public ChapterOne Stage { get; private set; }
    private static int requestedReplay;
    private int selection = 1;
    public void Retry() { if (!travelling) Reload(Replay); }
    private NdogSave saves;
    private CombatSystem combat;
    private DungeonInventory bag;
    private Transform hero;
    private bool travelling, damagedSave;
    private int zone = -1;
    private float noticeUntil, lockUntil;
    private GameObject hud;
    private Text title, body, notice, primaryText, secondaryText;
    private Button primary, secondary;
    private Font font;
    private static readonly Color Gold = new Color(1f,.78f,.41f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRoute() { requestedReplay = 0; }

    public bool Begin()
    {
        saves = new NdogSave();
#if UNITY_EDITOR
        string previewPath = UnityEditor.SessionState.GetString("Ndog.Preview.Directory", "");
        if (!string.IsNullOrEmpty(previewPath)) saves = new NdogSave(previewPath);
#endif
        int request = requestedReplay;
        requestedReplay = 0;
        if (!saves.Load(out NdogProgress p))
        {
            damagedSave = true;
            Debug.LogError("Both Camp save slots unreadable. Files kept at " + Application.persistentDataPath);
            return false;
        }
        Profile = p;
        int level = ChapterOne.Resolve(p.completed, request);
        InCamp = level == 0;
        Replay = !InCamp && level <= p.completed;
        if (!InCamp) Stage = ChapterOne.For(level);
        selection = Replay ? level : 1;
        Time.timeScale = 1f;
        MobileInput.Reset();
        return true;
    }

    private void OnGUI()
    {
        if (damagedSave)
            GUI.Box(new Rect(12,12,Screen.width-24,100),
                "Cannot read Camp save. Original files preserved.\n" + Application.persistentDataPath);
    }

    public void Bind(Transform player, CombatSystem battle)
    {
        hero = player;
        combat = battle;
        bag = GetComponent<DungeonInventory>();
        if (!InCamp && !Replay) return;
        BuildUI();
        if (InCamp)
        {
            Transform attack = transform.Find("Mobile Controls Canvas/Safe Area/ATTACK Button");
            if (attack != null) attack.gameObject.SetActive(false);
            Tell(saves.Commit(Profile) ? "Camp saved" : "Save failed. Previous checkpoint retained.");
            RefreshZone();
        }
        else
        {
            title.gameObject.SetActive(false);
            body.gameObject.SetActive(false);
            var position = (RectTransform)primary.transform;
            position.anchorMin = position.anchorMax = new Vector2(.5f,0);
            position.anchoredPosition = new Vector2(0,79);
            title.text = "FIRE DUNGEON   /   PRACTICE";
            body.text = "No rewards. Your Camp progress is protected.";
            primaryText.text = "Return to Camp  [C]";
            secondary.gameObject.SetActive(false);
        }
    }

    // The boss counts as a clear on death. Replacing the snapshot after
    // collecting the drop cannot grant its contents twice.
    public bool SaveClear()
    {
        if (travelling || InCamp || combat == null || bag.IsOpen ||
            hero == null || hero.GetComponent<HealthSystem>().IsDead) return false;
        if (!GetComponent<DungeonPuzzleSystem>().GateUnlocked) return false;
        if (Replay) return true;
        if (Stage.Number != Profile.completed + 1 && !(Stage.IsBoss && Profile.fireCleared))
            return false;
        var p = Profile.Copy();
        p.completed = Stage.Number;
        p.keeperLevel = combat.KeeperLevel;
        p.keeperXP = combat.KeeperExp;
        p.ignisLevel = combat.IgnisLevel;
        p.ignisXP = combat.IgnisExp;
        p.gold = bag.Gold;
        p.materials = bag.Materials;
        p.potions = bag.Potions;
        if (!saves.Commit(p)) return false;
        Profile = p;
        return true;
    }

    public bool CrossGateway()
    {
        if (!SaveClear()) return false;
        travelling = true;
        if (hud != null) hud.SetActive(false);
        var controls = transform.Find("Mobile Controls Canvas");
        if (controls != null) controls.gameObject.SetActive(false);
        MobileInput.Reset();
        StartCoroutine(AfterExit());
        return true;
    }

    private IEnumerator AfterExit()
    {
        yield return new WaitForSecondsRealtime(Stage.IsBoss && !Replay ? 4.5f : 1.8f);
        Reload(false);
    }

    private void Reload(bool replay)
    {
        travelling = true;
        requestedReplay = replay ? selection : 0;
        Time.timeScale = 1f;
        MobileInput.Reset();
        Scene scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        if (scene.buildIndex < 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                scene.path, new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        SceneManager.LoadScene(scene.buildIndex);
    }

    private void Update()
    {
        if (hud == null || travelling || hero == null) return;
        bool visible = !bag.IsOpen && !hero.GetComponent<HealthSystem>().IsDead;
        if (hud.activeSelf != visible) hud.SetActive(visible);
        if (!visible) return;
        if (Time.unscaledTime >= noticeUntil) notice.text = "";
        if (Replay && Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
        {
            Act(false);
            return;
        }
        if (!InCamp) return;
        int here = Nearby();
        if (here != zone) RefreshZone();
        Keyboard k = Keyboard.current;
        if (k == null) return;
        if (k.fKey.wasPressedThisFrame && primary.gameObject.activeSelf) Act(false);
        else if (k.gKey.wasPressedThisFrame && secondary.gameObject.activeSelf) Act(true);
    }

    private int Nearby()
    {
        Vector3 position = hero.position;
        position.y = 0;
        for (int i=0; i<EmberCamp.Stations.Length; i++)
            if ((position-EmberCamp.Stations[i]).sqrMagnitude < 3.3f*3.3f) return i;
        return 0;
    }

    private void Tell(string value)
    {
        notice.text = value;
        noticeUntil = Time.unscaledTime + 2.8f;
    }

    private string Price(int tier)
    {
        if (tier >= 3) return "MAX";
        return (tier+1)*20+" G + "+(tier+1)*2+" Mat";
    }

    private void RefreshZone()
    {
        zone = Nearby();
        primary.gameObject.SetActive(zone == 1 || zone == 3 || zone == 4);
        secondary.gameObject.SetActive(zone == 1 || zone == 4);
        ((RectTransform)primary.transform).anchoredPosition = new Vector2(zone == 1 || zone == 4 ? -122 : 0, -124);
        if (zone == 1)
        {
            title.text = "FORGE    /    EQUIPMENT";
            body.text = "Blade +" + Profile.blade + "   (+5 ATK per tier)     Armor +" +
                Profile.armor + "   (+10 HP per tier)";
            primaryText.text = "[F] Blade   " + Price(Profile.blade);
            secondaryText.text = "[G] Armor   " + Price(Profile.armor);
        }
        else if (zone == 2)
        {
            var dragon = GetComponent<DragonCompanion>();
            string next = dragon.NextEvolution == 0 ? "Tahap akhir" : "Berikutnya Lv. " + dragon.NextEvolution;
            title.text = dragon.FormName + "    /    Evolusi " + dragon.EvolutionStage + " dari 3";
            body.text = "Lv. " + combat.IgnisLevel + "    " + combat.IgnisExpLabel + "    " + next +
                "\nHP Maks " + dragon.IgnisMaxHP + "    Fireball " + dragon.FireballPower +
                "    Fire Breath " + dragon.BreathPower + " (" + dragon.BreathCooldown.ToString("0.0") + "s)";
        }
        else if (zone == 3)
        {
            title.text = "SUPPLY TENT";
            body.text = "Potion   /   Restores up to 30 HP to Keeper and Ignis.";
            primaryText.text = "[F] Buy Potion    15 G";
        }
        else if (zone == 4)
        {
            title.text = "CHAPTER 1    /    REPLAY";
            body.text = "Lv. " + selection + "    " + ChapterOne.For(selection).Name +
                "\nMode latihan tanpa hadiah. Progres Camp tetap aman.";
            primaryText.text = "[F] Mainkan";
            secondaryText.text = "[G] Pilih level berikutnya";
        }
        else
        {
            title.text = "EMBER CAMP    /    SANCTUARY";
            body.text = "West   Forge        East   Ignis        South-west   Supplies\nNorth   Travel gate     •     Open inventory with I";
        }
    }

    private void Act(bool alternate)
    {
        if (travelling || bag.IsOpen || Time.unscaledTime < lockUntil ||
            hero.GetComponent<HealthSystem>().IsDead) return;
        lockUntil = Time.unscaledTime + .28f;
        if (Replay) { Reload(false); return; }
        if (!InCamp || Nearby() != zone) return;
        if (zone == 4)
        {
            if (alternate) { selection = selection % Profile.completed + 1; RefreshZone(); }
            else Reload(true);
            return;
        }
        var p = Profile.Copy();
        if (zone == 1)
        {
            int tier = alternate ? p.armor : p.blade;
            if (tier >= 3) { Tell("Maximum tier reached"); return; }
            p.gold -= (tier+1)*20;
            p.materials -= (tier+1)*2;
            if (alternate) p.armor++; else p.blade++;
        }
        else if (zone == 3) { p.gold -= 15; p.potions++; }
        else return;
        if (p.gold < 0 || p.materials < 0) { Tell("Not enough Gold or Material"); return; }
        if (!saves.Commit(p)) { Tell("Save failed. Nothing spent."); return; }
        Profile = p;
        combat.ApplyCampChange(p);
        RefreshZone();
        Tell(zone == 3 ? "Potion purchased  /  Saved" : "Equipment upgraded  /  Saved");
    }

    private RectTransform RectAt(Transform parent, string id, float x, float y, float w, float h)
    {
        var r = new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false);
        r.anchorMin = r.anchorMax = new Vector2(.5f,1);
        r.anchoredPosition = new Vector2(x,-y);
        r.sizeDelta = new Vector2(w,h);
        return r;
    }

    private Text Caption(Transform parent, float y, float w, float h, int size, Color tint)
    {
        Text t = RectAt(parent,"Caption",0,y,w,h).gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = tint;
        t.alignment = TextAnchor.MiddleCenter;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 12;
        t.resizeTextMaxSize = size;
        t.raycastTarget = false;
        return t;
    }

    private Button Choice(bool alt, out Text label)
    {
        var r = RectAt(hud.transform,alt ? "Armor" : "Action",alt ? 122 : 0,124,234,48);
        var bg = r.gameObject.AddComponent<Image>();
        bg.color = new Color(.55f,.20f,.065f,.98f);
        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        b.navigation = new Navigation {mode=Navigation.Mode.None};
        b.onClick.AddListener(()=>Act(alt));
        label = Caption(r,24,222,46,17,Color.white);
        return b;
    }

    private void BuildUI()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hud = new GameObject("Camp actions",typeof(RectTransform),typeof(Canvas),
            typeof(CanvasScaler),typeof(GraphicRaycaster));
        hud.transform.SetParent(transform,false);
        Canvas canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32;
        var scale = hud.GetComponent<CanvasScaler>();
        scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution = new Vector2(1280,720);
        scale.matchWidthOrHeight = 1;
        var header = RectAt(hud.transform,"Station",0,54,500,82).gameObject.AddComponent<Image>();
        header.gameObject.SetActive(InCamp);
        header.color = new Color(.055f,.038f,.083f,.93f);
        header.raycastTarget = false;
        title = Caption(hud.transform,34,470,31,19,Gold);
        body = Caption(hud.transform,68,486,44,15,Color.white);
        primary = Choice(false,out primaryText);
        secondary = Choice(true,out secondaryText);
        notice = Caption(hud.transform,173,495,38,18,Gold);
        notice.gameObject.AddComponent<Shadow>();
    }
}
