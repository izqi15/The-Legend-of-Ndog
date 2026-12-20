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
    private bool practice, switchingPreview;
    public bool Replay { get; private set; }
    public NdogProgress Profile { get; private set; }
    public ChapterOne Stage { get; private set; }
    private static int requestedReplay;
    private static bool entering;
    public bool FirstCamp { get; private set; }
    public bool StartPrologue { get; private set; }
    private int selection = 1;
    private int journalPage;
    private IEnumerator Revisit(int bossLevel)
    {
        yield return dialogue.Play(KeeperLines.Boss(bossLevel,true),"CATATAN   /   "+ChapterOne.For(bossLevel).Name.ToUpperInvariant());
        lockUntil=Time.unscaledTime+.25f;
        if(hud && !travelling) RefreshZone();
    }
    private IgnisCare care;
    private int secondsShown=-1;
    public IgnisCare.Phase Opening { get; private set; }
    public bool WaitingForIgnis => FirstCamp && Opening!=IgnisCare.Phase.Ready;
    public bool Carrying => FirstCamp && Opening==IgnisCare.Phase.Carried;

    public void ReturnWithIgnis()
    {
        if (!StartPrologue || travelling) return;
        Reload(false);
    }
    public void Retry()
    {
        if (travelling) return;
        if (!Replay && Stage!=null && (Stage.Frozen || Stage.RuinsLayout)) { selection=Stage.Number; Reload(true); }
        else Reload(Replay);
    }
    private NdogSave saves;
    private CombatSystem combat;
    private DungeonInventory bag;
    private Transform hero;
    private CampGuide arven,elara;
    private KeeperDialogue dialogue;
    private bool InDialogue => dialogue && (dialogue.IsOpen || dialogue.ClosedFrame==Time.frameCount);
    private KeeperLines Topic(int id) => KeeperLines.Camp(id==6,Profile.completed,Opening);
    private IEnumerator Speak(int id)
    {
        var talk=Topic(id);
        yield return dialogue.Play(talk,"EMBER CAMP",id==5?arven:elara);
        lockUntil=Time.unscaledTime+.25f;
        if(!travelling && hud) RefreshZone();
    }
    private bool travelling, damagedSave;
    private int zone = -1;
    private float noticeUntil, lockUntil;
    private GameObject hud;
    private Text title, body, notice, primaryText, secondaryText;
    private Button primary, secondary;
    private Font font;
    private static readonly Color Gold = new Color(1f,.78f,.41f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRoute() { requestedReplay = 0; entering=false; }

    public bool Begin()
    {
        saves = new NdogSave();
#if UNITY_EDITOR
        string previewPath = UnityEditor.SessionState.GetString("Ndog.Preview.Directory", "");
        if (!string.IsNullOrEmpty(previewPath)) saves = new NdogSave(previewPath);
#endif
        int request = requestedReplay;
        requestedReplay = 0;
#if UNITY_EDITOR
        if(!string.IsNullOrEmpty(previewPath) && previewPath==UnityEditor.SessionState.GetString("Ndog.Ruins.Sample",""))
        {
            int stageIndex=UnityEditor.SessionState.GetInt("Ndog.Ruins.Request",0);
            if(stageIndex>=10 && stageIndex<=20) request=stageIndex;
            UnityEditor.SessionState.EraseInt("Ndog.Ruins.Request");
        }
        if(!string.IsNullOrEmpty(previewPath) && previewPath==UnityEditor.SessionState.GetString("Ndog.Frozen.Sample",""))
        {
            int first=UnityEditor.SessionState.GetInt("Ndog.Frozen.Request",0);
            if(first>=7 && first<=10) request=first;
            UnityEditor.SessionState.EraseInt("Ndog.Frozen.Request");
        }
#endif
        bool fromGate=entering;
        entering=false;
        if (!saves.Load(out NdogProgress p))
        {
            damagedSave = true;
            Debug.LogError("Both Camp save slots unreadable. Files kept at " + Application.persistentDataPath);
            return false;
        }
        bool preview=false;
#if UNITY_EDITOR
        preview=!string.IsNullOrEmpty(previewPath) &&
            previewPath==UnityEditor.SessionState.GetString("Ndog.SwitchPreview","") && p.completed==11;
#endif
        switchingPreview=preview;
        if (!p.PlayableHere && !preview)
        {
            damagedSave=true;
            Debug.LogWarning("[Ndog] This profile requires a later chapter. Save left untouched.");
            return false;
        }
        Profile = p;
        int level;
        if (!preview && p.completed>=5)
        {
            level=ChapterOne.FromCamp(p.completed,request,p.HasPendingLoot);
        }
        else level=ChapterOne.Resolve(preview ? ChapterOne.Last : p.completed,request);
#if UNITY_EDITOR
        practice=preview && UnityEditor.SessionState.GetBool("Ndog.SwitchPractice",false);
        if (practice) level=3;
#endif
        Opening = p.completed==0 ? IgnisCare.Current() : IgnisCare.Phase.Adventure;
        StartPrologue=fromGate && Opening==IgnisCare.Phase.BeforeEgg;
        FirstCamp=Opening!=IgnisCare.Phase.Adventure && !StartPrologue;
        InCamp=FirstCamp || level==0;
        Replay = !practice && !InCamp && level <= p.completed;
        if (!InCamp) Stage = ChapterOne.For(level);
        selection = Replay ? level : !preview && p.completed>=5 ? ChapterOne.CampLimit(p.completed) : 1;
        Time.timeScale = 1f;
        MobileInput.Reset();
        return true;
    }

    private void OnGUI()
    {
        if (damagedSave)
            GUI.Box(new Rect(12,12,Screen.width-24,100),
                "Profil tidak bisa dibuka di versi ini. File asli tetap disimpan.\n" + Application.persistentDataPath);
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
            dialogue=KeeperDialogue.For(gameObject);
            arven=CampGuide.Spawn(transform,hero,false);
            elara=CampGuide.Spawn(transform,hero,true);
            Transform attack = transform.Find("Mobile Controls Canvas/Safe Area/ATTACK Button");
            if (attack != null) attack.gameObject.SetActive(false);
            if (FirstCamp)
            {
                care=gameObject.AddComponent<IgnisCare>();
                care.Bind(player,Opening);
                if (Carrying) Tell("Gendong Ignis ke inkubator di timur.");
                else if (Opening!=IgnisCare.Phase.Resting) Tell("Ikuti jalan ke gerbang utara.");
                RefreshZone();
                return;
            }
            bool restored=saves.Recovered;
            if (!saves.Commit(Profile)) Tell("Gagal menyimpan. Save sebelumnya dipertahankan.");
            else if (Profile.HasPendingLoot) Tell("Ambil loot "+LootName+" di api unggun.");
            else Tell(restored ? "Save cadangan dipulihkan." : "Camp tersimpan.");
            RefreshZone();
        }
        else
        {
            title.gameObject.SetActive(false);
            body.gameObject.SetActive(false);
            var position = (RectTransform)primary.transform;
            position.anchorMin = position.anchorMax = new Vector2(.5f,0);
            position.anchoredPosition = new Vector2(0,79);
            title.text = Stage.Name+"   /   PRACTICE";
            body.text = "No rewards. Your Camp progress is protected.";
            primaryText.text = "Return to Camp  [C]";
            secondary.gameObject.SetActive(false);
        }
    }

    // The boss counts as a clear on death. Replacing the snapshot after
    // collecting the drop cannot grant its contents twice.
    internal bool AcceptChoice(NdogDragon id)
    {
        if (travelling || damagedSave || WaitingForIgnis || !combat || !combat.HasDragon(id)) return false;
        if (!InCamp) return true; // No checkpoint in combat or replay.
        var next=Profile.Copy();
        next.activeDragon=id;
        if (!saves.Commit(next)) { Tell("Pilihan gagal disimpan."); return false; }
        Profile=next;
        return true;
    }

    internal void DragonChanged()
    {
        if (InCamp) RefreshZone();
    }

    public bool SaveClear()
    {
        if (travelling || InCamp || combat == null || bag.IsOpen ||
            hero == null || hero.GetComponent<HealthSystem>().IsDead) return false;
        if (!GetComponent<DungeonPuzzleSystem>().GateUnlocked) return false;
        if (Replay) return true;
#if UNITY_EDITOR
        if (practice)
        {
            UnityEditor.SessionState.SetBool("Ndog.SwitchPractice",false);
            return true;
        }
#endif
        if (Stage.Number != Profile.completed + 1 && !(Stage.IsBoss && Stage.Number==Profile.completed))
            return false;
        var p = Profile.Copy();
        p.completed = Stage.Number;
        p.keeperLevel = combat.KeeperLevel;
        p.keeperXP = combat.KeeperExp;
        combat.WriteDragons(p);
        p.gold = bag.Gold;
        p.materials = bag.Materials;
        p.potions = bag.Potions;
        if (Stage.IsBoss) combat.SnapshotBossLoot(p);
        if (!saves.Commit(p)) return false;
        Profile = p;
        return true;
    }

    private string LootName => Profile!=null && Profile.HasPendingLoot
        ? ChapterOne.For(Profile.completed).Name : "boss";

    public bool TakeBossChest(int coins,int ore,int potions)
    {
        if(InCamp || Replay || travelling || !Stage.IsBoss || bag.IsOpen) return false;
        // Retry the checkpoint if writing at the moment of death failed.
        if((Profile.completed!=Stage.Number || !Profile.HasPendingLoot) && !SaveClear()) return false;
        var p=Profile.Copy();
        if(p.completed!=Stage.Number || coins!=p.pendingGold ||
           ore!=p.pendingMaterials || potions!=p.pendingPotions) return false;
        p.gold=bag.Gold;
        p.materials=bag.Materials;
        p.potions=bag.Potions;
        if(!p.ClaimBossLoot() || !saves.Commit(p)) return false;
        Profile=p;
        bag.ApplyBalance(p);
        bag.Offer(null);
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
        if(Stage.Malgrath && !Replay)
        {
            yield return null;
            var closing=KeeperLines.Boss(Stage.Number,true);
            if(!KeeperDialogue.Read(closing.Id))
            {
                yield return new WaitForSecondsRealtime(Stage.Malgrath ? .25f : 1.8f);
                yield return KeeperDialogue.For(gameObject).Play(closing,Stage.Name.ToUpperInvariant()+"   /   MENANG");
            }
        }
        if(Stage.Malgrath)
        {
            yield return null;
            yield return gameObject.AddComponent<AbyssEpilogue>().Play(hero);
            Reload(false);
            yield break;
        }
        yield return new WaitForSecondsRealtime(Stage.IsBoss && !Replay ? .55f : 1.8f);
        Reload(false);
    }

    private IEnumerator FinishAtCamp()
    {
        yield return null;
        var closing=KeeperLines.Boss(ChapterOne.FinalLast,true);
        if(!KeeperDialogue.Read(closing.Id))
            yield return KeeperDialogue.For(gameObject).Play(closing,"MALGRATH   /   MENANG");
        yield return gameObject.AddComponent<AbyssEpilogue>().Play(hero);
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
        if (InDialogue || hud == null || travelling || hero == null) return;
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
        if (FirstCamp && Opening==IgnisCare.Phase.Resting)
        {
            if (care.Finish())
            {
                Opening=IgnisCare.Phase.Ready;
                GetComponent<PrototypeSetup>().ReleaseIgnis();
                Tell("Ignis siap menemanimu!");
                RefreshZone();
            }
            else if (secondsShown!=care.Remaining) RefreshZone();
        }
        int here = Nearby();
        if (here != zone) RefreshZone();
        if (Carrying && zone==2 && ClickedNest()) { Act(false); return; }
        if (FirstCamp && Opening==IgnisCare.Phase.BeforeEgg && zone==4)
        {
            Vector3 gateOffset=hero.position-EmberCamp.Stations[4];
            if (Mathf.Abs(gateOffset.x)<1.45f && gateOffset.z>=-.35f)
            {
                Act(false);
                return;
            }
        }
        Keyboard k = Keyboard.current;
        if (k == null) return;
        if (k.fKey.wasPressedThisFrame && primary.gameObject.activeSelf) Act(false);
        else if (k.gKey.wasPressedThisFrame && secondary.gameObject.activeSelf) Act(true);
    }

    // Screen-space hit area over the raised platform. The HUD button works too.
    private bool ClickedNest()
    {
        Vector2 pixel;
        var touch=Touchscreen.current;
        var mouse=Mouse.current;
        if (touch!=null && touch.primaryTouch.press.wasPressedThisFrame)
            pixel=touch.primaryTouch.position.ReadValue();
        else if (mouse!=null && mouse.leftButton.wasPressedThisFrame)
            pixel=mouse.position.ReadValue();
        else return false;
        var cam=Camera.main;
        if (!cam) return false;
        Vector3 center=cam.WorldToScreenPoint(EmberCamp.Stations[2]+Vector3.up*1.05f);
        float radius=1.65f*Screen.height/(2f*cam.orthographicSize);
        return center.z>0 && Vector2.Distance(pixel,(Vector2)center)<=radius;
    }

    private int Nearby()
    {
        Vector3 position = hero.position;
        position.y = 0;
        // Keep the gate, nest and unclaimed loot accessible where circles overlap.
        if(arven && elara)
        {
            float nest=(position-EmberCamp.Stations[2]).sqrMagnitude;
            float gate=(position-EmberCamp.Stations[4]).sqrMagnitude;
            float fire=(position-EmberCamp.Stations[0]).sqrMagnitude;
            float a=(position-arven.transform.position).sqrMagnitude;
            float e=(position-elara.transform.position).sqrMagnitude;
            if(a<2.15f*2.15f && a<gate && (!Profile.HasPendingLoot || a<fire)) return 5;
            if(e<2.15f*2.15f && e<nest && (!Carrying || nest>2.6f*2.6f)) return 6;
        }
        for (int i=0; i<EmberCamp.Stations.Length; i++)
            if ((position-EmberCamp.Stations[i]).sqrMagnitude < 3.3f*3.3f) return i;
        return -1;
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
        if(zone==5 || zone==6)
        {
            if(care && Opening==IgnisCare.Phase.Resting) secondsShown=care.Remaining;
            bool seen=KeeperDialogue.Read(Topic(zone).Id);
            title.text=zone==5?"ARVEN    /    PENJELAJAH":"ELARA    /    PENELITI NAGA";
            body.text=zone==5?"Tanya tentang jalur dan musuh.":"Tanya tentang telur dan elemen naga.";
            primary.gameObject.SetActive(true);
            secondary.gameObject.SetActive(false);
            primaryText.text=seen?"[F] Bicara lagi":"[F] Bicara";
            ((RectTransform)primary.transform).anchoredPosition=new Vector2(0,-124);
            return;
        }
        if (FirstCamp)
        {
            bool canLeave=Opening==IgnisCare.Phase.BeforeEgg || Opening==IgnisCare.Phase.Ready;
            primary.gameObject.SetActive((zone==4 && canLeave) || (zone==2 && Carrying));
            secondary.gameObject.SetActive(false);
            ((RectTransform)primary.transform).anchoredPosition=new Vector2(0,-124);
            if (Carrying)
            {
                title.text="IGNIS   /   BARU MENETAS";
                body.text=zone==2 ? "Klik inkubator atau tekan F untuk meletakkan Ignis." :
                    "Bawa Ignis ke inkubator biru di timur Camp.";
                primaryText.text="[F] Letakkan Ignis";
                return;
            }
            if (Opening==IgnisCare.Phase.Resting)
            {
                secondsShown=care.Remaining;
                title.text="PERAWATAN IGNIS   /   "+(secondsShown/60).ToString("00")+":"+(secondsShown%60).ToString("00");
                body.text="Ignis sedang beristirahat. Kamu boleh menjelajahi Camp.";
                return;
            }
            if (Opening==IgnisCare.Phase.Ready)
            {
                title.text=zone==4 ? "CHAPTER 1   /   THE AWAKENING OF FIRE" : "IGNIS   /   SIAP";
                body.text=zone==4 ? "Mulai petualangan bersama Ignis." : "Pergi ke gerbang utara untuk memulai Chapter 1.";
                primaryText.text="[F] Mulai Chapter 1";
                return;
            }
            title.text = zone==4 ? "GERBANG UTARA" : zone==2 ? "INKUBATOR   /   KOSONG" :
                zone==1 ? "TEMPAT TEMPA" : zone==3 ? "TENDA PERBEKALAN" : "EMBER CAMP";
            body.text = zone==4 ? "Cari sisa pertempuran di dalam dungeon." :
                zone==2 ? "Belum ada telur di sini." :
                zone==1 ? "Belum ada bahan untuk ditempa." :
                zone==3 ? "Kantung emasmu masih kosong." : "Lewati api unggun menuju gerbang utara.";
            primaryText.text = "[F] Masuk Dungeon";
            return;
        }
        if (zone==0 && Profile.HasPendingLoot)
        {
            primary.gameObject.SetActive(true);
            secondary.gameObject.SetActive(false);
            ((RectTransform)primary.transform).anchoredPosition=new Vector2(0,-124);
            title.text="LOOT "+LootName.ToUpperInvariant();
            body.text=Profile.pendingGold+" Gold   /   "+Profile.pendingMaterials+" Material   /   "+
                Profile.pendingPotions+" Potion";
            primaryText.text="[F] Ambil Loot";
            return;
        }
        if(zone==0 && ChapterStory.Count(Profile.completed)>0)
        {
            int level=ChapterStory.Page(Profile.completed,journalPage);
            journalPage=level/5;
            bool many=ChapterStory.Count(Profile.completed)>1;
            primary.gameObject.SetActive(true);
            secondary.gameObject.SetActive(many);
            ((RectTransform)primary.transform).anchoredPosition=new Vector2(many?-122:0,-124);
            title.text="CATATAN   /   "+journalPage+"   /   "+ChapterOne.For(level).Name.ToUpperInvariant();
            body.text=ChapterStory.Clue(level)+"\n"+ChapterStory.Next(level);
            primaryText.text="[F] Baca dialog";
            secondaryText.text="[G] Ganti bab";
            return;
        }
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
            body.text = "Lv. " + combat.DragonLevel + "    " + combat.DragonExpLabel + "    " + next +
                "\nHP Maks " + dragon.IgnisMaxHP + "    Serangan " + dragon.FireballPower +
                "    "+dragon.SkillName+" " + dragon.BreathPower + " (" + dragon.BreathCooldown.ToString("0.0") + "s)";
        }
        else if (zone == 3)
        {
            title.text = "SUPPLY TENT";
            body.text = "Potion   /   Restores up to 30 HP to Keeper and active dragon.";
            primaryText.text = "[F] Buy Potion    15 G";
        }
        else if (zone == 4)
        {
            if(selection>Profile.completed)
            {
                title.text=selection>=16 ? "CHAPTER 4   /   THE FINAL ABYSS" : selection>=11 ? "CHAPTER 3   /   THE STORMBOUND RUINS" : "CHAPTER 2   /   THE FROZEN DEPTHS";
                body.text=Profile.HasPendingLoot ? "Ambil loot "+LootName+" di api unggun dahulu." :
                    "Lv. "+selection+"   /   "+ChapterOne.For(selection).Name+"\n"+ChapterStory.Goal(Profile.completed);
                primaryText.text="[F] Masuk";
                secondaryText.text="[G] Pilih level";
                return;
            }
            title.text = selection>=16 ? "CHAPTER 4   /   REPLAY" : selection>=11 ? "CHAPTER 3   /   REPLAY" : selection>=6 ? "CHAPTER 2   /   REPLAY" : "CHAPTER 1    /    REPLAY";
            body.text = "Lv. " + selection + "    " + ChapterOne.For(selection).Name +
                "\nMode latihan tanpa hadiah. Progres Camp tetap aman.";
            primaryText.text = "[F] Mainkan";
            secondaryText.text = "[G] Pilih level berikutnya";
        }
        else
        {
            title.text = Profile.completed>=20 ? "EMBER CAMP   /   TAMAT" : "EMBER CAMP   /   LEVEL "+(Profile.completed+1);
            body.text = Profile.HasPendingLoot ? "Ambil loot "+LootName+" di api unggun." :
                ChapterStory.Goal(Profile.completed)+"\nUtara: gerbang     Api unggun: catatan perjalanan";
        }
    }

    private void Act(bool alternate)
    {
        if (InDialogue || !isActiveAndEnabled || Time.timeScale<=0 || travelling || bag.IsOpen || Time.unscaledTime < lockUntil ||
            hero.GetComponent<HealthSystem>().IsDead) return;
        lockUntil = Time.unscaledTime + .28f;
        if (Replay) { Reload(false); return; }
        if (!InCamp || Nearby() != zone) return;
        if(zone==5 || zone==6)
        {
            if(!alternate) StartCoroutine(Speak(zone));
            return;
        }
        if (FirstCamp)
        {
            if (alternate) return;
            if (Carrying && zone==2)
            {
                care.Place();
                Opening=care.State;
                RefreshZone();
                return;
            }
            if (zone!=4) return;
            if (Opening==IgnisCare.Phase.Ready) IgnisCare.EnterChapter();
            else if (Opening==IgnisCare.Phase.BeforeEgg) entering=true;
            else return;
            Reload(false);
            return;
        }
        if (zone==0 && Profile.HasPendingLoot && !alternate)
        {
            var claim=Profile.Copy();
            if (!claim.ClaimBossLoot() || !saves.Commit(claim))
            {
                Tell("Gagal menyimpan. Loot belum diambil.");
                return;
            }
            Profile=claim;
            bag.ApplyBalance(claim);
            RefreshZone();
            if(claim.completed==ChapterOne.FinalLast)
            {
                // App closed after beating Malgrath. Finish in the Camp clearing.
                travelling=true;
                hud.SetActive(false);
                MobileInput.Reset();
                var controls=transform.Find("Mobile Controls Canvas");
                if(controls) controls.gameObject.SetActive(false);
                StartCoroutine(FinishAtCamp());
                return;
            }
            Tell("Loot "+ChapterOne.For(claim.completed).Name+" masuk inventaris.");
            return;
        }
        if(zone==0 && !Profile.HasPendingLoot && ChapterStory.Count(Profile.completed)>0)
        {
            if(alternate)
            {
                journalPage=journalPage%ChapterStory.Count(Profile.completed)+1;
                RefreshZone();
            }
            else StartCoroutine(Revisit(ChapterStory.Page(Profile.completed,journalPage)));
            return;
        }
        if (zone == 4)
        {
            if (alternate) { selection=selection%(switchingPreview ? 5 : ChapterOne.CampLimit(Profile.completed))+1; RefreshZone(); }
            else if (selection>Profile.completed && Profile.HasPendingLoot) Tell("Ambil loot di api unggun dulu.");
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
