using UnityEngine;

// Both sword combat and Ignis use the same damage target.
public abstract class DungeonEnemy : MonoBehaviour
{
    public abstract HealthSystem Health { get; }
    public virtual void ApplyKnockback(Vector3 direction) { }
}
