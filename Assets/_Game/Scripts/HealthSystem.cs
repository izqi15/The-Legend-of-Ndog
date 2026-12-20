
using UnityEngine;
using System;

[DisallowMultipleComponent]
public class HealthSystem : MonoBehaviour
{
    public float MaxHealth { get; private set; } = 100f;
    public float CurrentHealth { get; private set; } = 100f;

    public bool IsDead => CurrentHealth <= 0f;

    public bool IsInvulnerable { get; set; }

    public float HealthPercent =>
        CurrentHealth / Mathf.Max(1f, MaxHealth);

    public event Action<HealthSystem> OnDeath;
    public event Action<float> OnDamaged;

    public void Initialize(float maxHealth)
    {
        MaxHealth = Mathf.Max(1f, maxHealth);
        CurrentHealth = MaxHealth;
        IsInvulnerable = false;
    }

    // Changing the maximum must not register a hit or revive a resting dragon.
    public void ResizeKeepingPercent(float maximum)
    {
        float fraction = Mathf.Clamp01(HealthPercent);
        MaxHealth = Mathf.Max(1f, maximum);
        CurrentHealth = MaxHealth * fraction;
    }

    public bool TakeDamage(float damage)
    {
        if (IsDead || IsInvulnerable || damage <= 0f)
            return false;

        float actualDamage =
            Mathf.Min(CurrentHealth, damage);

        CurrentHealth = Mathf.Max(
            0f,
            CurrentHealth - damage
        );

        OnDamaged?.Invoke(actualDamage);

        if (IsDead)
            OnDeath?.Invoke(this);

        return true;
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        CurrentHealth = Mathf.Min(
            MaxHealth,
            CurrentHealth + amount
        );
    }
}