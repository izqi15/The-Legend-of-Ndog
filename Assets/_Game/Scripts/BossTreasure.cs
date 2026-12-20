using UnityEngine;

public sealed class BossTreasure : MonoBehaviour
{
    StormArt art;
    Transform marker;
    public static Transform Build(Transform world,ChapterOne stage,Vector3 fallen,Vector3 keeper)
    {
        var t=new GameObject("Peti "+stage.Name).transform;
        t.SetParent(world,false);
        Vector3 at=world.InverseTransformPoint(fallen);
        Vector3 target=world.InverseTransformPoint(keeper);
        target.y=at.y=0;
        at=Vector3.MoveTowards(at,target,1.2f);
        // Inset the eight sides of the arena and leave the gate apron clear.
        float x=Mathf.Clamp(at.x,-13,13);
        float z=Mathf.Clamp(at.z-stage.CenterZ,-13,8);
        float k=20/Mathf.Max(20,Mathf.Abs(x)+Mathf.Abs(z));
        t.localPosition=new Vector3(x*k,.035f,stage.CenterZ+z*k);
        Transform floor=world.Find(stage.RootName+"/"+ChapterOne.Arena);
        if(floor && floor.TryGetComponent<MeshCollider>(out var mesh) &&
            mesh.Raycast(new Ray(t.position+Vector3.up*4,Vector3.down),out var hit,8))
            t.position=hit.point+Vector3.up*.035f;
        t.gameObject.AddComponent<BossTreasure>().Make(stage.Number);
        return t;
    }

    void Make(int level)
    {
        art=new StormArt();
        var gem=level==5?art.ember:level==10?art.frost:level==15?art.gold:art.violet;
        art.Shape(transform,"Peti",new Vector3(0,.34f,0),new Vector3(1.42f,.64f,.92f),art.stone);
        art.Shape(transform,"Tutup",new Vector3(0,.76f,0),new Vector3(1.46f,.26f,.96f),art.slate);
        for(int side=-1;side<=1;side+=2)
        {
            art.Shape(transform,"Pengikat",new Vector3(.51f*side,.48f,0),new Vector3(.13f,.9f,1),art.brass);
            art.Shape(transform,"Garis emas",new Vector3(0,.62f,.49f*side),new Vector3(1.44f,.06f,.05f),art.gold);
            art.Shape(transform,"Kunci",new Vector3(0,.55f,.53f*side),new Vector3(.32f,.32f,.11f),art.brass,PrimitiveType.Cube,45);
            art.Shape(transform,"Segel",new Vector3(0,.55f,.60f*side),new Vector3(.18f,.18f,.08f),gem,PrimitiveType.Cube,45);
        }
        marker=art.Pivot(transform,"Penanda",Vector3.up*1.8f);
        art.Shape(marker,"Bingkai",Vector3.zero,new Vector3(.53f,.53f,.1f),art.gold,PrimitiveType.Cube,45);
        art.Shape(marker,"Kristal",Vector3.zero,new Vector3(.34f,.34f,.15f),gem,PrimitiveType.Cube,45);
        art.Shape(marker,"Cahaya",Vector3.up*.63f,Vector3.one*.13f,art.light,PrimitiveType.Sphere);
    }

    void Update()
    {
        marker.localPosition=Vector3.up*(1.8f+.14f*Mathf.Sin(Time.time*3));
        marker.localRotation=Quaternion.Euler(0,Time.time*76,0);
    }

    void OnDestroy()=>art?.Dispose();
}
