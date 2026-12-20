using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Video;

[DisallowMultipleComponent]
public sealed class KeeperPrologue : MonoBehaviour
{
    const string Seen = "Ndog.Story.Ignis.v1";
    const string PreviewDirectory = "Ndog.Preview.Directory";
    const string PreviewSeen = "Ndog.Prologue.SeenIn";
    private System.Action complete;
    private bool skip, closing, videoDone, failed;
    private Camera cam;
    private Transform actor, hip, hand, egg, scenery;
    private KeeperModel model;
    private Light warmth;
    private Vector3 oldPosition;
    private Quaternion oldRotation;
    private float oldSize,oldFov;
    private bool oldOrtho;
    private CameraClearFlags oldFlags;
    private Color oldBackground;
    private VideoPlayer movie;
    private AudioSource music, voice, pickup;
    private RenderTexture screen;
    private Image curtain;
    private Text caption;
    private GameObject bypass;
    private RawImage film;
    private RectTransform safe;
    private Font font;
    private int width,height;
    private Rect previous;
    private Material stone, ash, blue, steel, brass, red, fire, brown, cloth;
    private readonly List<Material> mats = new List<Material>();
    private readonly List<Transform> sparks = new List<Transform>();
    private float clock;
    private bool unfocused;

    private void MarkSeen()
    {
#if UNITY_EDITOR
        string path=UnityEditor.SessionState.GetString(PreviewDirectory,"");
        if (path.Length>0) { UnityEditor.SessionState.SetString(PreviewSeen,path); return; }
#endif
        PlayerPrefs.SetInt(Seen,1);
        PlayerPrefs.Save();
    }

