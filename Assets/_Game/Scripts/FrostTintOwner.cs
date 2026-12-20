using UnityEngine;
public sealed class FrostTintOwner : MonoBehaviour
{
    public Material Tint;
    void OnDestroy() { if(Tint) Destroy(Tint); }
}
