using UnityEngine;

// Local +Z is the front, like KeeperModel. No enemy, HP or companion component.
public sealed class CampGuide : MonoBehaviour
{
    public static Vector3 Spot(bool elara) => elara ? new Vector3(5.12f,0,-.28f) : new Vector3(-2.06f,0,6.35f);
    Transform keeper, chest, face, arm, marker;
    Material[] colors;
    bool blue;
    public Vector3 FocusPoint => (transform.position+keeper.position)*.5f+Vector3.up;
    public bool Talking {get;set;}
    private bool guest;
    public static CampGuide Visit(Transform parent,Transform player,bool elara,Vector3 point)
    {
        var npc=Spawn(parent,player,elara);
        npc.guest=true;
        npc.transform.position=point;
        npc.GetComponent<CapsuleCollider>().enabled=false;
        npc.marker.gameObject.SetActive(false);
        return npc;
    }
    public static CampGuide Spawn(Transform parent,Transform target,bool elara)
    {
        var guide=new GameObject(elara?"Elara":"Arven").AddComponent<CampGuide>();
        guide.transform.SetParent(parent,false);
        guide.transform.position=Spot(elara);
        guide.transform.rotation=Quaternion.Euler(0,elara?-110:143,0);
        guide.keeper=target;
        guide.blue=elara;
        guide.Make();
        return guide;
    }

    Transform Joint(Transform parent,string id,float x,float y,float z)
    {
        var t=new GameObject(id).transform;
        t.SetParent(parent,false);
        t.localPosition=new Vector3(x,y,z);
        return t;
    }
    Transform Part(Transform parent,string id,int c,float x,float y,float z,float sx,float sy,float sz,float tilt=0)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=id;
        var hit=go.GetComponent<Collider>();
        hit.enabled=false;
        Destroy(hit);
        var t=go.transform;
        t.SetParent(parent,false);
        t.localPosition=new Vector3(x,y,z);
        t.localScale=new Vector3(sx,sy,sz);
        t.localRotation=Quaternion.Euler(0,0,tilt);
        go.GetComponent<Renderer>().sharedMaterial=colors[c];
        return t;
    }
    void Make()
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if(!shader) shader=Shader.Find("Standard");
        string[] hex=blue?new[]{"2959A2","E4F3FA","202741","FFC496","FFBD45","51E4FF","CEE4F7"}:
            new[]{"78402A","42875B","34212A","E59A62","FFBD45","FFCB57","1B503C"};
        colors=new Material[hex.Length];
        for(int i=0;i<hex.Length;i++)
        {
            ColorUtility.TryParseHtmlString("#"+hex[i],out var v);
            var m=colors[i]=new Material(shader);
            m.color=v;
            if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",.18f);
            if(i==5){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",v*1.25f);}
        }
        var col=gameObject.AddComponent<CapsuleCollider>();
        col.center=Vector3.up*.91f;col.height=1.82f;col.radius=.32f;
        chest=Joint(transform,"Coat",0,.88f,0);
        face=Joint(chest,"Head",0,.81f,0);
        for(int i=-1;i<=1;i+=2)
        {
            Part(transform,"Boot",2,i*.163f,.35f,.045f,.255f,.7f,.365f);
            Part(transform,"Cuff",0,i*.163f,.46f,0,.27f,.16f,.38f);
            var sleeve=Joint(chest,"Sleeve",i*.393f,.415f,0);
            Part(sleeve,"Cloth",0,0,-.22f,0,.21f,.5f,.32f);
            Part(sleeve,"Trim",1,0,-.42f,0,.22f,.09f,.34f);
            Part(sleeve,"Hand",3,0,-.525f,.05f,.19f,.19f,.23f);
            if(i==1) arm=sleeve;
            Part(face,"Eye",2,i*.112f,.015f,.244f,.047f,.069f,.022f);
            Part(face,"Hair",6,i*.257f,blue?-.05f:.13f,0,.083f,blue ? .53f:.23f,.49f);
        }
        Part(chest,"Tunic",0,0,.17f,0,.625f,.73f,.43f);
        Part(chest,"Belt",2,0,-.02f,0,.68f,.115f,.46f);
        Part(chest,"Buckle",4,0,-.02f,.25f,.145f,.11f,.045f);
        Part(chest,"Cape",1,0,.03f,-.255f,.74f,1.06f,.1f);
        Part(chest,"Mantle",1,0,.455f,0,.96f,.205f,.535f);
        Part(chest,"Clasp",5,0,.4f,.29f,.117f,.117f,.055f,45);
        Part(face,"Face",3,0,0,0,.51f,.52f,.47f);
        Part(face,"Hair",blue?6:2,0,.245f,-.025f,.56f,.15f,.56f);
        if(blue)
        {
            Part(face,"Braid",6,0,-.18f,-.23f,.48f,.91f,.14f);
            Part(face,"Circlet",4,0,.175f,.254f,.56f,.054f,.055f);
            Part(face,"Star",5,0,.17f,.29f,.087f,.087f,.042f,45);
            Part(chest,"Robe",0,0,-.42f,0,.73f,.68f,.49f);
            Part(chest,"Hem",1,0,-.716f,0,.76f,.102f,.52f);
            Part(chest,"Codex",2,-.34f,.08f,.33f,.37f,.47f,.11f,-12);
            Part(chest,"Emboss",5,-.34f,.08f,.4f,.14f,.14f,.03f,45);
        }
        else
        {
            Part(face,"Beard",2,0,-.205f,.195f,.455f,.153f,.12f);
            Part(face,"Ranger hat",6,0,.302f,0,.83f,.097f,.75f,4);
            Part(face,"Crown",1,0,.416f,-.04f,.57f,.19f,.51f,4);
            Part(face,"Feather",4,-.28f,.531f,.087f,.08f,.31f,.08f,29);
            Part(chest,"Map pack",0,0,.21f,-.383f,.55f,.66f,.27f);
            Part(chest,"Strap",2,0,.205f,.241f,.125f,.61f,.043f,-43);
            Part(chest,"Satchel",0,-.315f,-.08f,.226f,.29f,.295f,.21f);
        }
        marker=Joint(transform,"Talk",0,2.58f,0);
        Part(marker,"Quest diamond",5,0,0,0,.18f,.18f,.105f,45);
        Part(marker,"Core",2,0,0,.065f,.074f,.074f,.027f,45);
    }
    void Update()
    {
        if(!keeper) return;
        Vector3 d=keeper.position-transform.position;d.y=0;
        float t=Time.unscaledTime+(blue?1.4f:0);
        if(d.sqrMagnitude<25 && d.sqrMagnitude>.01f)
            transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(d),1-Mathf.Exp(-9*Time.unscaledDeltaTime));
        chest.localPosition=Vector3.up*(.88f+.014f*Mathf.Sin(3*t));
        face.localRotation=Quaternion.Euler((Talking?7:2)*Mathf.Sin(4*t),Talking?0:7*Mathf.Sin(t),0);
        arm.localRotation=Quaternion.Euler(Talking?-60+16*Mathf.Sin(4*t):-9,0,9);
        marker.gameObject.SetActive(!guest && !Talking && d.sqrMagnitude<55);
        marker.localPosition=Vector3.up*((blue?2.39f:2.61f)+.069f*Mathf.Sin(t*3));
        marker.localRotation=Quaternion.Euler(0,t*61,0);
    }
    void OnDestroy(){if(colors!=null) foreach(var m in colors) if(m) Destroy(m);}
}
