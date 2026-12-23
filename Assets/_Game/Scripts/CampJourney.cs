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
    public bool ShowingResult => travelling && !InCamp;
    public bool ResumeFinale { get; private set; }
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
        if(Stage==null) return;
        selection=Stage.Number;
        Reload(true);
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
    private DragonSanctuary sanctuary;
    internal bool InSanctuary => sanctuary && sanctuary.IsOpen;
    internal bool AtSanctuary => InSanctuary && InCamp && !FirstCamp && !Replay &&
        !InForge && !travelling && !InDialogue && !bag.IsOpen && hero &&
        !hero.GetComponent<HealthSystem>().IsDead && Nearby()==2;
    internal bool Train(NdogDragon id,int expected,out string message)
    {
        message="Dekati inkubator di timur Ember Camp.";
        if(!AtSanctuary || !DragonTraining.Prepare(Profile,id,expected,out var next,out message))return false;
        if(!saves.Commit(next))
        {
            message="Gagal menyimpan. Material tetap utuh.";
            return false;
        }
        Profile=next;
        bag.ApplyBalance(next);
        GetComponent<DragonCompanion>().RefreshTraining(id);
        return true;
    }

    private EmberSmith smith;
    internal bool InForge => smith && smith.IsOpen;

    internal bool CommitGear(bool armor,int rank,out string message)
    {
        message="Kembali ke bengkel untuk mengubah perlengkapan.";
        if(!InForge || !InCamp || FirstCamp || Replay || travelling || InDialogue || bag.IsOpen ||
            !hero || hero.GetComponent<HealthSystem>().IsDead || Nearby()!=1) return false;
        if(!KeeperGear.Prepare(Profile,armor,rank,out var next,out message))return false;
        bool crafted=rank>KeeperGear.Owned(Profile,armor);
        if(!saves.Commit(next))
        {
            message="Gagal menyimpan. Saldo dan perlengkapan tetap utuh.";
            return false;
        }
        Profile=next;
        combat.ApplyCampChange(next);
        message=crafted?"Berhasil ditempa dan dipasang. Progres tersimpan.":"Perlengkapan terpasang. Progres tersimpan.";
        return true;
    }

    internal void LeftForge()=>LeftCampPanel();
    internal void LeftCampPanel()
    {
        lockUntil=Time.unscaledTime+.32f;
        if(hud && hero && !travelling) RefreshZone();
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
        if (!preview && p.completed>=1)
        {
            level=ChapterOne.FromCamp(p.completed,request,p.HasPendingLoot);
        }
        else level=ChapterOne.Resolve(preview ? ChapterOne.Last : p.completed,request);
#if UNITY_EDITOR
        practice=preview && UnityEditor.SessionState.GetBool("Ndog.SwitchPractice",false);
        if (practice) level=3;
#endif
        ResumeFinale=!preview && p.NeedsEnding;
        if(ResumeFinale) level=ChapterOne.FinalLast;
        Opening = p.completed==0 ? IgnisCare.Current() : IgnisCare.Phase.Adventure;
        StartPrologue=fromGate && Opening==IgnisCare.Phase.BeforeEgg;
        FirstCamp=Opening!=IgnisCare.Phase.Adventure && !StartPrologue;
        InCamp=FirstCamp || level==0;
        Replay = !ResumeFinale && !practice && !InCamp && level <= p.completed;
        if (!InCamp) Stage = ChapterOne.For(level);
        selection=Replay ? level : preview ? 1 : ChapterOne.CampLimit(p.completed);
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

    internal bool CanReadRelic => isActiveAndEnabled && Time.timeScale>0 && !travelling &&
        !InDialogue && !InForge && !InSanctuary && (!bag || !bag.IsOpen) && !ResumeFinale;

    public void Bind(Transform player, CombatSystem battle)
    {
        hero = player;
        combat = battle;
        bag = GetComponent<DungeonInventory>();
        if(!ResumeFinale && !GetComponent<NdogRelics>())
            gameObject.AddComponent<NdogRelics>().Place(this,player);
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
            if (!saves.Commit(Profile)) Tell("Gagal menyimpan. Progres sebelumnya dipertahankan.");
            else if (Profile.HasPendingLoot) Tell("Peti "+LootName+" di api unggun.");
            else Tell(restored ? "Progres dipulihkan dari cadangan." : "Camp tersimpan.");
            RefreshZone();
        }
        else
        {
            title.gameObject.SetActive(false);
            body.gameObject.SetActive(false);
            var position = (RectTransform)primary.transform;
            position.anchorMin = position.anchorMax = new Vector2(.5f,0);
            position.anchoredPosition = new Vector2(0,79);
            title.text = Stage.Name+"   /   LATIHAN";
            body.text = "Tanpa hadiah. Progres di Camp tetap aman.";
            primaryText.text = "Ke Camp  [C]";
            secondary.gameObject.SetActive(false);
        }
    }

    // The boss counts as a clear on death. Replacing the snapshot after
    // collecting the drop cannot grant its contents twice.
    internal bool AcceptChoice(NdogDragon id)
    {
        if (InForge || travelling || damagedSave || WaitingForIgnis || !combat || !combat.HasDragon(id)) return false;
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
        // A previous chest remains claimable after retry, defeat or replay.
        // Retire it only after the next first clear is committed successfully.
        if(Stage.Number>p.completed) p.ClearPending();
        p.completed = Stage.Number;
        if(Stage.Malgrath) p.endingState=1;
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

    public void ContinueFinale()
    {
        if(!ResumeFinale || travelling || !Stage.Malgrath) return;
        travelling=true;
        MobileInput.Reset();
        StartCoroutine(AfterExit());
    }

    private IEnumerator AfterExit()
    {
        yield return null;
        if(Stage.Malgrath)
        {
            if(!Replay)
            {
                var closing=KeeperLines.Boss(Stage.Number,true);
                if(!KeeperDialogue.Read(closing.Id))
                    yield return KeeperDialogue.For(gameObject).Play(closing,"MALGRATH   /   MENANG");
            }
            var epilogue=gameObject.AddComponent<AbyssEpilogue>();
            yield return epilogue.Play(hero);
            if(!Replay)
            {
                var done=Profile.Copy();
                done.endingState=2;
                var retry=gameObject.AddComponent<LevelExitMenu>();
                while(!saves.Commit(done))
                {
                    retry.ShowRetry();
                    yield return new WaitUntil(()=>retry.Chosen);
                }
                Profile=done;
            }
            Reload(false);
            yield break;
        }
        if(Replay || practice)
        {
            yield return new WaitForSecondsRealtime(.8f);
            Reload(false);
            yield break;
        }
        var menu=gameObject.AddComponent<LevelExitMenu>();
        menu.Show(Stage,Profile.HasPendingLoot);
        yield return new WaitUntil(()=>menu.Chosen);
        selection=Stage.Number+1;
        Reload(menu.Advance);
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
        if (InSanctuary || InForge || InDialogue || hud == null || travelling || hero == null) return;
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
            title.text="PETI "+LootName.ToUpperInvariant();
            body.text=Profile.pendingGold+" Gold   /   "+Profile.pendingMaterials+" Material   /   "+
                Profile.pendingPotions+" Potion";
            primaryText.text="[F] Ambil isi peti";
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
        primary.gameObject.SetActive(zone == 1 || zone == 2 || zone == 3 || zone == 4);
        secondary.gameObject.SetActive(zone == 1 || zone == 4);
        ((RectTransform)primary.transform).anchoredPosition = new Vector2(zone == 1 || zone == 4 ? -122 : 0, -124);
        if (zone == 1)
        {
            title.text="BENGKEL BARA";
            body.text="Terpasang    /    Pedang +"+KeeperGear.Worn(Profile,false)+
                "    Zirah +"+KeeperGear.Worn(Profile,true)+"    •    Pilih untuk melihat dan menempa";
            primaryText.text="[F] Pedang";
            secondaryText.text="[G] Zirah";
        }
        else if (zone == 2)
        {
            title.text="SUAKA NAGA    /    "+Profile.activeDragon.ToString().ToUpperInvariant();
            body.text="Lihat evolusi, latih naga, atau pilih pendamping.";
            primaryText.text="[F] Buka suaka";
        }
        else if (zone == 3)
        {
            title.text = "TENDA PERBEKALAN";
            body.text = "Potion   /   Memulihkan hingga 30 HP Keeper dan naga aktif.";
            primaryText.text = "[F] Beli Potion    15 G";
        }
        else if (zone == 4)
        {
            if(selection>Profile.completed)
            {
                var nextLevel=ChapterOne.For(selection);
                title.text=nextLevel.ChapterLabel;
                body.text="Lv. "+selection+"   /   "+nextLevel.Name+"\n"+
                    (Profile.HasPendingLoot ? "Peti di api unggun tersedia sampai level baru selesai." : ChapterStory.Goal(Profile.completed));
                primaryText.text="[F] Masuk";
                secondaryText.text="[G] Pilih level";
                return;
            }
            title.text = selection>=16 ? "CHAPTER 4   /   LATIHAN" : selection>=11 ? "CHAPTER 3   /   LATIHAN" : selection>=6 ? "CHAPTER 2   /   LATIHAN" : "CHAPTER 1    /    LATIHAN";
            body.text = "Lv. " + selection + "    " + ChapterOne.For(selection).Name +
                "\nMode latihan tanpa hadiah. Progres Camp tetap aman.";
            primaryText.text = "[F] Mainkan";
            secondaryText.text = "[G] Pilih level berikutnya";
        }
        else
        {
            title.text = Profile.completed>=20 ? "EMBER CAMP   /   TAMAT" : "EMBER CAMP   /   LEVEL "+(Profile.completed+1);
            body.text = Profile.HasPendingLoot ? "Peti "+LootName+" di api unggun." :
                ChapterStory.Goal(Profile.completed)+"\nBarat • Bengkel     Utara • Gerbang     Timur • Suaka Naga";
        }
    }

    private void Act(bool alternate)
    {
        if (InSanctuary || InForge || InDialogue || !isActiveAndEnabled || Time.timeScale<=0 || travelling || bag.IsOpen || Time.unscaledTime < lockUntil ||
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
                Tell("Gagal menyimpan. Isi peti belum diambil.");
                return;
            }
            Profile=claim;
            bag.ApplyBalance(claim);
            RefreshZone();
            Tell("Hadiah "+ChapterOne.For(claim.completed).Name+" masuk inventaris.");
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
            
            else Reload(true);
            return;
        }
        if(zone==2 && !alternate)
        {
            var ally=GetComponent<DragonCompanion>();
            if(!ally || !ally.CanVisitSanctuary){Tell("Tunggu sampai skill naga selesai.");return;}
            if(!sanctuary) sanctuary=gameObject.AddComponent<DragonSanctuary>();
            sanctuary.Open(this,ally);
            return;
        }
        if(zone==1)
        {
            if(!smith) smith=gameObject.AddComponent<EmberSmith>();
            smith.Show(this,combat,hero,alternate);
            return;
        }
        if(zone!=3) return;
        var p=Profile.Copy();
        p.gold-=15;
        p.potions++;
        if (p.gold < 0 || p.materials < 0) { Tell("Gold atau Material tidak cukup"); return; }
        if (!saves.Commit(p)) { Tell("Gagal menyimpan. Saldo tetap utuh."); return; }
        Profile = p;
        combat.ApplyCampChange(p);
        RefreshZone();
        Tell("Potion dibeli dan tersimpan");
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
