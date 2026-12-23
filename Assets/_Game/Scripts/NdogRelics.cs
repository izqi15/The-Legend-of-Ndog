using UnityEngine;
using UnityEngine.UI;

// Optional scenery. Level zero denotes Ember Camp. No save fields or input bindings.
[DisallowMultipleComponent]
public sealed class NdogRelics : MonoBehaviour
{
    public enum Kind { Mural, Script, Egg }
    public readonly struct Site
    {
        public readonly Vector3 At;
        public readonly Kind Art;
        public readonly string Line;
        public Site(Vector3 at,Kind art,string line){At=at;Art=art;Line=line;}
    }

    public static Site Locate(int level)
    {
        if(level==0)return new Site(new Vector3(-4.45f,.16f,-10.8f),Kind.Egg,
            "Ada bekas jari kecil di batu. Seseorang pernah mencoba mengerami telur ini dengan kedua tangannya.");
        var map=ChapterOne.For(level);
        int side=(level==1 || level==4 || level==7 || level==8 || level==10 ||
            level==12 || level==13 || level==16 || level==19 || level==20)?-1:1;
        bool far=!map.IsBoss && (level==2 || level==4 || level==7 || level==9 ||
            level==12 || level==14 || level==16 || level==18);
        var center=far?map.NextRoom:new ChapterOne.Point(0,map.CenterZ);
        float offset=map.IsBoss?6.45f:level==3?3.45f:5.36f;
        var at=new Vector3(center.X+side*offset,1.02f,center.Z+map.HalfWidth+.29f);
        Kind kind=level%5==0 || level==1 || level==14?Kind.Mural:
            level==3 || level==6 || level==9 || level==11 || level==17 || level==19?Kind.Egg:Kind.Script;
        return new Site(at,kind,Verse(level));
    }

    static string Verse(int n)
    {
        switch(n)
        {
            case 1:return "Tiga naga menunduk ke arah sebutir telur. Bagian yang paling aus justru cangkangnya.";
            case 2:return "Catatan penambang: Dua belas batang besi. Satu sendok bengkok. Seekor naga yang mengaku tak bersalah.";
            case 3:return "Dua cekungan di sisi telur masih hangat. Ukurannya pas untuk sepasang telapak tangan.";
            case 4:return "Kami meninggalkan satu obor menyala. Si kecil takut gelap, meski ia bisa menyemburkan api.";
            case 5:return "Di bawah jelaga, ujung sayap naga api melindungi telur dari percikan kawah.";
            case 6:return "Ada serpihan es di sela pahatan. Dari dalam batu terdengar dua ketukan pelan.";
            case 7:return "Aku bersiul sekali. Gema menjawab dua kali. Siulan terakhir sedikit sumbang.";
            case 8:return "Untuk siapa pun yang menemukan sarung tanganku, tolong kembalikan. Yang kiri sudah jadi sarang.";
            case 9:return "Goresan cakar kecil mengitari telur. Satu garis panjang meluncur sampai ke tepi batu.";
            case 10:return "Di sayap naga es, tiap sisik memantulkan gambar telur yang sama.";
            case 11:return "Rambut di lenganmu berdiri. Ada garis kilat tipis di sepanjang retakan telur.";
            case 12:return "Kami menghitung jeda antara kilat dan guntur. Pada hitungan ketiga, ada yang bersin.";
            case 13:return "Juru pahat menulis namanya di sini. Petir mencoretnya, lalu menulis lagi dengan huruf yang lebih besar.";
            case 14:return "Tiga ekor saling bertaut. Jika diikuti dari ujungnya, garis itu membentuk satu sarang.";
            case 15:return "Naga petir di mural ini memejamkan mata. Di bawah sayapnya, telur itu tertidur.";
            case 16:return "Kupikir aku berjalan sendirian. Setiap kali berhenti, kudengar tiga pasang sayap ikut berhenti.";
            case 17:return "Pahatan ini nyaris hilang. Hanya bagian yang sering disentuh yang masih berkilau.";
            case 18:return "Jika kau lupa jalan pulang, ingat bunyi kayu yang pecah di api unggun.";
            case 19:return "Di balik ukiran telur ada gambar sederhana. Sebuah tenda, empat mangkuk dan api kecil.";
            case 20:return "Di sela tiga naga tampak sepasang tangan manusia. Rupanya sejak awal ada empat penjaga.";
            default:throw new System.ArgumentOutOfRangeException(nameof(n));
        }
    }

    CampJourney route;
    Transform keeper;
    HealthSystem hp;
    DungeonPuzzleSystem puzzle;
    CanvasGroup note;
    Texture2D art;
    Material pigment;
    Mesh stone;
    Vector3 last;
    Site site;
    float still,light;
    bool camp;