    public void Begin(System.Action onEnd)
    {
        complete=onEnd;
        MobileInput.Reset();
        cam=Camera.main;
        if (!cam)
        {
            var go=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));
            go.tag="MainCamera";
            cam=go.GetComponent<Camera>();
        }
        oldPosition=cam.transform.position;
        oldRotation=cam.transform.rotation;
        oldSize=cam.orthographicSize;
        oldOrtho=cam.orthographic;
        oldFlags=cam.clearFlags;
        oldBackground=cam.backgroundColor;
        oldFov=cam.fieldOfView;
        cam.orthographic=false;
        cam.fieldOfView=53;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.011f,.024f,.045f);
        scenery=new GameObject("Ruined hall").transform;
        scenery.SetParent(transform,false);
        BuildHall();
        BuildOverlay();
        music=gameObject.AddComponent<AudioSource>();
        music.clip=Resources.Load<AudioClip>("NdogMenu/Ember");
        music.volume=.38f*NdogMainMenu.MusicVolume;
        music.loop=true;
        if (music.clip) music.Play();
        pickup=gameObject.AddComponent<AudioSource>();
        pickup.clip=Resources.Load<AudioClip>("NdogMenu/Chime");
        pickup.volume=.5f*NdogMainMenu.EffectVolume;
        StartCoroutine(Story());
    }

    private Transform torch, flame, core;
    private Light torchLight;
    private readonly List<Light> sleeping=new List<Light>();
    private UnityEngine.Rendering.AmbientMode oldMode;
    private Color oldAmbient;
    private float oldReflection;
    private bool oldFog, dark;
    private const float HallLength=22f;
    private const float FloorDiameterFraction=.20f;

    public static bool HasSeen
    {
        get
        {
#if UNITY_EDITOR
            string path=UnityEditor.SessionState.GetString(PreviewDirectory,"");
            if (path.Length>0) return UnityEditor.SessionState.GetString(PreviewSeen,"")==path;
#endif
            return PlayerPrefs.GetInt(Seen,0)!=0;
        }
    }

    public static void Sheathe(Transform torso)
    {
        if (!torso || torso.Find("Scabbard")) return;
        var strap=torso.Find("Belt").GetComponent<Renderer>().sharedMaterial;
        var gold=torso.Find("Clasp").GetComponent<Renderer>().sharedMaterial;
        var holder=new GameObject("Scabbard").transform;
        holder.SetParent(torso,false);
        holder.localPosition=new Vector3(0,.36f,-.35f);
        holder.localRotation=Quaternion.Euler(0,0,-38);
        void Segment(float y,float w,float h,Material material)
        {
            var piece=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var collider=piece.GetComponent<Collider>();
            collider.enabled=false;
            Object.Destroy(collider);
            piece.transform.SetParent(holder,false);
            piece.transform.localPosition=Vector3.up*y;
            piece.transform.localScale=new Vector3(w,h,.105f);
            piece.GetComponent<Renderer>().sharedMaterial=material;
        }
        Segment(-.09f,.155f,1.13f,strap);
        Segment(-.625f,.17f,.085f,gold);
        Segment(.31f,.17f,.045f,gold);
        Segment(.48f,.39f,.075f,gold);
        Segment(.66f,.092f,.31f,strap);
        Segment(.83f,.134f,.08f,gold);
    }

    private void Darken()
    {
        oldMode=RenderSettings.ambientMode;
        oldAmbient=RenderSettings.ambientLight;
        oldReflection=RenderSettings.reflectionIntensity;
        oldFog=RenderSettings.fog;
        foreach (var lamp in FindObjectsByType<Light>())
            if (lamp.isActiveAndEnabled && lamp.gameObject.scene==gameObject.scene)
            {
                sleeping.Add(lamp);
                lamp.enabled=false;
            }
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.025f,.037f,.059f);
        RenderSettings.reflectionIntensity=0;
        RenderSettings.fog=false;
        dark=true;
    }

    private void Relight()
    {
        if (!dark) return;
        foreach (var lamp in sleeping) if (lamp) lamp.enabled=true;
        sleeping.Clear();
        RenderSettings.ambientLight=oldAmbient;
        RenderSettings.ambientMode=oldMode;
        RenderSettings.reflectionIntensity=oldReflection;
        RenderSettings.fog=oldFog;
        dark=false;
    }

    private void Update()
    {
        if (closing) return;
        if (Screen.width!=width || Screen.height!=height || Screen.safeArea!=previous) Fit();
        var keys=Keyboard.current;
        if (cinematic && keys!=null && (keys.spaceKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame)) skip=true;
        clock+=Time.deltaTime;
        if (!scenery.gameObject.activeSelf) return;
        float f=Mathf.PerlinNoise(clock*7,1.8f)-.5f;
        float g=Mathf.PerlinNoise(.38f,clock*11)-.5f;
        torch.rotation=actor.rotation*Quaternion.Euler(10f+2*Mathf.Sin(clock*4),0,12f+2*Mathf.Cos(clock*3.6f));
        flame.localScale=new Vector3(.165f,.34f+f*.23f,.15f);
        flame.localRotation=Quaternion.Euler(8*g,0,-12f+27*f);
        core.localScale=new Vector3(.113f,.23f+g*.15f,.12f);
        torchLight.intensity=6.2f+1.7f*f+.86f*g;
        // Range is spherical. Account for hand height to keep the floor footprint stable.
        float radius=HallLength*FloorDiameterFraction*.5f;
        float h=torchLight.transform.position.y;
        torchLight.range=Mathf.Sqrt(radius*radius+h*h);
        for (int i=0;i<sparks.Count;i++)
        {
            float u=Mathf.Repeat(i*.618f+clock*(.92f+(i%3)*.16f),1);
            sparks[i].position=flame.position+new Vector3(.092f*Mathf.Sin(i*7+u*4),u*.69f,.078f*Mathf.Cos(i+u));
            sparks[i].localScale=Vector3.one*(.021f*Mathf.Sin(u*Mathf.PI));
        }
    }

    private void View(float blend)
    {
        Vector3 p=actor.position;
        Vector3 focus=Vector3.Lerp(p+new Vector3(0,.83f,1.15f),egg.position,blend);
        Vector3 eye=Vector3.Lerp(new Vector3(.28f*p.x+.32f,3.72f,p.z-3.46f),
            egg.position+new Vector3(1.02f,.28f,-1.86f),blend);
        cam.transform.position=eye;
        cam.transform.LookAt(focus);
    }

    private VirtualJoystick stick;
    private Sprite disc;
    private Texture2D circle;
    private bool cinematic;
    private float hintUntil;
    private const float EggTrigger=2.15f;

    private void MakeStick()
    {
        const int size=128;
        circle=new Texture2D(size,size,TextureFormat.RGBA32,false);
        circle.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[size*size];
        for (int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float radius=new Vector2(x-63.5f,y-63.5f).magnitude;
                pixels[y*size+x]=new Color32(255,255,255,(byte)(255*Mathf.Clamp01(63.5f-radius)));
            }
        circle.SetPixels32(pixels);
        circle.Apply(false,true);
        disc=Sprite.Create(circle,new Rect(0,0,size,size),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        var area=RectNode(safe,"Joystick",216,216,NdogMainMenu.LeftHand?465:-465,-194);
        Image DrawDisc(RectTransform rect,Color tint,bool hit)
        {
            var img=rect.gameObject.AddComponent<Image>();
            img.sprite=disc;
            img.color=tint;
            img.raycastTarget=hit;
            return img;
        }
        DrawDisc(area,new Color(.97f,.71f,.29f,.78f),true);
        DrawDisc(RectNode(area,"Inner",206,206),new Color(.07f,.044f,.025f,.9f),false);
        var knob=RectNode(area,"Knob",78,78);
        DrawDisc(knob,new Color(1,.77f,.4f,.88f),false);
        stick=area.gameObject.AddComponent<VirtualJoystick>();
        stick.background=area;
        stick.handle=knob;
        bypass.SetActive(false);
        caption.rectTransform.sizeDelta=new Vector2(660,90);
        caption.rectTransform.anchoredPosition=new Vector2(0,-279);
    }

    private Vector2 InputDirection()
    {
        Vector2 direction=Vector2.zero;
        var k=Keyboard.current;
        if (k!=null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) direction.y++;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) direction.y--;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) direction.x--;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) direction.x++;
        }
        if(direction.sqrMagnitude>0) return direction.normalized;
        Vector2 stick=MobileInput.Move;
        return stick.normalized*VirtualJoystick.Speed(stick.magnitude,NdogMainMenu.Sensitivity,1f,1.55f);
    }

    static float GroundDistance(Vector3 a,Vector3 b)
    {
        a.y=b.y=0;
        return (a-b).magnitude;
    }

    private void Pick(Transform scrap,string text)
    {
        if (!scrap.gameObject.activeSelf || GroundDistance(scrap.position,actor.position)>.94f) return;
        scrap.gameObject.SetActive(false);
        if (pickup.clip) pickup.Play();
        caption.text=text;
        hintUntil=clock+1.65f;
    }

    private IEnumerator Explore()
    {
        float idle=0;
        caption.text="WASD / Joystick     •     Telusuri lorong";
        hintUntil=clock+4;
        while(true)
        {
            Vector2 input=InputDirection();
            Vector3 step=new Vector3(input.x,0,input.y);
            float dt=Mathf.Min(Time.deltaTime,.08f);
            Vector3 start=actor.position;
            Vector3 next=start+step*(2.85f*dt);
            // Freely reversible movement in the clear aisle between pillars.
            next.x=Mathf.Clamp(next.x,-1.06f,1.06f);
            next.z=Mathf.Clamp(next.z,0f,HallLength-1.36f);
            actor.position=next;
            if (step.sqrMagnitude>.001f)
                actor.rotation=Quaternion.RotateTowards(actor.rotation,Quaternion.LookRotation(step),dt*580f);
            model.Pose(dt>0?(next-start).magnitude/dt:0f,false,true);
            View(0);
            Pick(shard,"Serpihan besi ditemukan");
            Pick(buckle,"Gesper tua ditemukan");
            if (clock>=hintUntil) caption.text="";
            idle=step.sqrMagnitude>.001f?0:idle+dt;
            if (idle>5f && clock>=hintUntil)
                caption.text="WASD / Joystick     •     Cari sumber cahaya";
            float distance=GroundDistance(next,egg.position);
            float reveal=Mathf.SmoothStep(0,1,Mathf.InverseLerp(6.3f,2.6f,distance));
            egg.gameObject.SetActive(distance<6.3f);
            warmth.enabled=distance<6.3f;
            warmth.intensity=1.6f*reveal;
            red.SetColor("_EmissionColor",new Color(.68f,.099f,.036f)*(.4f*reveal));
            if (distance<=EggTrigger) break;
            yield return null;
        }
        cinematic=true;
        stick.gameObject.SetActive(false);
        MobileInput.Reset();
        caption.text="";
        bypass.SetActive(true);
        var look=egg.position-actor.position;
        look.y=0;
        actor.rotation=Quaternion.LookRotation(look);
    }

    private IEnumerator Story()
    {
        View(0);
        caption.text="PROLOG     /     SISA PERTEMPURAN";
        yield return Fade(1,0,.85f);
        yield return Explore();
        float initial=music.volume;
        for(float t=0;t<2.05f && !skip;t+=Time.deltaTime)
        {
            model.Pose(0,false,true);
            float f=Mathf.SmoothStep(0,1,t/2.05f);
            View(f);
            warmth.intensity=1.6f+1.5f*f;
            curtain.color=new Color(0,0,0,Mathf.InverseLerp(1.53f,2.05f,t));
            music.volume=initial*(1-f);
            yield return null;
        }
        music.Stop();
        curtain.color=Color.black;
        scenery.gameObject.SetActive(false);
        if (!skip) yield return PlayMovie();
        bypass.SetActive(false);
        film.enabled=false;
        curtain.color=Color.black;
        if (movie) movie.Stop();
        if (!skip)
        {
            caption.text=failed ? "Telur menetas. Keeper membawa Ignis ke Ember Camp." :
                "EMBER CAMP     /     Bawa Ignis ke inkubator";

            for(float t=0;t<1.65f && !skip;t+=Time.unscaledDeltaTime) yield return null;
        }
        // Do not pass the last tap through to the Camp.
        closing=true;
        yield return null;
        Restore();
        IgnisCare.Found();
        MarkSeen();
        MobileInput.Reset();
        complete();
        Destroy(gameObject);
    }

    private IEnumerator Fade(float from,float to,float duration)
    {
        for(float t=0;t<duration && !skip;t+=Time.unscaledDeltaTime)
        {
            curtain.color=new Color(0,0,0,Mathf.Lerp(from,to,t/duration));
            yield return null;
        }
        curtain.color=new Color(0,0,0,to);
    }

    private void Finished(VideoPlayer source) { videoDone=true; }
    private void Error(VideoPlayer source,string reason)
    {
        failed=true;
        Debug.LogWarning("[Prologue] "+reason+" — melanjutkan ke Camp.");
    }

    private void OnApplicationPause(bool pause) { unfocused=pause; }

    private IEnumerator PlayMovie()
    {
        caption.text="Memuat kisah Ignis...";
        var clip=Resources.Load<VideoClip>("NdogPrologue/Ignis");
        if (!clip) { Error(null,"Resources/NdogPrologue/Ignis.mp4 tidak ditemukan"); yield break; }
        screen=new RenderTexture(1280,720,0,RenderTextureFormat.ARGB32);
        if (!screen.Create()) { Error(null,"RenderTexture gagal"); yield break; }
        movie=gameObject.AddComponent<VideoPlayer>();
        movie.playOnAwake=false;
        movie.isLooping=false;
        movie.waitForFirstFrame=true;
        movie.source=VideoSource.VideoClip;
        movie.clip=clip;
        movie.renderMode=VideoRenderMode.RenderTexture;
        movie.targetTexture=screen;
        movie.audioOutputMode=VideoAudioOutputMode.AudioSource;
        voice=gameObject.AddComponent<AudioSource>();
        voice.playOnAwake=false;
        voice.volume=NdogMainMenu.MusicVolume;
        if (clip.audioTrackCount>0)
        {
            movie.controlledAudioTrackCount=1;
            movie.EnableAudioTrack(0,true);
            movie.SetTargetAudioSource(0,voice);
        }
        movie.errorReceived+=Error;
        movie.loopPointReached+=Finished;
        movie.Prepare();
        float timeout=0;
        while (!movie.isPrepared && !failed && !skip)
        {
            if (!unfocused) timeout+=Time.unscaledDeltaTime;
            if (timeout>12) Error(movie,"Batas waktu persiapan video");
            yield return null;
        }
        if (failed || skip) yield break;
        movie.Play();
        long last=-1;
        timeout=0;
        while (!videoDone && !failed && !skip)
        {
            if (movie.frame>=0 && movie.frame!=last)
            {
                timeout=0;
                last=movie.frame;
                if (!film.enabled)
                {
                    film.texture=screen;
                    film.enabled=true;
                    caption.text="";
                }
            }
            else if (!unfocused) timeout+=Time.unscaledDeltaTime;
            if (timeout>7)
            {
                if (movie.time>clip.length-.5) videoDone=true;
                else Error(movie,"Pemutaran video terhenti");
            }
            yield return null;
        }
    }

    private void Restore()
    {
        Relight();
        if (!cam) return;
        cam.transform.SetPositionAndRotation(oldPosition,oldRotation);
        cam.fieldOfView=oldFov;
        cam.orthographic=oldOrtho;
        cam.orthographicSize=oldSize;
        cam.clearFlags=oldFlags;
        cam.backgroundColor=oldBackground;
        cam=null;
    }

    private void OnDestroy()
    {
        Restore();
        if (movie)
        {
            movie.errorReceived-=Error;
            movie.loopPointReached-=Finished;
            movie.Stop();
            movie.targetTexture=null;
        }
        if (disc) Destroy(disc);
        if (circle) Destroy(circle);
        if (screen) { screen.Release(); Destroy(screen); }
        foreach (var mat in mats) if (mat) Destroy(mat);
    }

    private RectTransform RectNode(Transform parent,string label,float w,float h,float x=0,float y=0)
    {
        var r=(RectTransform)new GameObject(label,typeof(RectTransform)).transform;
        r.SetParent(parent,false);
        r.sizeDelta=new Vector2(w,h);
        r.anchoredPosition=new Vector2(x,y);
        return r;
    }

    private Text Words(RectTransform node,string value,int size)
    {
        var label=node.gameObject.AddComponent<Text>();
        label.font=font;
        label.text=value;
        label.fontSize=size;
        label.fontStyle=FontStyle.Bold;
        label.alignment=TextAnchor.MiddleCenter;
        label.color=new Color(1,.89f,.67f);
        label.raycastTarget=false;
        node.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(1,-2);
        return label;
    }

    private GameObject Choice(string value,float x,float y,float w,float h,UnityEngine.Events.UnityAction act)
    {
        var r=RectNode(safe,value,w,h,x,y);
        var rim=r.gameObject.AddComponent<Image>();
        rim.color=new Color(1,.68f,.27f,.96f);
        var face=RectNode(r,"Button",w-4,h-4).gameObject.AddComponent<Image>();
        face.color=new Color(.085f,.052f,.067f,.97f);
        var button=r.gameObject.AddComponent<Button>();
        button.targetGraphic=face;
        button.navigation=new Navigation { mode=Navigation.Mode.None };
        button.onClick.AddListener(act);
        Words(RectNode(r,"Label",w-8,h-4),value,h>60?24:19);
        return r.gameObject;
    }

    private void BuildOverlay()
    {
        if (!FindAnyObjectByType<EventSystem>())
            new GameObject("Prologue EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var root=RectNode(transform,"Prologue UI",0,0);
        var canvas=root.gameObject.AddComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=650;
        root.gameObject.AddComponent<GraphicRaycaster>();
        curtain=RectNode(root,"Fade",0,0).gameObject.AddComponent<Image>();
        curtain.rectTransform.anchorMin=Vector2.zero;
        curtain.rectTransform.anchorMax=Vector2.one;
        curtain.rectTransform.sizeDelta=Vector2.zero;
        curtain.color=Color.black;
        film=RectNode(root,"Ignis",1280,720).gameObject.AddComponent<RawImage>();
        film.enabled=false;
        film.raycastTarget=false;
        safe=RectNode(root,"Safe area",1280,720);
        caption=Words(RectNode(safe,"Story",1040,88,0,-263),"",24);
        bypass=Choice("LEWATI", -531,299,160,54,()=>skip=true);
        MakeStick();
        Fit();
    }

    private void Fit()
    {
        width=Screen.width; height=Screen.height; previous=Screen.safeArea;
        Rect a=previous;
        if (a.width<1 || a.height<1) a=new Rect(0,0,width,height);
        safe.anchoredPosition=a.center-new Vector2(width,height)*.5f;
        safe.localScale=Vector3.one*Mathf.Min(a.width/1280f,a.height/720f);
        film.rectTransform.sizeDelta=new Vector2(1280,720)*Mathf.Min(width/1280f,height/720f);
    }

    private Transform shard,buckle;
    private Material Dye(float r,float g,float b,float emission=0)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mats.Add(m);
        m.color=new Color(r,g,b);
        m.SetFloat("_Smoothness",.24f);
        if (emission>0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",m.color*emission);
        }
        return m;
    }

    private Transform Piece(string title,Material mat,Vector3 pos,Vector3 size,
        PrimitiveType type=PrimitiveType.Cube,Transform parent=null)
    {
        var go=GameObject.CreatePrimitive(type);
        go.name=title;
        var c=go.GetComponent<Collider>();
        c.enabled=false;
        Destroy(c);
        go.transform.SetParent(parent?parent:scenery,false);
        go.transform.localPosition=pos;
        go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=mat;
        return go.transform;
    }

    private Light Torch(Vector3 at,float power)
    {
        var lamp=new GameObject("Ember light").AddComponent<Light>();
        lamp.transform.SetParent(scenery,false);
        lamp.transform.position=at;
        lamp.type=LightType.Point;
        lamp.color=new Color(1,.41f,.105f);
        lamp.range=5;
        lamp.intensity=power;
        return lamp;
    }

    private void BuildHall()
    {
        Darken();
        stone=Dye(.31f,.3f,.29f); ash=Dye(.14f,.15f,.19f); blue=Dye(.25f,.26f,.31f);
        steel=Dye(.57f,.58f,.61f); brass=Dye(.88f,.53f,.21f);
        red=Dye(.68f,.099f,.036f,.4f); red.SetColor("_EmissionColor",Color.black); fire=Dye(1,.24f,.023f,3f);
        brown=Dye(.27f,.125f,.063f); cloth=Dye(.09f,.43f,.39f);
        var rng=new System.Random(817);
        Piece("Foundation",ash,new Vector3(0,-.2f,11),new Vector3(5,.2f,32));
        Piece("End wall",ash,new Vector3(0,2.5f,24),new Vector3(6,6,1));
        for(int i=-2;i<=11;i++)
        {
            float z=2*i;
            for(int x=-1;x<=1;x++)
                Piece("Stone",rng.Next(3)==0?stone:blue,new Vector3(x*1.55f,-.085f,z),
                    new Vector3(1.53f,.17f,1.97f));
            foreach (int sign in new[]{-1,1})
            {
                Piece("Wall",ash,new Vector3(sign*2.44f,2.4f,z),new Vector3(.45f,5,2));
                for(int j=0;j<4;j++)
                    Piece("Masonry",rng.Next(2)==0?stone:blue,
                        new Vector3(sign*2.28f,.38f+.78f*j,z+.66f*(j%2)),
                        new Vector3(.37f+rng.Next(7)*.018f,.75f,1.965f));
                if (i%2==0)
                {
                    Piece("Pillar",blue,new Vector3(sign*1.94f,1.99f,z),new Vector3(.45f,4,.63f));
                    Piece("Base",stone,new Vector3(sign*1.94f,.18f,z),new Vector3(.68f,.36f,.93f));
                }
                for(int n=0;n<3;n++)
                {
                    float k=.08f+.027f*rng.Next(10);
                    Piece("Rubble",n==0?ash:stone,new Vector3(sign*(1.11f+rng.Next(7)*.12f),k*.27f,z+rng.Next(10)*.17f),
                        new Vector3(k,k*.81f,k*1.44f)).localRotation=Quaternion.Euler(13,rng.Next(180),19);
                }
            }
        }
        for(int i=0;i<5;i++)
        {
            Vector3 at=new Vector3(i%2==0?.98f:-.99f,.095f,2.4f+i*3.5f);
            var sword=Piece("Broken sword",steel,at,new Vector3(.14f,.075f,.76f));
            sword.localRotation=Quaternion.Euler(0,37+i*43,0);
            Piece("Guard",brass,at-sword.forward*.39f,new Vector3(.46f,.10f,.09f)).rotation=sword.rotation;
            Piece("Hilt",brown,at-sword.forward*.59f,new Vector3(.1f,.1f,.35f)).rotation=sword.rotation;
            var shield=Piece("Shield",blue,at+Vector3.forward*.96f,new Vector3(.84f,.076f,.84f),PrimitiveType.Cylinder);
            shield.rotation=Quaternion.Euler(8,0,11);
            Piece("Shield boss",brass,shield.position+shield.up*.08f,Vector3.one*.23f,PrimitiveType.Sphere);
        }
        shard=Piece("Iron",steel,new Vector3(.39f,.096f,4.66f),new Vector3(.4f,.15f,.26f));
        buckle=Piece("Buckle",brass,new Vector3(.39f,.096f,11.68f),new Vector3(.34f,.18f,.22f));
        var altar=new Vector3(0,0,HallLength);
        Piece("Pedestal",ash,altar+Vector3.up*.38f,new Vector3(1.4f,.76f,1.32f));
        Piece("Band",brass,altar+Vector3.up*.68f,new Vector3(1.55f,.08f,1.45f));
        Piece("Ledge",stone,altar+Vector3.up*.78f,new Vector3(1.78f,.15f,1.57f));
        egg=Piece("Telur Ignis",red,altar+Vector3.up*1.34f,new Vector3(.72f,1.02f,.72f),PrimitiveType.Sphere);
        for(int j=-1;j<=1;j++)
            for(int i=0;i<8;i++)
            {
                float a=(i+(j==0?.5f:0))*Mathf.PI*.25f;
                float d=j==0?.48f:.435f;
                var plate=Piece("Scale",j==0?brass:brown,new Vector3(d*Mathf.Sin(a),.22f*j,d*Mathf.Cos(a)),
                    new Vector3(.19f,.15f,.04f),PrimitiveType.Cube,egg);
                plate.localRotation=Quaternion.Euler(-j*23,a*Mathf.Rad2Deg,45);
            }
        warmth=Torch(altar+new Vector3(0,1.58f,-.74f),1.6f);
        warmth.range=2.3f;
        warmth.enabled=false;
        egg.gameObject.SetActive(false);

        actor=new GameObject("Keeper - prologue").transform;
        actor.SetParent(scenery,false);
        model=actor.gameObject.AddComponent<KeeperModel>();
        model.Build();
        hip=actor.Find("Keeper");
        hand=model.SwordHand;
        Transform grip=hip;
        foreach(Transform part in hip)
        {
            if (part.name=="Breastplate" || part.name=="Pauldron" || part.name=="Mantle") part.gameObject.SetActive(false);
            if (part.name=="Tunic" || part.name=="Sleeve") part.GetComponent<Renderer>().sharedMaterial=cloth;
            if (part.name=="Gauntlet" && part.localPosition.x<0) grip=part;
        }
        Sheathe(hip);
        Piece("Satchel",brown,new Vector3(.33f,.09f,-.14f),new Vector3(.25f,.36f,.37f),PrimitiveType.Cube,hip);
        torch=new GameObject("Obor tangan kiri").transform;
        torch.SetParent(hip,false);
        torch.localPosition=grip.localPosition+new Vector3(-.07f,.03f,.125f);
        Piece("Wood",brown,Vector3.up*.24f,new Vector3(.079f,.43f,.079f),PrimitiveType.Cylinder,torch);
        Piece("Iron basket",ash,Vector3.up*.64f,new Vector3(.17f,.112f,.17f),PrimitiveType.Cylinder,torch);
        Piece("Band",brass,Vector3.up*.69f,new Vector3(.18f,.018f,.18f),PrimitiveType.Cylinder,torch);
        flame=Piece("Flame",fire,Vector3.up*.886f,Vector3.one*.18f,PrimitiveType.Sphere,torch);
        core=Piece("Heart",Dye(1,.67f,.14f,4),new Vector3(0,.827f,-.06f),Vector3.one*.1f,PrimitiveType.Sphere,torch);
        torchLight=Torch(Vector3.zero,6.2f);
        torchLight.transform.SetParent(torch,false);
        torchLight.transform.localPosition=new Vector3(-.035f,.93f,.065f);
        torchLight.color=new Color(1f,.61f,.275f);
        torchLight.shadows=LightShadows.Soft;
        torchLight.shadowStrength=.65f;
        foreach (var item in torch.GetComponentsInChildren<Renderer>())
            item.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        for(int i=0;i<9;i++)
        {
            var mote=Piece("Spark",fire,Vector3.zero,Vector3.one*.016f);
            mote.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            sparks.Add(mote);
        }
    }
}

