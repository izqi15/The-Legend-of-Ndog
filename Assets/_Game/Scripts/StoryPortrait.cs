using UnityEngine;
using UnityEngine.UI;

// Geometric busts built directly in the UI mesh, without an additional camera.
public sealed class StoryPortrait : MaskableGraphic
{
    Voice person;
    public void Show(Voice who){person=who;SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var rect=GetPixelAdjustedRect();
        float s=Mathf.Min(rect.width,rect.height)/100;
        bool e=person==Voice.Elara,a=person==Voice.Arven;
        int trim=e?0xDCF4FF:a?0x56AB73:0xF49D30, coat=e?0x3460AE:a?0x76412B:0x196582;
        int ink=0x221B30, skin=e?0xFFCA9F:0xE79B66, hair=e?0xDCEAFF:0x39242A;
        void Poly(int c,params float[] xy)
        {
            int start=vh.currentVertCount;
            var col=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            for(int i=0;i<xy.Length;i+=2)
            {
                Vector2 pt=rect.center+new Vector2(xy[i]-50,xy[i+1]-50)*s;
                vh.AddVert(pt,col,Vector2.zero);
                if(i>=4) vh.AddTriangle(start,start+i/2-1,start+i/2);
            }
        }
        void Box(int c,int x,int y,int w,int h)=>Poly(c,x,y,x,y+h,x+w,y+h,x+w,y);
        Poly(e?0x1E4663:a?0x214638:0x65302D,50,99,97,52,50,5,3,52);
        Poly(ink,11,5,16,25,50,42,84,25,89,5);
        Poly(coat,15,7,20,24,50,37,80,24,85,7);
        if(e) Poly(0x90B6DB,20,21,25,72,52,87,78,68,82,20);
        Poly(skin,28,66,52,82,74,65,72,43,53,29,31,41);
        Poly(e?0xE7A57E:0xB96142,28,67,38,61,38,42,51,30,31,41);
        Poly(hair,23,57,25,75,42,86,62,84,78,73,78,58,61,67,38,62);
        Box(ink,41,49,4,6);Box(ink,61,49,4,6);
        Box(hair,38,57,10,2);Box(hair,59,57,9,2);
        Box(0x914432,49,40,10,2);
        if(a)
        {
            Poly(hair,31,47,43,38,61,36,72,44,67,33,53,26,35,34);
            Poly(0x3B9469,19,71,31,89,62,92,78,72);
            Poly(0x18553E,8,65,28,74,79,76,91,69);
            Poly(0xFFD076,24,75,19,97,28,91,29,76);
        }
        else if(e)
        {
            Box(0xFFBC52,27,65,48,3);
            Poly(0x47EFFF,53,73,59,67,53,60,47,67);
            Poly(0xECFAFF,23,37,25,72,37,75,32,28);
        }
        else
        {
            Poly(hair,24,48,18,74,33,70,45,78,30,55);
            Poly(hair,52,81,74,82,82,63,66,67,59,59);
        }
        Poly(trim,18,28,33,34,55,24,72,34,83,27,53,12);
        Poly(0xFFB840,53,32,60,25,53,18,46,25);
        Poly(e?0x1C87DE:ink,53,29,57,25,53,21,49,25);
    }
}
