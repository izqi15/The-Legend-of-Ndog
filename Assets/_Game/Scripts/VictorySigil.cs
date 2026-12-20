using UnityEngine;

// Shared materials and small meshes. All positions are local to the shot.
public sealed class VictorySigil : MonoBehaviour
{
    StormArt art;
    Material source,next;
    Transform focus,emblem,cloud;
    Light glow;
    int level;
    bool revealed;
    float time;
    readonly Transform[] dust=new Transform[32];
    readonly LineRenderer[] arcs=new LineRenderer[3];
    readonly Transform[] cracks=new Transform[8];

    public void Build(int boss,Vector3 impact,Vector3 gate)
    {
        level=boss;
        art=new StormArt();
        source=level==5?art.ember:level==10?art.frost:art.gold;
        next=level==5?art.frost:level==10?art.gold:art.Make(new Color(1,.015f,.12f),2.25f);
        cloud=art.Pivot(transform,"Afterglow",Vector3.zero);
        cloud.position=impact;
        focus=art.Pivot(transform,"Omen",Vector3.zero);
        focus.position=gate+Vector3.up*1.9f;
        emblem=art.Pivot(focus,"Seal",Vector3.zero);
        glow=art.Pivot(cloud,"Fading light",Vector3.up*1.7f).gameObject.AddComponent<Light>();
        glow.range=7;glow.type=LightType.Point;glow.shadows=LightShadows.None;
        glow.color=source.color;
        for(int i=0;i<dust.Length;i++)
            dust[i]=art.Shape(cloud,"Fragment",Vector3.zero,Vector3.one*.09f,i%3==0?art.light:source);
        for(int i=0;i<2;i++)
        {
            var ring=art.Ring(emblem,Vector3.zero,1.33f-.15f*i,i==0?next:art.brass,.028f);
            ring.transform.localRotation=Quaternion.Euler(90,0,0);
        }
        if(level==5)
        {
            for(int i=0;i<6;i++)
            {
                var ray=art.Pivot(emblem,"Frost branch",Vector3.zero);
                ray.localRotation=Quaternion.Euler(0,0,60*i);
                art.Shape(ray,"Spine",Vector3.up*.53f,new Vector3(.063f,1.06f,.08f),next);
                for(int sign=-1;sign<=1;sign+=2)
                    art.Shape(ray,"Prong",new Vector3(sign*.15f,.73f,0),new Vector3(.06f,.44f,.08f),
                        art.light,PrimitiveType.Cube,-sign*45);
            }
        }
        else if(level==10)
        {
            for(int i=0;i<arcs.Length;i++)
                arcs[i]=art.Line(emblem,"Fork",i==0?art.light:art.gold,13,i==0? .09f:.044f);
            for(int i=0;i<cracks.Length;i++)
            {
                float a=i*45;
                cracks[i]=art.Shape(focus,"Ice shell",Quaternion.Euler(0,0,a)*Vector3.up*.78f,
                    new Vector3(.51f,1.22f,.23f),art.frost,PrimitiveType.Cube,a);
            }
        }
        else
        {
            art.Shape(emblem,"Void",Vector3.zero,new Vector3(2.23f,2.23f,.51f),art.stone,PrimitiveType.Sphere);
            for(int i=-1;i<=1;i+=2)
                for(int j=-1;j<=1;j+=2)
                    art.Shape(emblem,"Lid",new Vector3(i*.49f,j*.25f,-.31f),new Vector3(1.14f,.065f,.06f),
                        next,PrimitiveType.Cube,-i*j*27);
            art.Shape(emblem,"Pupil",Vector3.back*.42f,new Vector3(.27f,.83f,.18f),next,PrimitiveType.Sphere);
        }
        focus.gameObject.SetActive(false);
    }
    public void Reveal()
    {
        time=0;
        revealed=true;
        focus.gameObject.SetActive(true);
        cloud.position=focus.position;
        glow.transform.localPosition=Vector3.back;
        glow.color=next.color;
        for(int i=0;i<dust.Length;i++)
            dust[i].GetComponent<Renderer>().sharedMaterial=i%4==0?art.light:next;
    }
    void Update()
    {
        if(art==null) return;
        time+=Time.unscaledDeltaTime;
        glow.intensity=revealed?3+.85f*Mathf.Sin(time*3):6*Mathf.Clamp01(1-time/2.65f);
        for(int i=0;i<dust.Length;i++)
        {
            float u=Mathf.Repeat(i*.618f+time*(.18f+.021f*(i%6)),1);
            float a=i*2.4f+time*(revealed? .72f:1.57f);
            float r=revealed?1.5f+u*1.4f:1.95f*(1-u)+.2f;
            float y=revealed?(level==5?1-2*u:2*u-1)*2.5f:.2f+3.4f*u;
            var p=dust[i];
            p.localPosition=new Vector3(r*Mathf.Cos(a),y,r*Mathf.Sin(a));
            p.localScale=Vector3.one*((.04f+.027f*(i%4))*Mathf.Sin(Mathf.PI*u));
            p.localRotation=Quaternion.Euler(97*time,i*31,48+time*61);
        }
        if(!revealed) return;
        float f=Mathf.SmoothStep(0,1,time/1.5f);
        emblem.localScale=Vector3.one*(.02f+f*.98f+.018f*Mathf.Sin(3*time));
        if(level==5) emblem.localRotation=Quaternion.Euler(0,0,time*12);
        if(level!=10) return;
        for(int i=0;i<cracks.Length;i++)
        {
            cracks[i].localPosition=Quaternion.Euler(0,0,i*45)*Vector3.up*(.78f+2*f);
            cracks[i].localScale=new Vector3(.51f,1.22f,.23f)*(1-f);
        }
        int frame=Mathf.FloorToInt(time*12);
        for(int i=0;i<arcs.Length;i++)
        for(int j=0;j<=12;j++)
        {
            float u=j/12f;
            float x=i==0? .56f-u*1.12f:(i==1?1:-1)*u;
            float y=i==0?1.1f-2.2f*u:(i==1?-.61f:.61f)*u;
            arcs[i].SetPosition(j,new Vector3(x+.22f*Mathf.Sin(j*11+frame)*Mathf.Sin(u*Mathf.PI),y,-.15f));
        }
    }
    void OnDestroy(){art?.Dispose();}
}
