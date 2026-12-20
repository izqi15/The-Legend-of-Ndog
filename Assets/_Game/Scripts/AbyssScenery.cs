using UnityEngine;

// Decorative meshes share the current dungeon's material lifetime.
public sealed class AbyssScenery : MonoBehaviour
{
    readonly Transform[] shards=new Transform[42];
    readonly Vector3[] anchors=new Vector3[42];
    Material vein;
    float age;

    internal void Build(Transform world,ChapterOne stage,StormArt art)
    {
        vein=art.Make(new Color(.95f,.016f,.15f),2);
        art.brass.color=new Color(.44f,.17f,.25f);
        art.slate.color=new Color(.29f,.19f,.29f);
        art.violet.SetColor("_EmissionColor",new Color(1.5f,.016f,.35f));
        var black=art.Make(new Color(.072f,.045f,.105f));
        var sky=art.Pivot(world,"Inverted cathedral",Vector3.zero);
        var rng=new System.Random(107*stage.Number);
        for(int i=0;i<shards.Length;i++)
        {
            float angle=i*2.4f;
            Vector3 center=stage.IsBoss ? new Vector3(0,0,10) :
                i%3==0 ? new Vector3(0,0,6) :
                i%3==1 && stage.Triple ? new Vector3(stage.Spire.X,0,stage.Spire.Z) :
                new Vector3(stage.NextRoom.X,0,stage.NextRoom.Z);
            float radius=(stage.IsBoss?17.5f:13.6f)+(float)rng.NextDouble()*6;
            var at=center+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
            float h=1.4f+(float)rng.NextDouble()*5;
            if(at.z<center.z || !stage.IsBoss) h=-1.8f;
            if(i%2==0)
            {
                art.Shape(sky,"Spires",at+Vector3.up*(h-5),new Vector3(1.4f,10,1.5f),black,PrimitiveType.Cube,7);
                art.Shape(sky,"Fracture",at+Vector3.up*h,new Vector3(1.45f,.15f,1.55f),vein);
            }
            anchors[i]=at+Vector3.up*(h+1);
            shards[i]=art.Shape(sky,"Ash",anchors[i],new Vector3(.18f,.49f,.18f),i%3==0?art.violet:vein);
        }
        int rooms=stage.IsBoss?1:stage.Triple?3:2;
        for(int i=0;i<rooms;i++)
        {
            Vector3 center=i==0?new Vector3(0,0,stage.CenterZ):i==1?
                new Vector3(stage.NextRoom.X,0,stage.NextRoom.Z):new Vector3(stage.Spire.X,0,stage.Spire.Z);
            float r=stage.HalfWidth;
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 p=center+new Vector3(side*(r-.7f),0,r-1);
                art.Shape(sky,"Thorn",p+Vector3.up*2,new Vector3(.8f,6,.86f),black,PrimitiveType.Cube,-side*14);
                art.Shape(sky,"Seal",p+new Vector3(0,2,-.47f),new Vector3(.54f,.54f,.12f),vein,PrimitiveType.Cube,45);
                for(int k=0;k<3;k++)
                    art.Shape(sky,"Broken stair",p+new Vector3(side*k,.45f*k,0),
                        new Vector3(1.08f,1.3f+k,1.2f),art.slate);
            }
        }
    }
    void Update()
    {
        if(!vein) return;
        age+=Time.deltaTime;
        vein.SetColor("_EmissionColor",new Color(1,.013f,.15f)*(1.45f+.5f*Mathf.Sin(age*2)));
        for(int i=0;i<shards.Length;i++)
        {
            var s=shards[i];
            if(!s) continue;
            s.localPosition=anchors[i]+Vector3.up*(.61f*Mathf.Sin(i+age));
            s.localRotation=Quaternion.Euler(22,age*38+i*52,45);
        }
    }
}
