using UnityEngine;
using System.Collections.Generic;

// A new profile has no valid NdogSave slot until dungeon 1 is cleared.
// Store the opening chapter separately, with a private namespace for editor previews.
public sealed class IgnisCare : MonoBehaviour
{
    public enum Phase { BeforeEgg, Carried, Resting, Ready, Adventure }
    const string Key="Ndog.Ignis.Nursery.v1";
    public const int Seconds=60;
    private const string Carry="carry", Departed="adventure";
    private long until;
    public Phase State { get; private set; }
    public int Remaining => SecondsLeft(until,System.DateTime.UtcNow.Ticks);
    public static int SecondsLeft(long end,long now)
    {
        if (end<=now) return 0;
        return (int)System.Math.Min(Seconds, System.Math.Ceiling((end-now)/(double)System.TimeSpan.TicksPerSecond));
    }
    private static string Preview()
    {
#if UNITY_EDITOR
        return UnityEditor.SessionState.GetString("Ndog.Preview.Directory","");
#else
        return "";
#endif
    }

    static string Read()
    {
#if UNITY_EDITOR
        string path=Preview();
        if (path.Length!=0) return UnityEditor.SessionState.GetString(Key+path,"");
#endif
        return PlayerPrefs.GetString(Key,"");
    }

    static void Write(string value)
    {
#if UNITY_EDITOR
        string path=Preview();
        if (path.Length!=0) { UnityEditor.SessionState.SetString(Key+path,value); return; }
#endif
        PlayerPrefs.SetString(Key,value);
        PlayerPrefs.Save();
    }

    public static Phase Current()
    {
        string value=Read();
        if (value==Carry) return Phase.Carried;
        if (value==Departed) return Phase.Adventure;
        if (long.TryParse(value,out long deadline) && deadline>0)
            return SecondsLeft(deadline,System.DateTime.UtcNow.Ticks)>0 ? Phase.Resting : Phase.Ready;
        return KeeperPrologue.HasSeen ? Phase.Adventure : Phase.BeforeEgg;
    }
    public static void Found() => Write(Carry);
    public static void EnterChapter() => Write(Departed);

    private Transform baby, left, right;
    private Vector3 leftRest,rightRest;
    private Quaternion leftRot,rightRot;
    private readonly List<Material> materials=new List<Material>();
    private Vector3 launch;
    private float placement=1;
    private static Vector3 Nest => EmberCamp.Stations[2]+Vector3.up*1.47f;

    public void Bind(Transform keeper,Phase state)
    {
        State=state;
        if (state!=Phase.Carried && state!=Phase.Resting) return;
        var torso=keeper.Find("Keeper");
        BuildBaby();
        if (state==Phase.Carried)
        {
            baby.SetParent(torso,false);
            baby.localPosition=new Vector3(0,.41f,.474f);
            baby.localRotation=Quaternion.Euler(-9,75,0);
            foreach (Transform part in torso)
                if (part.name=="Gauntlet")
                {
                    if (part.localPosition.x<0) left=part; else right=part;
                }
            if (left && right)
            {
                leftRest=left.localPosition; rightRest=right.localPosition;
                leftRot=left.localRotation; rightRot=right.localRotation;
                left.localPosition=new Vector3(-.29f,.25f,.37f);
                right.localPosition=new Vector3(.29f,.25f,.37f);
                left.localRotation=Quaternion.Euler(-17,33,0);
                right.localRotation=Quaternion.Euler(-17,-33,0);
            }
        }
        else
        {
            long.TryParse(Read(),out until);
            baby.position=Nest;
            baby.rotation=Quaternion.Euler(0,150,0);
        }
    }

    public void Place()
    {
        if (State!=Phase.Carried || !baby) return;
        until=System.DateTime.UtcNow.AddSeconds(Seconds).Ticks;
        Write(until.ToString(System.Globalization.CultureInfo.InvariantCulture));
        State=Phase.Resting;
        if (left && right)
        {
            left.localPosition=leftRest; right.localPosition=rightRest;
            left.localRotation=leftRot; right.localRotation=rightRot;
        }
        launch=baby.position;
        baby.SetParent(transform,true);
        placement=0;
    }

