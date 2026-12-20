using UnityEngine;

// blade/armor remain the highest owned ranks. A zero selector means best owned,
// also the correct default for existing v2/v3 saves with no selector fields.
public static class KeeperGear
{
    public const int MaxRank=3;
    public static int Owned(NdogProgress p,bool armor)=>armor?p.armor:p.blade;
    public static int Worn(NdogProgress p,bool armor)
    {
        int choice=armor?p.armorChoice:p.bladeChoice;
        return choice==0?Owned(p,armor):choice-1;
    }
    public static bool ValidChoice(int owned,int choice)=>
        owned>=0 && owned<=MaxRank && choice>=0 && choice<=owned+1;
    public static int GoldCost(int rank)=>rank*20;
    public static int MaterialCost(int rank)=>rank*2;
    public static float Attack(float basic,int level,int blade)=>basic+3f*(level-1)+5f*blade;
    public static float Health(float basic,int armor)=>basic+10f*armor;
    public static string Name(bool armor,int rank)
    {
        string part=armor?"Zirah":"Pedang";
        return part+(rank==0?" Penjaga":rank==1?" Tembaga":rank==2?" Baja": " Bara");
    }

    public static bool Prepare(NdogProgress source,bool armor,int rank,out NdogProgress next,out string reason)
    {
        next=null;
        reason="Pilihan tidak tersedia.";
        if(source==null || !source.Valid() || rank<0 || rank>MaxRank) return false;
        int owned=Owned(source,armor);
        if(rank>owned+1) {reason="Tempa tingkat sebelumnya dahulu.";return false;}
        if(rank==Worn(source,armor)) {reason="Sudah terpasang.";return false;}
        bool forge=rank>owned;
        int gold=forge?GoldCost(rank):0;
        int material=forge?MaterialCost(rank):0;
        if(source.gold<gold || source.materials<material)
        {
            reason="Kurang ";
            if(source.gold<gold) reason+=(gold-source.gold)+" Gold";
            if(source.gold<gold && source.materials<material) reason+=" dan ";
            if(source.materials<material) reason+=(material-source.materials)+" Material";
            return false;
        }
        var copy=source.Copy();
        copy.gold-=gold;
        copy.materials-=material;
        int choice=rank>=owned?0:rank+1;
        if(armor)
        {
            copy.armor=Mathf.Max(rank,owned);
            copy.armorChoice=choice;
        }
        else
        {
            copy.blade=Mathf.Max(rank,owned);
            copy.bladeChoice=choice;
        }
        if(!copy.Valid()){reason="Data perlengkapan tidak valid.";return false;}
        reason=forge?"Tempa dan pasang":"Pasang tanpa biaya";
        next=copy;
        return true;
    }

    static Color Dye(int rank,bool armor)
    {
        if(rank==1) return new Color32(203,113,64,255);
        if(rank==2) return new Color32(122,202,235,255);
        if(rank==3) return new Color32(255,144,45,255);
        return armor?new Color(.38f,.51f,.62f):new Color(.75f,.8f,.85f);
    }

    static void Paint(Transform t,Color color)
    {
        if(!t || !t.TryGetComponent<Renderer>(out var r))return;
        var b=new MaterialPropertyBlock();
        r.GetPropertyBlock(b);
        b.SetColor("_BaseColor",color);
        b.SetColor("_Color",color);
        r.SetPropertyBlock(b);
    }

    // Ornament meshes share the Keeper's own cube mesh. No colliders or atlas needed.
    static void Detail(Transform parent,Transform source,string id,Vector3 point,
        Vector3 size,float angle,Color color,bool active)
    {
        if(!parent || !source) return;
        var t=parent.Find(id);
        if(!t && active)
        {
            t=new GameObject(id,typeof(MeshFilter),typeof(MeshRenderer)).transform;
            t.SetParent(parent,false);
            t.gameObject.layer=parent.gameObject.layer;
            t.GetComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
            t.GetComponent<MeshRenderer>().sharedMaterial=source.GetComponent<MeshRenderer>().sharedMaterial;
            t.localPosition=point;
            t.localScale=size;
            t.localRotation=Quaternion.Euler(0,0,angle);
        }
        if(!t) return;
        t.gameObject.SetActive(active);
        if(active) Paint(t,color);
    }

    public static void Dress(Transform hip,int blade,int armor)
    {
        if(!hip) return;
        var sword=hip.Find("Weapon socket/Keeper Sword");
        var chest=hip.Find("Breastplate");
        var trim=new Color32(255,218,127,255);
        var dark=new Color32(63,34,35,255);
        Paint(chest,armor==3?(Color)new Color32(124,45,38,255):Dye(armor,true));
        foreach(Transform node in hip)
            if(node.name=="Pauldron") Paint(node,Dye(armor,true));
        for(int side=-1;side<=1;side+=2)
        {
            Detail(hip,chest,"Pita "+side,new Vector3(.14f*side,.38f,.265f),
                new Vector3(.31f,.055f,.026f),side*24,trim,armor>=1);
            Detail(hip,chest,"Bahu "+side,new Vector3(.39f*side,.595f,0),
                new Vector3(.25f,.052f,.45f),-side*9,trim,armor>=2);
        }
        Detail(hip,chest,"Inti",new Vector3(0,.39f,.297f),new Vector3(.165f,.165f,.045f),45,dark,armor==3);
        Detail(hip,chest,"Bara",new Vector3(0,.39f,.324f),new Vector3(.103f,.103f,.025f),45,trim,armor==3);
        if(!sword)return;
        var edge=sword.Find("Blade");
        Paint(edge,Dye(blade,false));
        if(edge) edge.localScale=new Vector3(.24f+.02f*blade,1.05f,.08f);
        for(int side=-1;side<=1;side+=2)
        {
            Detail(sword,edge,"Ukir "+side,new Vector3(0,.82f,side*.046f),
                new Vector3(.034f,.92f,.013f),0,trim,blade>=1);
            Detail(sword,edge,"Sayap "+side,new Vector3(.215f*side,.36f,0),
                new Vector3(.089f,.255f,.12f),-side*28,trim,blade>=2);
            Detail(sword,edge,"Permata "+side,new Vector3(0,.31f,.09f*side),
                new Vector3(.15f,.15f,.067f),45,dark,blade==3);
            Detail(sword,edge,"Batu "+side,new Vector3(0,.31f,.13f*side),
                new Vector3(.091f,.091f,.025f),45,Dye(3,false),blade==3);
        }
    }
}
