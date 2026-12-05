using System;
using UnityEngine;

/// <summary>
/// Health for anything that can be hit: player, bots, boss and paint barrels.
/// Other scripts listen to the events (OnDamaged, OnDied) instead of checking every frame.
/// </summary>
public class Health : MonoBehaviour
{
    public Team team = Team.Enemy;
    public float maxHealth = 100f;
    public float headHeight = 0f;     // hits above this height (from the feet) are HEADSHOTS (0 = no head)

    public float Current { get; private set; }
    public bool IsDead => Current <= 0f;
    public float Percent => Current / maxHealth;

    public event Action<float> OnDamaged;   // amount
    public event Action OnHealed;
    public event Action OnDied;

    void Awake() { Current = maxHealth; }

    /// Used by spawners to change health after the object is created.
    public void SetMax(float value)
    {
        maxHealth = value;
        Current = value;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;
        Current = Mathf.Max(0f, Current - amount);
        OnDamaged?.Invoke(amount);
        if (Current <= 0f) OnDied?.Invoke();
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(maxHealth, Current + amount);
        OnHealed?.Invoke();
    }
}