    public bool Finish()
    {
        if (State!=Phase.Resting || Remaining>0) return false;
        State=Phase.Ready;
        if (baby) { baby.gameObject.SetActive(false); Destroy(baby.gameObject); }
        return true;
    }

    void LateUpdate()
    {
        if (!baby || Time.timeScale<=0) return;
        float breathe=.025f*Mathf.Sin(3.2f*Time.time);
        if (State==Phase.Resting)
        {
            placement=Mathf.MoveTowards(placement,1,Time.deltaTime*1.55f);
            float f=Mathf.SmoothStep(0,1,placement);
            baby.position=Vector3.Lerp(launch,Nest,f)+Vector3.up*(.59f*Mathf.Sin(f*Mathf.PI)+breathe);
            baby.rotation=Quaternion.Slerp(baby.rotation,Quaternion.Euler(0,150,0),Time.deltaTime*7);
        }
        float scale=State==Phase.Carried?.73f:Mathf.Lerp(.73f,1.1f,placement);
        baby.localScale=new Vector3(1,1+breathe,1)*scale;
    }

    Material Dye(Color color)
    {
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color=color;
        materials.Add(mat);
        return mat;
    }

    Transform Part(string label,Material mat,Vector3 pos,Vector3 size,float tilt=0)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var hit=obj.GetComponent<Collider>();
        hit.enabled=false; Destroy(hit);
        obj.name=label;
        obj.transform.SetParent(baby,false);
        obj.transform.localPosition=pos;
        obj.transform.localScale=size;
        obj.transform.localRotation=Quaternion.Euler(0,0,tilt);
        obj.GetComponent<Renderer>().sharedMaterial=mat;
        return obj.transform;
    }

    void BuildBaby()
    {
        baby=new GameObject("Ignis - baru menetas").transform;
        baby.SetParent(transform,false);
        var red=Dye(new Color(.96f,.17f,.027f));
        var amber=Dye(new Color(1,.68f,.18f));
        var dark=Dye(new Color(.37f,.025f,.015f));
        var black=Dye(new Color(.036f,.01f,.02f));
        var fire=Dye(new Color(1,.37f,.02f));
        fire.EnableKeyword("_EMISSION");
        fire.SetColor("_EmissionColor",new Color(2,.6f,.04f));
        Part("Body",red,Vector3.zero,new Vector3(.56f,.48f,.78f));
        Part("Belly",amber,new Vector3(0,-.1f,.06f),new Vector3(.49f,.37f,.65f));
        Part("Head",red,new Vector3(0,.17f,.32f),new Vector3(.6f,.54f,.55f));
        Part("Snout",amber,new Vector3(0,.10f,.54f),new Vector3(.36f,.2f,.25f));
        foreach(int side in new[]{-1,1})
        {
            Part("Horn",amber,new Vector3(.17f*side,.4f,.25f),new Vector3(.11f,.29f,.11f),-27*side);
            Part("Sleeping eye",black,new Vector3(.169f*side,.202f,.542f),new Vector3(.134f,.024f,.047f),side*6);
            Part("Folded wing",dark,new Vector3(.245f*side,.093f,-.113f),new Vector3(.155f,.33f,.56f),-side*26);
            Part("Foot",red,new Vector3(.198f*side,-.114f,.24f),new Vector3(.16f,.17f,.21f));
        }
        Part("Tail",red,new Vector3(0,.035f,-.395f),new Vector3(.17f,.17f,.43f));
        Part("Tiny ember",fire,new Vector3(0,.094f,-.59f),new Vector3(.135f,.216f,.135f));
    }

    void OnDestroy()
    {
        foreach (var mat in materials) if (mat) Destroy(mat);
    }
}
