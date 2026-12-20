using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Starts only after the existing boss checkpoint succeeds. No rewards or scene loads here.
[DisallowMultipleComponent]
public sealed class BossVictory : MonoBehaviour
{
    public bool Running {get;private set;}
    readonly List<Behaviour> paused=new List<Behaviour>();
    readonly List<GameObject> hidden=new List<GameObject>();
    readonly List<Pose> poses=new List<Pose>();
    sealed class Pose
    {
        readonly Transform node;
        readonly Vector3 at;
        readonly Quaternion rotation;
        readonly bool active;
        public Pose(Transform t)
        {node=t;at=t.localPosition;rotation=t.localRotation;active=t.gameObject.activeSelf;}
        public void Reset()
        {
            if(!node) return;
            node.localPosition=at;
            node.localRotation=rotation;
            if(node.gameObject.activeSelf!=active) node.gameObject.SetActive(active);
        }
    }

    Camera cam;
    Transform keeper,dragon,wingL,wingR,grip,cast;
    CharacterController controller;
    bool restoreController;
    CampGuide arven,elara;
    KeeperDialogue talk;
    VictorySigil sigil;
    ChapterOne stage;
    DungeonPuzzleSystem dungeon;
    Vector3 impact,group,threshold;
    Color accent;
    float rate,camSize,age,fade,cut;
    bool skip,staged;
    string subtitle;
    Transform Keep(Transform node)
    {
        if(node) poses.Add(new Pose(node));
        return node;
    }
    void Pause(Behaviour b)
    {
        if(b && b.enabled){paused.Add(b);b.enabled=false;}
    }
    public void Begin(ChapterOne data,Transform player,Vector3 defeat,Vector3 exit)
    {
        if(Running || !ChapterStory.HasScene(data.Number)) return;
        cam=Camera.main;
        if(!cam || !player) return;
        dungeon=GetComponent<DungeonPuzzleSystem>();
        stage=data;
        keeper=player;
        impact=defeat;
        threshold=exit-Vector3.forward*3.4f;
        group=threshold-Vector3.forward*4.25f;
        accent=stage.Number==5 ? new Color(1,.67f,.24f) :
            stage.Number==10 ? new Color(.5f,.91f,1) : new Color(1,.81f,.31f);
        rate=Time.timeScale;
        camSize=cam.orthographicSize;
        Running=true;
        StartCoroutine(Run());
    }
    void Hold()
    {
        Keep(cam.transform);
        Keep(keeper);
        controller=keeper.GetComponent<CharacterController>();
        restoreController=controller && controller.enabled;
        if(restoreController) controller.enabled=false;
        Pause(GetComponent<PrototypeSetup>());
        Pause(GetComponent<CombatSystem>());
        Pause(GetComponent<DungeonInventory>());
        Pause(GetComponent<DungeonMinimap>());
        var companion=GetComponent<DragonCompanion>();
        Pause(companion);
        if(companion && companion.ModelRoot)
        {
            dragon=Keep(companion.ModelRoot);
            var model=Keep(dragon.Find("Dragon Model"));
            if(model)
            {
                model.gameObject.SetActive(true);
                wingL=Keep(model.Find("Left Wing"));
                wingR=Keep(model.Find("Right Wing"));
            }
        }
        // Prevent the last frozen Skyfall flash from following the camera.
        var fx=transform.Find("Voltra | Skyfall");
        if(fx && fx.gameObject.activeSelf){hidden.Add(fx.gameObject);fx.gameObject.SetActive(false);}
        foreach(var c in GetComponentsInChildren<Canvas>())
        {
            if(!c || c.gameObject==gameObject || !c.gameObject.activeInHierarchy) continue;
            hidden.Add(c.gameObject);
            c.gameObject.SetActive(false);
        }
        MobileInput.Reset();
        talk=KeeperDialogue.For(gameObject);
        cast=new GameObject("Victory | "+stage.Name).transform;
        cast.SetParent(transform,false);
        sigil=cast.gameObject.AddComponent<VictorySigil>();
        sigil.Build(stage.Number,impact,threshold);
    }
    void Frame(Vector3 target,Vector3 offset,float size)
    {
        cam.transform.position=target+offset;
        cam.transform.LookAt(target);
        cam.orthographicSize=size;
    }
    void Ensemble()
    {
        keeper.SetPositionAndRotation(group,Quaternion.Euler(0,164,0));
        var hip=keeper.Find("Keeper");
        if(hip)
        {
            Keep(hip);
            hip.localPosition=Vector3.up*.79f;
            hip.localRotation=Quaternion.identity;
            grip=Keep(hip.Find("Weapon socket"));
            foreach(Transform child in hip)
            {
                if(child.name!="Thigh") continue;
                Keep(child).localRotation=Quaternion.identity;
                var knee=Keep(child.Find("Knee"));
                if(knee) knee.localRotation=Quaternion.identity;
            }
        }
        arven=CampGuide.Visit(cast,keeper,false,group+new Vector3(-2.4f,0,.65f));
        elara=CampGuide.Visit(cast,keeper,true,group+new Vector3(2.4f,0,.65f));
        staged=true;
        sigil.Reveal();
    }
    void LateUpdate()
    {
        if(!Running || !staged || !arven || !elara) return;
        float t=Time.unscaledTime;
        bool speaking=talk && talk.IsOpen;
        arven.Talking=speaking && talk.CurrentSpeaker==Voice.Arven;
        elara.Talking=speaking && talk.CurrentSpeaker==Voice.Elara;
        Vector3 drift=Vector3.right*(arven.Talking?-.58f:elara.Talking ? .58f:0);
        if(speaking)
        {
            Vector3 focus=group+Vector3.up*.65f+drift;
            Vector3 desired=focus+new Vector3(.5f*Mathf.Sin(t*.5f),3.9f,-10);
            cam.transform.position=Vector3.Lerp(cam.transform.position,desired,1-Mathf.Exp(-4*Time.unscaledDeltaTime));
            cam.transform.LookAt(focus);
            cam.orthographicSize=Mathf.Max(3.25f,4.65f/cam.aspect);
            if(arven.Talking || elara.Talking)
            {
                Quaternion facing=Quaternion.LookRotation((arven.Talking?arven:elara).transform.position-keeper.position);
                keeper.rotation=Quaternion.Slerp(keeper.rotation,facing,1-Mathf.Exp(-6*Time.unscaledDeltaTime));
            }
        }
        if(dragon)
        {
            dragon.position=group+new Vector3(1.06f+.18f*Mathf.Sin(1.4f*t),2.08f+.15f*Mathf.Sin(3*t),-.12f);
            dragon.rotation=Quaternion.Euler(4*Mathf.Sin(t*2),213+12*Mathf.Sin(t),0);
            float flap=22*Mathf.Sin(7*t);
            if(wingL) wingL.localRotation=Quaternion.Euler(0,0,flap);
            if(wingR) wingR.localRotation=Quaternion.Euler(0,0,-flap);
        }
        if(grip) grip.localRotation=Quaternion.Euler(18+3*Mathf.Sin(t*2),0,-18);
    }
    static bool SkipPressed()
    {
        var k=Keyboard.current;
        if(k!=null && (k.spaceKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)) return true;
        Vector2 p;
        var touch=Touchscreen.current;
        var mouse=Mouse.current;
        if(touch!=null && touch.primaryTouch.press.wasPressedThisFrame) p=touch.primaryTouch.position.ReadValue();
        else if(mouse!=null && mouse.leftButton.wasPressedThisFrame) p=mouse.position.ReadValue();
        else return false;
        return SkipRect().Contains(new Vector2(p.x,Screen.height-p.y));
    }
    static Rect SkipRect()
    {
        Rect a=Screen.safeArea;
        float h=Mathf.Max(44,Screen.height*.078f);
        return new Rect(a.xMax-h*3.5f-8,Screen.height-a.yMax+5,h*3.5f,h);
    }
    IEnumerator Run()
    {
        try
        {
            Hold();
            // Real boss death animations take 1.3–1.5 scaled seconds.
            Time.timeScale=.6f;
            subtitle=stage.Name.ToUpperInvariant()+"   /   TUMBANG";
            while(age<2.65f)
            {
                float u=Mathf.Clamp01(age/2.65f);
                cut=Mathf.InverseLerp(.83f,1,u);
                Frame(impact+Vector3.up*Mathf.Lerp(1.5f,.5f,u),
                    new Vector3(Mathf.Lerp(-4,2,u),5,-8),Mathf.Lerp(3.65f,4.25f,u));
                if(age>.45f && SkipPressed()){skip=true;break;}
                yield return null;
                age+=Time.unscaledDeltaTime;
            }
            if(skip) yield break;
            Time.timeScale=1;
            Ensemble();
            subtitle=ChapterStory.Clue(stage.Number);
            for(float t=0;t<2.6f;t+=Time.unscaledDeltaTime)
            {
                cut=1-Mathf.Clamp01(t*3);
                float u=Mathf.SmoothStep(0,1,t/2.6f);
                Frame(Vector3.Lerp(threshold+Vector3.up*1.7f,group+Vector3.up*1.2f,u),
                    new Vector3(3*(1-u),3.3f,-9),Mathf.Lerp(2.55f,3.65f,u));
                if(SkipPressed()){skip=true;break;}
                yield return null;
            }
            if(skip) yield break;
            subtitle=null;
            yield return talk.Play(KeeperLines.Boss(stage.Number,true),stage.Name.ToUpperInvariant()+"   /   MENANG");
            keeper.rotation=Quaternion.identity;
            subtitle="CHAPTER "+(stage.Number/5+1)+"    /    "+ChapterStory.Next(stage.Number);
            for(float t=0;t<3.25f;t+=Time.unscaledDeltaTime)
            {
                float u=Mathf.SmoothStep(0,1,t/3.25f);
                fade=u*.5f;
                cut=Mathf.InverseLerp(2.8f,3.25f,t);
                Frame(Vector3.Lerp(group+Vector3.up*1.6f,threshold+Vector3.up*1.5f,u),
                    new Vector3(0,3.4f-u*2,-9),Mathf.Lerp(4.4f,2.55f,u));
                if(t>.28f && SkipPressed()) break;
                yield return null;
            }
        }
        finally { Restore(); }
    }
    void Restore()
    {
        if(!Running) return;
        Running=false;
        Time.timeScale=rate;
        if(cast){cast.gameObject.SetActive(false);Destroy(cast.gameObject);}
        for(int i=poses.Count-1;i>=0;i--) poses[i].Reset();
        if(restoreController && controller) controller.enabled=true;
        if(cam) cam.orthographicSize=camSize;
        foreach(var b in paused) if(b) b.enabled=true;
        foreach(var g in hidden) if(g) g.SetActive(true);
        MobileInput.Reset();
        if(dungeon) dungeon.AfterVictoryShot();
    }
    void OnDisable(){Restore();}
    void OnGUI()
    {
        if(!Running || (talk && talk.IsOpen)) return;
        Color old=GUI.color;
        float h=Screen.height,w=Screen.width;
        GUI.color=new Color(.032f,.015f,.057f,fade);
        GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
        GUI.color=new Color(.03f,.016f,.045f,.96f);
        GUI.DrawTexture(new Rect(0,0,w,Mathf.Max(.1f*h,SkipRect().yMax+3)),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0,h*.81f,w,h*.19f),Texture2D.whiteTexture);
        GUI.color=accent;
        GUI.DrawTexture(new Rect(w*.35f,h*.81f,w*.30f,2),Texture2D.whiteTexture);
        GUI.color=Color.white;
        var label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,
            fontSize=Mathf.Clamp((int)(h*.03f),12,28),wordWrap=true};
        label.normal.textColor=accent;
        GUI.Label(new Rect(.06f*w,h*.83f,.88f*w,.085f*h),subtitle??"",label);
        label.fontSize=Mathf.Clamp((int)(h*.023f),11,21);
        label.normal.textColor=Color.white;
        GUI.Label(new Rect(0,h*.92f,w,.056f*h),"CHAPTER "+stage.Number/5+" SELESAI    /    PROGRES TERSIMPAN",label);
        GUI.Box(SkipRect(),GUIContent.none);
        GUI.Label(SkipRect(),"Lewati  [Spasi]",label);
        GUI.color=new Color(.021f,.012f,.036f,cut);
        GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
        GUI.color=old;
    }
}
