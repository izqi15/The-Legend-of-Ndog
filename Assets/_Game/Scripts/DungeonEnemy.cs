using UnityEngine;

// Both sword combat and Ignis use the same damage target.
public abstract class DungeonEnemy : MonoBehaviour
{
    public const float FrostDuration=.8f;
    public const float FrostSpeed=.4f;
    private float frostUntil;
    private LineRenderer frost;
    private Material frostMat;
    public float MoveFactor => Time.time < frostUntil ? FrostSpeed : 1f;

    public void Chill(Material source)
    {
        if(!Health || Health.IsDead) return;
        frostUntil=Time.time+FrostDuration;
        if(!frost && source)
        {
            frost=new GameObject("Glacius | Slow").AddComponent<LineRenderer>();
            frost.transform.SetParent(transform,false);
            frost.useWorldSpace=false;
            frost.loop=true;
            frost.positionCount=32;
            frost.widthMultiplier=.055f;
            frostMat=new Material(source);
            frostMat.color=new Color(.14f,.85f,1f);
            if(frostMat.HasProperty("_EmissionColor"))
                frostMat.SetColor("_EmissionColor",new Color(.05f,1.7f,3f));
            frost.sharedMaterial=frostMat;
            frost.gameObject.AddComponent<FrostTintOwner>().Tint=frostMat;
            float r=this is GoblinAI ? .67f:1.65f;
            for(int i=0;i<32;i++)
            {
                float a=i*Mathf.PI/16;
                frost.SetPosition(i,new Vector3(r*Mathf.Cos(a),.27f+.14f*Mathf.Sin(3*a),r*Mathf.Sin(a)));
            }
        }
        if(frost) StartCoroutine(ShowChill());
    }
    private System.Collections.IEnumerator ShowChill()
    {
        frost.enabled=true;
        while(frost && Health && !Health.IsDead && Time.time<frostUntil)
        {
            frost.transform.localRotation=Quaternion.Euler(0,Time.time*260,0);
            yield return null;
        }
        if(frost) frost.enabled=false;
    }

    public abstract HealthSystem Health { get; }
    public virtual void ApplyKnockback(Vector3 direction) { }
}