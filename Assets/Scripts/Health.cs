using System;
using UnityEngine;

// Shared hit-points component for the player and every enemy.
// Pure data + events: visuals, loot and pooling react through the events,
// so this class never needs to know who owns it.
public class Health : MonoBehaviour
{
    public float maxHp = 100f;

    public float CurrentHp { get; private set; }
    public bool IsAlive => CurrentHp > 0f;

    public event Action<float> OnDamaged;
    public event Action OnDied;

    void Awake()
    {
        CurrentHp = maxHp;
    }

    // Used when a pooled enemy is recycled into a fresh spawn.
    public void ResetHealth()
    {
        CurrentHp = maxHp;
    }

    public void TakeDamage(float amount)
    {
        if (!IsAlive || amount <= 0f) return;
        CurrentHp = Mathf.Max(0f, CurrentHp - amount);
        OnDamaged?.Invoke(amount);
        if (CurrentHp <= 0f)
            OnDied?.Invoke();
    }
}
