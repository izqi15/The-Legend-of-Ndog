using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

[DisallowMultipleComponent]
public sealed class KeeperDialogue : MonoBehaviour
{
    public bool IsOpen {get;private set;}
    public Voice CurrentSpeaker => IsOpen && story!=null ? story.Speakers[index] : Voice.Keeper;
    public int ClosedFrame {get;private set;}=-10;
    readonly List<Behaviour> frozen=new List<Behaviour>();
    readonly List<GameObject> hidden=new List<GameObject>();
    KeeperLines story;
    CampGuide guide;
    GameObject page;
    RectTransform safe;
    Text speaker,body,advance,progress,chapter;
    StoryPortrait portrait;
    Image rail,fill;
    Font font;
    int index,letters,lastInput;
    float oldRate,elapsed;
    Camera campCamera;
    Vector3 cameraHome;
    float homeSize,shotAge;
    bool finish,skip,done;
    const float Rate=39f;
    static Color Dye(int n)=>new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255);

    public static KeeperDialogue For(GameObject owner)
    {
        var d=owner.GetComponent<KeeperDialogue>();
        return d ? d : owner.AddComponent<KeeperDialogue>();
    }
    static string Key(string id)=>"Ndog.Story.Friends.v1."+id;
    public static bool Read(string id)
    {
#if UNITY_EDITOR
        string dir=UnityEditor.SessionState.GetString("Ndog.Preview.Directory","");
        if(dir.Length>0) return UnityEditor.SessionState.GetBool(Key(id)+dir,false);
#endif
        return PlayerPrefs.GetInt(Key(id),0)==1;
    }
    static void Remember(string id)
    {
#if UNITY_EDITOR
        string dir=UnityEditor.SessionState.GetString("Ndog.Preview.Directory","");
        if(dir.Length>0){UnityEditor.SessionState.SetBool(Key(id)+dir,true);return;}
#endif
        PlayerPrefs.SetInt(Key(id),1);
        PlayerPrefs.Save();
    }
    void Freeze(Behaviour b)
    {
        if(b && b.enabled){frozen.Add(b);b.enabled=false;}
    }
    public IEnumerator Play(KeeperLines script,string location,CampGuide actor=null)
    {
        if(IsOpen) yield break;
        IsOpen=true;
        story=script;
        guide=actor;
        oldRate=Time.timeScale;
        try
        {
            Time.timeScale=0;
            if(guide)
            {
                guide.Talking=true;
                campCamera=Camera.main;
                shotAge=0;
                if(campCamera)
                {
                    cameraHome=campCamera.transform.position;
                    homeSize=campCamera.orthographicSize;
                }
            }
            Freeze(GetComponent<PrototypeSetup>());
            Freeze(GetComponent<CombatSystem>());
            Freeze(GetComponent<DragonCompanion>());
            Freeze(GetComponent<DungeonInventory>());
            Freeze(GetComponent<DungeonPuzzleSystem>());
            Freeze(GetComponent<DungeonMinimap>());
            foreach(var c in GetComponentsInChildren<Canvas>())
            {
                if(!c || c.gameObject==gameObject || !c.gameObject.activeInHierarchy) continue;
                hidden.Add(c.gameObject);
                c.gameObject.SetActive(false);
            }
            MobileInput.Reset();
            if(!page) Build();
            page.SetActive(true);
            chapter.text=location;
            index=0;
            lastInput=Time.frameCount;
            finish=skip=done=false;
            Line();
            while(!done && IsOpen)
            {
                Layout();
                if(guide && campCamera && campCamera.orthographic)
                {
                    shotAge+=Time.unscaledDeltaTime;
                    float u=Mathf.SmoothStep(0,1,shotAge/.43f);
                    Vector3 center=guide.FocusPoint;
                    Vector3 flat=Vector3.ProjectOnPlane(center-cameraHome,campCamera.transform.forward);
                    Vector3 view=cameraHome+flat-campCamera.transform.up*.8f;
                    campCamera.transform.position=Vector3.Lerp(cameraHome,view,u);
                    campCamera.orthographicSize=Mathf.Lerp(homeSize,Mathf.Min(homeSize,3.85f),u);
                }
                elapsed+=Time.unscaledDeltaTime;
                var k=Keyboard.current;
                if(k!=null && Time.frameCount>lastInput)
                {
                    if(k.escapeKey.wasPressedThisFrame) Skip();
                    else if(k.fKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame ||
                        k.enterKey.wasPressedThisFrame) Next();
                }
                string words=story.Words[index];
                int shown=Mathf.Min(words.Length,Mathf.FloorToInt(elapsed*Rate));
                if(shown!=letters)
                {
                    letters=shown;
                    body.text=words.Substring(0,shown);
                    advance.text=shown<words.Length ? "Tampilkan" : index+1==story.Words.Length?"Selesai":"Lanjut   ›";
                }
                yield return null;
            }
            if(finish && !skip) Remember(story.Id);
            // Let the release that closes the window pass before restoring gameplay.
            yield return null;
        }
        finally { Restore(); }
    }
    void Line()
    {
        Voice v=story.Speakers[index];
        portrait.Show(v);
        speaker.text=v==Voice.Arven?"ARVEN":v==Voice.Elara?"ELARA":"THE NDOG KEEPER";
        rail.color=fill.color=speaker.color=Dye(v==Voice.Elara?0x75E4FF:v==Voice.Arven?0x94DF9F:0xFFD179);
        progress.text=(index+1)+"  /  "+story.Words.Length;
        fill.rectTransform.sizeDelta=new Vector2(138f*(index+1)/story.Words.Length,4);
        elapsed=0;letters=-1;
        body.text="";
    }
    void Next()
    {
        if(!IsOpen || done || Time.frameCount<=lastInput) return;
        lastInput=Time.frameCount;
        if(letters<story.Words[index].Length) {elapsed=story.Words[index].Length/Rate+1;return;}
        if(index+1==story.Words.Length){finish=done=true;return;}
        index++;
        Line();
    }
    void Skip()
    {
        if(!IsOpen || done || Time.frameCount<=lastInput) return;
        lastInput=Time.frameCount;
        skip=done=true;
    }
    void Restore()
    {
        if(!IsOpen) return;
        IsOpen=false;
        ClosedFrame=Time.frameCount;
        if(page) page.SetActive(false);
        if(guide) guide.Talking=false;
        if(campCamera)
        {
            campCamera.transform.position=cameraHome;
            campCamera.orthographicSize=homeSize;
            campCamera=null;
        }
        foreach(var b in frozen) if(b) b.enabled=true;
        frozen.Clear();
        foreach(var obj in hidden) if(obj) obj.SetActive(true);
        hidden.Clear();
        Time.timeScale=oldRate;
        MobileInput.Reset();
    }
    void OnDisable(){Restore();}

    RectTransform RectAt(Transform parent,string id,float x,float y,float w,float h)
    {
        var r=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false);
        r.anchoredPosition=new Vector2(x,y);
        r.sizeDelta=new Vector2(w,h);
        return r;
    }
    Image Panel(Transform p,string id,float x,float y,float w,float h,int color)
    {
        var img=RectAt(p,id,x,y,w,h).gameObject.AddComponent<Image>();
        img.color=Dye(color);
        img.raycastTarget=false;
        return img;
    }
    Text Label(Transform p,string value,float x,float y,float w,float h,int size,int color,bool center=false)
    {
        var t=RectAt(p,"Text",x,y,w,h).gameObject.AddComponent<Text>();
        t.text=value;t.font=font;t.fontSize=size;t.color=Dye(color);
        t.fontStyle=FontStyle.Bold;
        t.alignment=center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        t.resizeTextForBestFit=true;t.resizeTextMinSize=15;t.resizeTextMaxSize=size;
        t.raycastTarget=false;
        return t;
    }
    Button Press(Image img,UnityEngine.Events.UnityAction callback)
    {
        img.raycastTarget=true;
        var b=img.gameObject.AddComponent<Button>();
        b.targetGraphic=img;
        b.navigation=new Navigation { mode=Navigation.Mode.None };
        b.onClick.AddListener(callback);
        return b;
    }
    void Build()
    {
        font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        page=new GameObject("Ndog | Conversation",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
        page.transform.SetParent(transform,false);
        var c=page.GetComponent<Canvas>();
        c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=950;
        var mask=page.AddComponent<Image>();
        mask.color=new Color(.025f,.012f,.05f,.23f);
        Press(mask,Next);
        safe=RectAt(page.transform,"Safe area",0,0,1060,258);
        var edge=Panel(safe,"Brass frame",0,0,1058,256,0xE29D53);
        var card=Panel(edge.transform,"Obsidian",0,0,1052,250,0x191629).transform;
        Panel(card,"Portrait well",-401,0,236,236,0x282337);
        var portraitRect=RectAt(card,"Speaker",-401,0,219,219);
        portraitRect.gameObject.AddComponent<CanvasRenderer>();
        portrait=portraitRect.gameObject.AddComponent<StoryPortrait>();
        portrait.raycastTarget=false;
        rail=Panel(card,"Element",-279,0,4,212,0xFFCB6B);
        speaker=Label(card,"", -66,83,370,44,31,0xFFD179);
        chapter=Label(card,"",297,83,394,38,19,0xCCAE89,true);
        Panel(card,"Rule",122,57,746,2,0x544252);
        body=Label(card,"",121,-6,744,100,25,0xFFF4DE);
        body.alignment=TextAnchor.UpperLeft;

        progress=Label(card,"",-214,-83,82,34,19,0xD3B693);
        Panel(card,"Track",-87,-83,138,4,0x524259);
        fill=Panel(card,"Read",-156,-83,138,4,0xFFC670);
        fill.rectTransform.pivot=new Vector2(0,.5f);
        var skipButton=Panel(card,"Skip",136,-84,208,60,0x3C3046);
        Press(skipButton,Skip);
        Label(skipButton.transform,"Lewati",0,0,200,50,21,0xEFD2B5,true);
        var nextButton=Panel(card,"Next",378,-84,230,60,0xB94718);
        Press(nextButton,Next);
        advance=Label(nextButton.transform,"Lanjut",0,0,222,52,22,0xFFF7DE,true);
    }
    void Layout()
    {
        Rect a=Screen.safeArea;
        if(a.width<1 || a.height<1) a=new Rect(0,0,Screen.width,Screen.height);
        float s=Mathf.Min(a.width/1110f,a.height/658f);
        safe.localScale=Vector3.one*s;
        safe.anchoredPosition=new Vector2(a.center.x-Screen.width*.5f,a.yMin+151*s-Screen.height*.5f);
    }
}