    internal void Place(CampJourney owner,Transform actor)
    {
        if(route || owner.ResumeFinale)return;
        route=owner;
        keeper=actor;
        hp=actor.GetComponent<HealthSystem>();
        puzzle=GetComponent<DungeonPuzzleSystem>();
        camp=owner.InCamp;
        int level=camp?0:owner.Stage.Number;
        site=Locate(level);
        last=actor.position;
        art=Relief.Paint(site.Art,level);
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if(!shader)shader=Shader.Find("Standard");
        if(!shader)return;
        pigment=new Material(shader);
        pigment.SetTexture(pigment.HasProperty("_BaseMap")?"_BaseMap":"_MainTex",art);
        pigment.color=Color.white*.54f;
        if(pigment.HasProperty("_Smoothness"))pigment.SetFloat("_Smoothness",.06f);
        pigment.EnableKeyword("_EMISSION");
        pigment.SetTexture("_EmissionMap",art);
        pigment.SetColor("_EmissionColor",Color.white*.12f);
        var slab=new GameObject("Batu tua",typeof(MeshFilter),typeof(MeshRenderer));
        slab.transform.SetParent(transform,false);
        slab.transform.position=site.At;
        slab.transform.rotation=Quaternion.Euler(camp?90f:12f,0,0);
        slab.transform.localScale=Vector3.one*(camp ? .77f:1f);
        stone=Tablet();
        slab.GetComponent<MeshFilter>().sharedMesh=stone;
        slab.GetComponent<MeshRenderer>().sharedMaterial=pigment;
        slab.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Chamfered stone with a recessed dark edge. The engraved face points south.
    static Mesh Tablet()
    {
        var rim=new[]{new Vector2(-1.36f,.94f),new Vector2(1.36f,.94f),new Vector2(1.6f,.70f),
            new Vector2(1.6f,-.70f),new Vector2(1.36f,-.94f),new Vector2(-1.36f,-.94f),
            new Vector2(-1.6f,-.70f),new Vector2(-1.6f,.70f)};
        var v=new Vector3[18];var uv=new Vector2[18];var ix=new int[96];
        v[17]=Vector3.forward*.43f;
        uv[16]=new Vector2(.5f,.5f);
        int p=0;
        for(int i=0;i<8;i++)
        {
            var a=rim[i];int j=(i+1)%8;
            v[i]=new Vector3(a.x,a.y,0);
            v[8+i]=new Vector3(a.x*1.09f,a.y*1.1f,.43f);
            uv[i]=new Vector2(.5f+a.x/3.2f,.5f+a.y/1.88f);
            ix[p++]=16;ix[p++]=i;ix[p++]=j;
            ix[p++]=17;ix[p++]=8+j;ix[p++]=8+i;
            ix[p++]=j;ix[p++]=i;ix[p++]=8+i;
            ix[p++]=j;ix[p++]=8+i;ix[p++]=8+j;
        }
        var mesh=new Mesh{name="Prasasti"};
        mesh.vertices=v;mesh.uv=uv;mesh.triangles=ix;mesh.RecalculateNormals();
        return mesh;
    }

    void LateUpdate()
    {
        if(!keeper || !pigment || !route || !hp){Hide();return;}
        var pos=keeper.position;
        bool calm=(pos-last).sqrMagnitude<.000025f;
        last=pos;
        if(!route.CanReadRelic || hp.IsDead || pos.y<-.15f || pos.y>.38f ||
            (puzzle && (puzzle.LevelCompleted || puzzle.InVictoryShot)))
        {Hide();return;}
        Vector3 d=pos-site.At;d.y=0;
        float range=camp?2.3f:3.15f;
        bool near=d.sqrMagnitude<range*range;
        if(near || light>0)
        {
            light=Mathf.MoveTowards(light,near?1f:0f,Time.deltaTime*2.6f);
            pigment.SetColor("_EmissionColor",Color.white*(.12f+light*(.64f+.09f*Mathf.Sin(Time.time*3))));
        }
        still=near && calm ? still+Time.deltaTime:0;
        bool read=still>.42f;
        if(read && !note)MakeNote();
        if(note && (read || note.alpha>0))
        {
            note.alpha=Mathf.MoveTowards(note.alpha,read?1:0,Time.deltaTime*5);
            note.gameObject.SetActive(note.alpha>0);
        }
    }
    void OnDisable()=>Hide();
    void Hide()
    {
        still=0;
        if(note && note.alpha>0){note.alpha=0;note.gameObject.SetActive(false);}
    }

    static RectTransform Rect(Transform parent,float x,float y,float w,float h)
    {
        var t=new GameObject("Ukiran",typeof(RectTransform)).GetComponent<RectTransform>();
        t.SetParent(parent,false);t.sizeDelta=new Vector2(w,h);t.anchoredPosition=new Vector2(x,y);
        return t;
    }
    static void Words(Transform parent,string value,int size,int y,int height,Color color)
    {
        var text=Rect(parent,93,y,390,height).gameObject.AddComponent<Text>();
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize=size;text.color=color;text.text=value;
        text.resizeTextForBestFit=true;text.resizeTextMinSize=15;text.resizeTextMaxSize=size;
        text.alignment=TextAnchor.MiddleLeft;text.raycastTarget=false;
    }
    void MakeNote()
    {
        var go=new GameObject("Jejak lama",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(CanvasGroup));
        go.transform.SetParent(transform,false);
        var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=112;
        var scale=go.GetComponent<CanvasScaler>();
        scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new Vector2(1280,720);
        scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        note=go.GetComponent<CanvasGroup>();note.blocksRaycasts=false;note.interactable=false;note.alpha=0;
        var border=Rect(go.transform,0,-167,620,146);
        border.gameObject.AddComponent<Image>().color=new Color(.81f,.62f,.35f,.95f);
        var panel=Rect(border,0,0,616,142);
        panel.gameObject.AddComponent<Image>().color=new Color(.045f,.055f,.092f,.985f);
        Rect(panel,-205,0,184,108).gameObject.AddComponent<RawImage>().texture=art;
        Words(panel,site.Art==Kind.Mural?"MURAL TIGA NAGA":site.Art==Kind.Egg?"PAHATAN TELUR KUNO":"TULISAN DI DINDING",
            18,45,28,new Color(1f,.79f,.42f));
        Words(panel,site.Line,21,-15,90,new Color(1f,.95f,.83f));
    }

    void OnDestroy()
    {
        if(stone)Destroy(stone);
        if(art)Destroy(art);
        if(pigment)Destroy(pigment);
    }

    // Pixel inlay generated once per scene. Each design has a local deterministic seed.
#if UNITY_EDITOR
    public static Texture2D Preview(int level)=>Relief.Paint(Locate(level).Art,level);
#endif
    sealed class Relief
    {
        const int W=192,H=112,Gold=0xe4ad5d,Light=0xffe5a1,Dark=0x141523;
        readonly Color32[] pixels=new Color32[W*H];
        static Color32 Ink(int v)=>new Color32((byte)(v>>16),(byte)(v>>8),(byte)v,255);
        void Dot(int x,int y,int c)
        {
            if(x>=0 && y>=0 && x<W && y<H)pixels[y*W+x]=Ink(c);
        }
        void Stroke(int x,int y,int a,int b,int c,int w=1)
        {
            int n=Mathf.Max(1,Mathf.Max(Mathf.Abs(a-x),Mathf.Abs(b-y)));
            for(int i=0;i<=n;i++)
            {
                int u=x+(a-x)*i/n,v=y+(b-y)*i/n;
                for(int j=0;j<w;j++)for(int k=0;k<w;k++)Dot(u+j,v+k,c);
            }
        }
        void Ring(int x,int y,int r,int c)
        {
            for(int i=0;i<360;i++)
            {
                float q=i*Mathf.Deg2Rad;
                Dot(x+Mathf.RoundToInt(Mathf.Cos(q)*r),y+Mathf.RoundToInt(Mathf.Sin(q)*r),c);
            }
        }
        void Star(int x,int y,int s,int c)
        {
            Stroke(x-s,y,x+s,y,c);Stroke(x,y-s-1,x,y+s+1,c);
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)Dot(x+i,y+j,c);
        }
        void Egg(int x,int y,int r)
        {
            for(int j=-r;j<=r;j++)
            {
                float t=(float)j/r;
                int w=Mathf.RoundToInt(r*.73f*Mathf.Sqrt(1-t*t)*(1-.22f*t));
                for(int i=-w;i<=w;i++)
                {
                    int m=Mathf.Abs(i);
                    int c=i<-.32f*r?0xffcf65:i<.25f*r?0xec862e:0xa74222;
                    if(Mathf.Abs(j+m/2)<r*.135f || Mathf.Abs(j+r*.5f)<r*.075f)c=0x81243d;
                    if(i<0 && j>0 && Mathf.Abs(i+w-4)<2 && t<.78f)c=Light;
                    Dot(x+i,y+j,m==w?Light:c);
                }
            }
            Star(x,y,3,Light);
        }
        void Wyrm(int x,int y,int sign,int main,int pale,int deep)
        {
            // Folded wing, curved neck, swept horns, eye and muzzle.
            void L(int a,int b,int d,int e,int c,int w=1)=>Stroke(x+a*sign,y+b,x+d*sign,y+e,c,w);
            for(int i=0;i<3;i++)
            {
                int u=-31+6*i,v=15-i*8;
                for(int k=0;k<9;k++)L(-5,-12,u+2*k,v-k*2,deep,2);
                L(-6,-12,u,v,main,2);L(u,v,u+11,v-5,pale);
            }
            L(-1,-9,-11,-20,deep,6);L(-11,-20,1,-26,deep,5);
            L(1,-26,17,-27,main,3);L(17,-27,26,-21,pale,2);
            L(-10,-17,-2,1,main,8);L(-9,-19,0,-24,main,5);
            L(-1,-14,4,-3,pale,3);
            L(0,3,-18,16,main,4);L(-18,16,-6,11,pale,2);
            L(3,7,-7,20,pale,3);L(-7,20,0,15,main,2);
            L(1,0,10,1,main,8);L(7,-2,18,-6,main,6);
            L(8,-5,17,-8,pale,2);L(2,7,10,6,pale,2);
            L(5,4,11,1,Dark,3);L(8,3,9,2,Light,2);L(18,-3,19,-3,Dark,2);
            L(-5,2,-13,4,main,2);L(-6,-3,-14,-2,main,2);
        }
        void Draw(Kind kind,int n)
        {
            var rng=new System.Random(826+n);
            int[] stone={0x242438,0x26263b,0x2c2b41,0x222335,0x292940};
            for(int j=0;j<H;j++)for(int i=0;i<W;i++)
                Dot(i,j,i<3 || j<3 || i>=W-3 || j>=H-3?Dark:stone[rng.Next(stone.Length)]);
            for(int i=0;i<2;i++)
            {
                int k=6+3*i,c=i==0?0xb68049:0x705034;
                Stroke(19,k,172,k,c);Stroke(19,111-k,172,111-k,c);
                Stroke(k,17,k,94,c);Stroke(191-k,17,191-k,94,c);
                for(int s=0;s<2;s++)for(int q=0;q<2;q++)
                    Stroke(s==0?k:191-k,q==0?17:94,s==0?19:172,q==0?k:111-k,c);
            }
            for(int i=0;i<29;i++)Star(rng.Next(16,176),rng.Next(16,96),1,0x866745);
            if(kind==Kind.Mural)
            {
                Ring(96,54,42,0x966a42);Ring(96,54,39,0x594535);
                Wyrm(48,53,1,0xf06435,0xffc456,0x9c3535);
                Wyrm(143,53,-1,0x45cbe3,0xcdffff,0x33668e);
                Wyrm(91,78,1,0xffc539,0xfff1a8,0x9156a6);
                Egg(96,34,16);
            }
            else if(kind==Kind.Egg)
            {
                Ring(96,55,39,Gold);Ring(96,55,36,0x94643c);
                for(int side=-1;side<=1;side+=2)
                {
                    for(int j=0;j<5;j++)
                    {
                        int x=96+side*(66-j*5);
                        Stroke(x,54-j*6,x+side*9,66-j*7,Gold,2);
                        Stroke(x,54-j*6,x+side*2,65-j*7,0x916b48,2);
                    }
                    Star(96+side*46,76,4,Light);
                }
                Egg(96,54,28);
            }
            else
            {
                int tint=n<=5?0xf88b50:n<=10?0x8fedef:n<=15?0xffdc64:0xde9cff;
                Star(96,88,6,tint);
                Stroke(38,88,84,88,Gold);Stroke(108,88,154,88,Gold);
                for(int row=0;row<3;row++)
                for(int i=0;i<11;i++)
                {
                    int x=24+i*14,y=62-row*20,v=rng.Next(1,16);
                    Stroke(x+4,y,x+4,y+12,tint,2);
                    for(int k=0;k<4;k++)
                        if((v&(1<<k))!=0)Stroke(x+4,y+6,x+(k%2)*9,y+(k<2?12:0),tint,2);
                }
            }
            for(int i=0;i<4;i++)Star(i%2==0?17:174,i<2?17:94,2,Gold);
        }
        public static Texture2D Paint(Kind kind,int n)
        {
            var relief=new Relief();
            relief.Draw(kind,n);
            var t=new Texture2D(W,H,TextureFormat.RGBA32,false);
            t.name="Ukiran batu";t.filterMode=FilterMode.Point;t.wrapMode=TextureWrapMode.Clamp;
            t.SetPixels32(relief.pixels);t.Apply(false,true);
            return t;
        }
    }
}
