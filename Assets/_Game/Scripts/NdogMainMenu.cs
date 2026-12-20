using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using System.Collections;

// Keep only the launch flag across dungeon reloads. Reset it even with domain reload off.
[DefaultExecutionOrder(-220)]
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public sealed class NdogMainMenu : MonoBehaviour
{
    private static bool entered;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => entered = false;

    public static bool SkipMenu
    {
        get
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(UnityEditor.SessionState.GetString("Ndog.Preview.Directory", "")))
                return true;
#endif
            return entered;
        }
    }

    const string Key = "Ndog.Menu.";
    public static float Sensitivity => Mathf.Clamp(PlayerPrefs.GetFloat(Key+"Stick",1),.5f,2f);
    public static bool LeftHand => PlayerPrefs.GetInt(Key+"Left",0)==1;
    public static float MusicVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(Key+"Music",.55f));
    public static float EffectVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(Key+"Effects",.75f));

    readonly Color gold = new Color32(255,198,112,255);
    readonly Color ink = new Color32(10,18,32,246);
    readonly Color light = new Color32(255,237,197,255);
    Font font;
    RectTransform safe, home, settings, exit, current;
    RawImage backdrop;
    AudioSource music, clicks;
    Text status, layout;
    Button play, back, cancel;
    System.Func<bool> launch;
    Rect previous;
    int width, height;
    bool busy, left;
    float stick;
    readonly RectTransform[] sparks = new RectTransform[32];

    public void Open(System.Func<bool> start)
    {
        launch = start;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var es = FindAnyObjectByType<EventSystem>();
        if (!es) es = new GameObject("Ndog EventSystem",typeof(EventSystem)).GetComponent<EventSystem>();
        var old = es.GetComponent<StandaloneInputModule>();
        if (old) old.enabled=false;
        if (!es.GetComponent<InputSystemUIInputModule>())
            es.gameObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        gameObject.AddComponent<GraphicRaycaster>();
        music = gameObject.AddComponent<AudioSource>();
        clicks = gameObject.AddComponent<AudioSource>();
        music.clip = Resources.Load<AudioClip>("NdogMenu/Ember");
        clicks.clip = Resources.Load<AudioClip>("NdogMenu/Chime");
        music.loop = true;
        music.volume = MusicVolume;
        clicks.volume = EffectVolume;
        if (music.clip) music.Play();
        left = LeftHand;
        stick = Sensitivity;

        backdrop = Picture(transform,"Sanctum",0,0,1280,720);
        safe = Box(transform,"Safe frame",0,0,1280,720);
        Fit();
        for (int i=0;i<sparks.Length;i++)
        {
            var spark = Paint(safe,0,0,2+i%3,2+i%3,new Color(1,.45f,.09f,.7f));
            sparks[i] = spark.rectTransform;
            sparks[i].localRotation = Quaternion.Euler(0,0,45);
        }
        home = Box(safe,"Main Menu",-341,0,490,650);
        Picture(home,"Logo",0,161,444,200);
        play = Action(home,"PLAY",0,-18,318,Begin,true);
        Action(home,"OPTIONS",0,-102,318,()=>Show(settings,back));
        Action(home,"EXIT",0,-186,318,()=>Show(exit,cancel));
        status = Label(home,"",0,-265,500,20,light);
        RefreshStatus();

        musicLevel=music.volume;
        BuildOptions();
        exit = Panel("Keluar dari game?",550,270);
        cancel = Action(exit,"BATAL",-122,-40,216,Home);
        Action(exit,"KELUAR",122,-40,216,Quit,true);
        Show(home,play);
        es.firstSelectedGameObject=play.gameObject;
    }

    // Pause shares the main menu's controls and preferences but owns only its own overlay.
    private PrototypeSetup owner;
    private CampJourney journey;
    private DungeonInventory bag;
    private DungeonPuzzleSystem puzzle;
    private HealthSystem keeper;
    private bool pauseMode, paused;
    private float previousSpeed;
    private Button shortcut;
    private Image shade;
    private Text warning;
    private readonly System.Collections.Generic.List<Behaviour> frozen =
        new System.Collections.Generic.List<Behaviour>();
    private readonly System.Collections.Generic.List<GameObject> hidden =
        new System.Collections.Generic.List<GameObject>();

    public void InstallPause(PrototypeSetup setup, HealthSystem playerHealth)
    {
        pauseMode=true;
        owner=setup;
        journey=owner.GetComponent<CampJourney>();
        bag=owner.GetComponent<DungeonInventory>();
        puzzle=owner.GetComponent<DungeonPuzzleSystem>();
        keeper=playerHealth;
        font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var canvas=gameObject.AddComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=501;
        gameObject.AddComponent<GraphicRaycaster>();
        clicks=gameObject.AddComponent<AudioSource>();
        clicks.playOnAwake=false;
        clicks.clip=Resources.Load<AudioClip>("NdogMenu/Chime");
        clicks.volume=EffectVolume;
        musicLevel=MusicVolume;
        stick=Sensitivity;
        left=LeftHand;

        var border=Paint(transform,0,0,56,48,gold);
        border.name="Pause";
        shortcut=border.gameObject.AddComponent<Button>();
        var face=Paint(border.transform,0,0,52,44,ink);
        face.raycastTarget=true;
        shortcut.targetGraphic=face;
        shortcut.navigation=new Navigation { mode=Navigation.Mode.None };
        Paint(border.transform,-6,0,5,20,gold);
        Paint(border.transform,6,0,5,20,gold);
        shortcut.onClick.AddListener(Pause);
        shortcut.gameObject.SetActive(false);

        shade=Paint(transform,0,0,1,1,new Color(.015f,.028f,.065f,.74f));
        shade.raycastTarget=true;
        shade.rectTransform.anchorMin=Vector2.zero;
        shade.rectTransform.anchorMax=Vector2.one;
        shade.rectTransform.sizeDelta=Vector2.zero;
        safe=Box(transform,"Pause frame",0,0,1280,720);
        home=Panel("PAUSED",506,484);
        string location=journey.InCamp ? "Ember Camp" :
            (journey.Replay ? "Replay " : "Level ")+journey.Stage.Number+"   /   "+journey.Stage.Name;
        Label(home,location,0,105,476,21,light);
        play=Action(home,"RESUME",0,30,366,Resume,true);
        Action(home,"OPTIONS",0,-57,366,()=>Show(settings,back));
        Action(home,"MAIN MENU",0,-144,366,()=>Show(exit,cancel));
        BuildOptions();
        exit=Panel("Kembali ke Main Menu?",650,328);
        string note=journey.FirstCamp ? "Kamu akan kembali ke Ember Camp saat memilih Play." : journey.InCamp ? "Progres di Camp sudah menggunakan Auto Save." :
            journey.Replay ? "Latihan akan berakhir. Save Camp tetap aman." :
            "EXP dan loot yang belum tersimpan akan hilang.\nPlay akan memuat Auto Save terakhir.";
#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(UnityEditor.SessionState.GetString("Ndog.Preview.Directory","")))
            note="Preview akan berakhir. Play di menu utama\nakan memakai save asli.";
#endif
        warning=Label(exit,note,0,15,610,20,light);
        cancel=Action(exit,"BATAL",-139,-87,240,Home,true);
        Action(exit,"MAIN MENU",139,-87,240,ReturnToTitle);
        Fit();
        safe.gameObject.SetActive(false);
        shade.gameObject.SetActive(false);
    }

    bool CanPause()
    {
        return owner && owner.isActiveAndEnabled && journey && journey.isActiveAndEnabled &&
            keeper && !keeper.IsDead && bag && bag.isActiveAndEnabled && !bag.IsOpen &&
            Time.timeScale>0 && (!puzzle || (!puzzle.LevelCompleted && !puzzle.Victory));
    }

    void TickPause()
    {
        if (busy) return;
        var k=Keyboard.current;
        bool key=k!=null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame);
        if (!paused)
        {
            bool available=CanPause();
            if (shortcut.gameObject.activeSelf!=available) shortcut.gameObject.SetActive(available);
            if (available && key) Pause();
            return;
        }
        if (!key) return;
        if (current==settings) Save();
        else if (current==exit) Home();
        else Resume();
    }

    void Freeze(Behaviour b)
    {
        if (!b || !b.isActiveAndEnabled) return;
        frozen.Add(b);
        b.enabled=false;
    }

    void Pause()
    {
        if (paused || busy || !CanPause()) return;
        paused=true;
        previousSpeed=Time.timeScale;
        Time.timeScale=0;
        Freeze(owner);
        Freeze(journey);
        Freeze(bag);
        Freeze(puzzle);
        Freeze(owner.GetComponent<CombatSystem>());
        Freeze(owner.GetComponent<DragonCompanion>());
        Freeze(owner.GetComponent<DungeonMinimap>());
        foreach (var enemy in FindObjectsByType<DungeonEnemy>())
            if (enemy.gameObject.scene==owner.gameObject.scene) Freeze(enemy);
        foreach (var canvas in owner.GetComponentsInChildren<Canvas>())
        {
            if (!canvas.gameObject.activeInHierarchy || canvas.gameObject==owner.gameObject) continue;
            hidden.Add(canvas.gameObject);
            canvas.gameObject.SetActive(false);
        }
        MobileInput.Reset();
        shortcut.gameObject.SetActive(false);
        shade.gameObject.SetActive(true);
        safe.gameObject.SetActive(true);
        Home();
        if (clicks.clip) clicks.Play();
    }

    void Resume()
    {
        if (!paused || busy) return;
        busy=true;
        StartCoroutine(ReleaseInput());
    }

    IEnumerator ReleaseInput()
    {
        // The submit/click that closed Pause must not also attack or interact.
        yield return null;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        safe.gameObject.SetActive(false);
        shade.gameObject.SetActive(false);
        RestoreWorld();
        busy=false;
    }

    void RestoreWorld()
    {
        if (!paused) return;
        paused=false;
        foreach (var obj in hidden) if (obj) obj.SetActive(true);
        hidden.Clear();
        foreach (var b in frozen) if (b) b.enabled=true;
        frozen.Clear();
        MobileInput.Reset();
        Time.timeScale=previousSpeed;
    }

    void ReturnToTitle()
    {
        var scene=gameObject.scene;
        if (scene.buildIndex<0)
        {
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(scene.path))
#endif
            {
                warning.text="Buka scene Prototype yang tersimpan\ndan aktifkan di Build Profiles.";
                return;
            }
        }
        busy=true;
        entered=false;
        MobileInput.Reset();
        Time.timeScale=1f;
