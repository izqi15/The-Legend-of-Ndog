using UnityEngine;

// Training is independent of the combat EXP track and evolution.
public static class DragonTraining
{
    public const int Limit=3;
    public static int Rank(NdogProgress p,NdogDragon id)
    {
        if(p==null)return 0;
        return id==NdogDragon.Ignis?p.ignisTraining:id==NdogDragon.Glacius?p.glaciusTraining:
            id==NdogDragon.Voltra?p.voltraTraining:0;
    }
    public static int Level(NdogProgress p,NdogDragon id)=>
        id==NdogDragon.Ignis?p.ignisLevel:id==NdogDragon.Glacius?p.glaciusLevel:p.voltraLevel;
    public static int XP(NdogProgress p,NdogDragon id)=>
        id==NdogDragon.Ignis?p.ignisXP:id==NdogDragon.Glacius?p.glaciusXP:p.voltraXP;
    public static int Cost(int rank)=>rank>=0 && rank<Limit?2*(rank+1):0;
    public static bool Valid(NdogProgress p)
    {
        for(int i=0;i<3;i++)
        {
            var id=(NdogDragon)i;
            int rank=Rank(p,id);
            if(rank<0 || rank>Limit || (rank>0 && !p.Owns(id)))return false;
        }
        return true;
    }

    public static bool Prepare(NdogProgress p,NdogDragon id,int expectedRank,out NdogProgress next,out string message)
    {
        next=null;
        message="Naga ini belum tersedia.";
        if(p==null || !p.Valid() || !p.Owns(id))return false;
        int rank=Rank(p,id);
        if(rank!=expectedRank){message="Tingkat latihan berubah. Periksa kembali.";return false;}
        if(rank>=Limit){message="Latihan sudah maksimal.";return false;}
        int price=Cost(rank);
        if(p.materials<price){message="Perlu "+(price-p.materials)+" Material lagi.";return false;}
        var copy=p.Copy();
        copy.materials-=price;
        if(id==NdogDragon.Ignis)copy.ignisTraining++;
        else if(id==NdogDragon.Glacius)copy.glaciusTraining++;
        else copy.voltraTraining++;
        if(!copy.Valid())return false;
        next=copy;
        message="Latihan "+id+" berhasil. Progres tersimpan.";
        return true;
    }

    public static float HP(int stage,int rank)=>80f+20f*(stage-1)+5f*rank;
    public static float Shot(float basic,int level,int stage,int rank)=>basic+2f*(level-1)+3f*(stage-1)+rank;
    public static float Skill(float basic,int level,int stage,int rank)=>basic+4f*(level-1)+6f*(stage-1)+2f*rank;
    public static float Cooldown(float basic,int stage)=>Mathf.Max(.1f,basic-.5f*(stage-1));
    public static string Form(int stage)=>stage==3?"Ancient":stage==2?"Young":"Baby";
    public static string Ability(NdogDragon id)=>id==NdogDragon.Ignis?"Fire Breath":id==NdogDragon.Glacius?"Frost Wave":"Skyfall";
}
