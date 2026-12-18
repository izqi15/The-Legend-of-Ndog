using UnityEngine;
using System.Collections.Generic;

// The controller remains the only collider. Art can be replaced without moving the player root.
public sealed class KeeperModel : MonoBehaviour
{
    private Transform hip, cloak, hand;
    private readonly Transform[] legs = new Transform[2];
    private readonly Transform[] knees = new Transform[2];
    private readonly List<Material> materials = new List<Material>();
    private float stride, amount;

    private Material Dye(Color color)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = color;
        m.SetFloat("_Smoothness",.26f);
        materials.Add(m);
        return m;
    }

    private static Transform Joint(Transform parent,string label,Vector3 position)
    {
        var node = new GameObject(label).transform;
        node.SetParent(parent,false);
        node.localPosition = position;
        return node;
    }

    private static Transform Piece(Transform parent, string label, Material mat, Vector3 at,
        Vector3 size, PrimitiveType shape=PrimitiveType.Cube)
    {
        var part = GameObject.CreatePrimitive(shape);
        part.name = label;
        var hit = part.GetComponent<Collider>();
        hit.enabled = false;
        Destroy(hit);
        part.transform.SetParent(parent,false);
        part.transform.localPosition = at;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = mat;
        return part.transform;
    }

    public Transform SwordHand => hand;
    public void Build()
    {
        var coat = Dye(new Color(.055f,.21f,.34f));
        var leather = Dye(new Color(.18f,.09f,.06f));
        var iron = Dye(new Color(.38f,.51f,.62f));
        var gold = Dye(new Color(.99f,.65f,.16f));
        var cloth = Dye(new Color(.04f,.59f,.65f));
        var face = Dye(new Color(.88f,.56f,.34f));
        var hair = Dye(new Color(.11f,.065f,.06f));
        hip = Joint(transform,"Keeper",Vector3.up*.79f);
        Piece(hip,"Tunic",coat,new Vector3(0,.23f,0),new Vector3(.57f,.65f,.4f));
        Piece(hip,"Breastplate",iron,new Vector3(0,.39f,.045f),new Vector3(.62f,.38f,.42f));
        Piece(hip,"Belt",leather,new Vector3(0,.07f,0),new Vector3(.62f,.12f,.43f));
        Piece(hip,"Clasp",gold,new Vector3(0,.07f,.22f),new Vector3(.13f,.12f,.045f));
        Piece(hip,"Head",face,new Vector3(0,.87f,0),new Vector3(.48f,.5f,.44f));
        Piece(hip,"Hair",hair,new Vector3(0,1.08f,-.03f),new Vector3(.55f,.2f,.53f));
        Piece(hip,"Hair",hair,new Vector3(0,.92f,-.18f),new Vector3(.54f,.32f,.19f));
        Piece(hip,"Scarf",cloth,new Vector3(0,.62f,0),new Vector3(.62f,.14f,.5f));
        cloak = Joint(hip,"Mantle",new Vector3(0,.55f,-.23f));
        Piece(cloak,"Cape",cloth,new Vector3(0,-.49f,0),new Vector3(.64f,.97f,.055f));
        Piece(cloak,"Hem",gold,new Vector3(0,-.92f,0),new Vector3(.66f,.055f,.065f));
        Piece(cloak,"Sigil",gold,new Vector3(0,-.41f,-.035f),new Vector3(.22f,.22f,.025f)).localRotation =
            Quaternion.Euler(0,0,45);
        for (int i=0;i<2;i++)
        {
            float side = i*2-1;
            Piece(hip,"Eye",hair,new Vector3(side*.106f,.87f,.223f),new Vector3(.043f,.075f,.02f));
            Piece(hip,"Pauldron",iron,new Vector3(side*.385f,.46f,0),new Vector3(.24f,.24f,.42f));
            Piece(hip,"Sleeve",coat,new Vector3(side*.39f,.24f,.016f),new Vector3(.19f,.29f,.24f));
            var grip=Piece(hip,"Gauntlet",leather,new Vector3(side*.4f,.102f,.18f),new Vector3(.19f,.22f,.34f));
            if (i==1) hand = Joint(hip,"Weapon socket",grip.localPosition+Vector3.forward*.14f);
            legs[i] = Joint(hip,"Thigh",new Vector3(side*.166f,0,0));
            Piece(legs[i],"Trousers",coat,Vector3.down*.195f,new Vector3(.229f,.39f,.255f));
            knees[i] = Joint(legs[i],"Knee",Vector3.down*.39f);
            Piece(knees[i],"Boot",leather,Vector3.down*.19f,new Vector3(.24f,.38f,.26f));
            Piece(knees[i],"Toe",leather,new Vector3(0,-.32f,.07f),new Vector3(.25f,.15f,.36f));
        }
        Pose(0,false,true);
    }

    public void Pose(float speed,bool dodge,bool grounded)
    {
        float dt = Time.deltaTime;
        amount = Mathf.MoveTowards(amount,Mathf.Clamp01(speed/3f),dt*9);
        stride += Mathf.Min(speed,6f)*dt*2.8f;
        hip.localPosition = Vector3.up*(.79f+(dodge ? -.12f : .035f*Mathf.Abs(Mathf.Sin(stride))*amount));
        hip.localRotation = Quaternion.Euler(dodge ? 27 : 6*amount,0,0);
        cloak.localRotation = Quaternion.Euler(12+amount*30+Mathf.Sin(Time.time*4)*4,0,0);
        for(int i=0;i<2;i++)
        {
            float t = stride+i*Mathf.PI;
            float swing = grounded ? Mathf.Sin(t)*amount*32 : (i==0 ? 34 : -26);
            float bend = grounded ? Mathf.Max(0,Mathf.Cos(t))*amount*36 : 40;
            legs[i].localRotation = Quaternion.Euler(swing-bend*.5f,0,0);
            knees[i].localRotation = Quaternion.Euler(bend,0,0);
        }
    }

    private void OnDestroy()
    {
        foreach(var m in materials) Destroy(m);
    }
}