#if UNITY_EDITOR
        UnityEditor.SessionState.EraseString("Ndog.Preview.Directory");
        if (scene.buildIndex<0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                scene.path,new UnityEngine.SceneManagement.LoadSceneParameters(
                    UnityEngine.SceneManagement.LoadSceneMode.Single));
            return;
        }
#endif
        UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex);
    }

    void OnDisable()
    {
        if (!pauseMode || !paused) return;
        if (busy && !entered && Time.timeScale>0) return;
        StopAllCoroutines();
        RestoreWorld();
        busy=false;
        if (safe) safe.gameObject.SetActive(false);
        if (shade) shade.gameObject.SetActive(false);
    }

    float musicLevel;
    void BuildOptions()
    {
        settings = Panel("OPTIONS",620,590);
        Range("Musik",148,0,100,musicLevel*100,v=>{ musicLevel=v/100; if (music) music.volume=musicLevel; });
        Range("Efek suara",62,0,100,clicks.volume*100,v=>clicks.volume=v/100);
        Range("Sensitivitas joystick",-24,50,200,stick*100,v=>stick=v/100);
        var swap = Action(settings,"Layout",0,-129,510,Toggle);
        layout = swap.GetComponentInChildren<Text>();
        layout.fontSize=20;
        UpdateLayoutLabel();
        back=Action(settings,"SIMPAN & KEMBALI",0,-223,374,Save,true);

    }

    void RefreshStatus()
    {
        var reader=new NdogSave();
        if (!reader.Load(out var profile))
        {
            status.text=reader.Message;
            play.interactable=false;
            return;
        }
        if (!profile.PlayableHere)
        {
            status.text="Profil ini memerlukan chapter berikutnya.";
            play.interactable=false;
            return;
        }
        if (profile.completed==0 && IgnisCare.Current()!=IgnisCare.Phase.Adventure)
        {
            var phase=IgnisCare.Current();
            status.text="Ember Camp   /   "+(phase==IgnisCare.Phase.Carried ? "Bawa Ignis" :
                phase==IgnisCare.Phase.Resting ? "Perawatan Ignis" :
                phase==IgnisCare.Phase.Ready ? "Ignis siap" : "Awal perjalanan");
            play.interactable=true;
            return;
        }
        int n = profile.completed>=6 ? 0 : ChapterOne.Resolve(profile.completed,0);
        status.text = n==0 ? "Ember Camp" : "Level "+n+"   /   "+ChapterOne.For(n).Name;
        if (profile.completed==5) status.text="Ember Camp   /   The Frozen Depths tersedia";
        if (profile.completed>=6 && profile.completed<ChapterOne.IceLast)
            status.text="Ember Camp   /   Level "+(profile.completed+1)+" tersedia";
        if(profile.completed>=10 && profile.completed<15)
            status.text="The Stormbound Ruins   /   Level "+(profile.completed+1)+" tersedia";
        if(profile.completed>=15 && profile.completed<20)
            status.text="The Final Abyss   /   Level "+(profile.completed+1)+" tersedia";
        if(profile.completed==20) status.text="Petualangan selesai   /   Ember Camp dan replay";
        if (profile.HasPendingLoot) status.text="Ember Camp   /   Loot "+ChapterOne.For(profile.completed).Name+" tersedia";
        if (reader.Recovered) status.text+="  (cadangan)";
        play.interactable=true;
    }

    void Begin()
    {
        if (busy) return;
        busy=true;
        status.text="Memuat...";
        StartCoroutine(Enter());
    }

    IEnumerator Enter()
    {
        // Let submit/touch finish before enabling combat or the intro's skip input.
        yield return new WaitForSecondsRealtime(.22f);
        EventSystem.current.SetSelectedGameObject(null);
        if (!launch())
        {
            busy=false;
            RefreshStatus();
            yield break;
        }
        entered=true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    void Show(RectTransform page, Button focus)
    {
        current=page;
        home.gameObject.SetActive(page==home);
        settings.gameObject.SetActive(page==settings);
        exit.gameObject.SetActive(page==exit);
        EventSystem.current.SetSelectedGameObject(null);
        if (focus.interactable) focus.Select();
    }
    void Home() => Show(home,play);
    void Toggle() { left=!left; UpdateLayoutLabel(); }
    void UpdateLayoutLabel() => layout.text = left ? "Joystick kanan   /   Aksi kiri" : "Joystick kiri   /   Aksi kanan";
    void Save()
    {
        PlayerPrefs.SetFloat(Key+"Music",musicLevel);
        PlayerPrefs.SetFloat(Key+"Effects",clicks.volume);
        PlayerPrefs.SetFloat(Key+"Stick",stick);
        PlayerPrefs.SetInt(Key+"Left",left?1:0);
        PlayerPrefs.Save();
        if (pauseMode && owner) owner.ApplyControlSettings();
        Home();
    }
    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }

    void Fit()
    {
        width=Screen.width; height=Screen.height; previous=Screen.safeArea;
        Rect a=previous;
        if (a.width<1 || a.height<1) a=new Rect(0,0,width,height);
        safe.anchoredPosition=a.center-new Vector2(width,height)*.5f;
        safe.localScale=Vector3.one*Mathf.Min(a.width/1280f,a.height/720f);
        if (pauseMode)
        {
            // Match CombatSystem.OnGUI: panel ends at x=276, HP center is y=66.
            float scale=Mathf.Max(.5f,height/720f);
            var r=(RectTransform)shortcut.transform;
            r.anchorMin=r.anchorMax=new Vector2(0f,1f);
            r.localScale=Vector3.one*scale;
            float halfW=r.rect.width*.5f*scale;
            float halfH=r.rect.height*.5f*scale;
            float x=Mathf.Max((276f+10f)*scale+halfW,a.xMin+halfW);
            float y=Mathf.Max(66f*scale,height-a.yMax+halfH);
            // On narrow screens leave space for the Camp banner and boss health.
            float bannerLeft=journey && journey.InCamp
                ? width*.5f-250f*height/720f : width*.31f;
            if (x+halfW+4f*scale>bannerLeft)
                y=Mathf.Max(y,161f*scale);
            r.anchoredPosition=new Vector2(Mathf.Min(x,a.xMax-halfW),
                -Mathf.Min(y,height-a.yMin-halfH));
            return;
        }
        backdrop.rectTransform.sizeDelta=new Vector2(1280,720)*Mathf.Max(width/1280f,height/720f);
    }

    void Update()
    {
        if (width!=Screen.width || height!=Screen.height || previous!=Screen.safeArea) Fit();
        if (pauseMode) { TickPause(); return; }
        float t=Time.unscaledTime;
        for(int i=0;i<sparks.Length;i++)
        {
            float u=Mathf.Repeat(t*(.055f+.009f*(i%5))+i*.618f,1);
            sparks[i].anchoredPosition=new Vector2(-590+(i*173)%1160+18*Mathf.Sin(t+i),-360+u*720);
            sparks[i].localScale=Vector3.one*Mathf.Sin(u*Mathf.PI);
        }
        if (busy) return;
        var k=Keyboard.current;
        if (k!=null && k.escapeKey.wasPressedThisFrame)
        {
            if (current==home) Show(exit,cancel);
            else if (current==settings) Save();
            else Home();
        }
    }

    RectTransform Box(Transform parent,string title,float x,float y,float w,float h)
    {
        var r=(RectTransform)new GameObject(title,typeof(RectTransform)).transform;
        r.SetParent(parent,false);
        r.sizeDelta=new Vector2(w,h);
        r.anchoredPosition=new Vector2(x,y);
        return r;
    }

    RawImage Picture(Transform p,string id,float x,float y,float w,float h)
    {
        var image=Box(p,id,x,y,w,h).gameObject.AddComponent<RawImage>();
        image.texture=Resources.Load<Texture2D>("NdogMenu/"+id);
        image.raycastTarget=false;
        if (!image.texture) image.color=id=="Sanctum"?ink:Color.clear;
        if (!image.texture && id=="Logo") Label(p,"THE LEGEND OF NDOG",x,y,w,32,gold);
        return image;
    }

    Image Paint(Transform p,float x,float y,float w,float h,Color color)
    {
        var img=Box(p,"Trim",x,y,w,h).gameObject.AddComponent<Image>();
        img.color=color;
        img.raycastTarget=false;
        return img;
    }

    Text Label(Transform p,string value,float x,float y,float w,int size,Color color)
    {
        var label=Box(p,"Label",x,y,w,54).gameObject.AddComponent<Text>();
        label.text=value;
        label.font=font;
        label.fontStyle=FontStyle.Bold;
        label.fontSize=size;
        label.alignment=TextAnchor.MiddleCenter;
        label.color=color;
        label.raycastTarget=false;
        return label;
    }

    RectTransform Panel(string title,float w,float h)
    {
        var r=Paint(safe,0,0,w,h,gold).rectTransform;
        r.name=title;
        Paint(r,0,0,w-4,h-4,ink);
        Label(r,title,0,h/2-55,w,34,gold);
        Paint(r,0,h/2-94,w-100,1,gold);
        return r;
    }

    Button Action(Transform p,string title,float x,float y,float w,UnityAction run,bool primary=false)
    {
        var rim=Paint(p,x,y,w,68,gold);
        rim.name=title;
        var r=rim.rectTransform;
        var face=Paint(r,0,0,w-4,64,Color.white);
        face.raycastTarget=true;
        var b=face.gameObject.AddComponent<Button>();
        b.targetGraphic=face;
        var c=b.colors;
        c.normalColor=primary?gold:ink;
        c.selectedColor=c.highlightedColor=primary?light:new Color32(73,49,39,255);
        c.pressedColor=new Color32(180,103,40,255);
        b.colors=c;
        Label(face.transform,title,0,0,w-38,24,primary?ink:light);
        foreach(int sign in new[]{-1,1})
            Paint(r,sign*(w/2-19),0,8,8,primary?ink:gold).rectTransform.localRotation=Quaternion.Euler(0,0,45);
        b.onClick.AddListener(()=>{
            if (busy) return;
            run();
            if (clicks && clicks.clip) clicks.Play();
        });
        return b;
    }

    void Range(string title,float y,int min,int max,float value,UnityAction<float> change)
    {
        var text=Label(settings,title,-58,y+10,390,21,light);
        text.alignment=TextAnchor.MiddleLeft;
        var readout=Label(settings,"",205,y+10,100,21,gold);
        var zone=Paint(settings,0,y-23,500,42,Color.clear);
        zone.raycastTarget=true;
        Paint(zone.transform,0,0,500,6,new Color32(99,86,74,255));
        var rail=Box(zone.transform,"Handle area",0,0,478,30);
        var handle=Paint(rail,0,0,22,0,gold);
        var slider=zone.gameObject.AddComponent<Slider>();
        slider.targetGraphic=handle;
        var colors=slider.colors;
        colors.highlightedColor=colors.selectedColor=new Color(.55f,1f,1f);
        slider.colors=colors;
        slider.handleRect=handle.rectTransform;
        slider.minValue=min; slider.maxValue=max;
        slider.wholeNumbers=true;
        slider.value=value;
        readout.text=slider.value+"%";
        slider.onValueChanged.AddListener(v=>{readout.text=v+"%";change(v);});
    }
}
