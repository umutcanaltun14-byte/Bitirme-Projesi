using System;
using UnityEngine;

public class HealthComponent : MonoBehaviour
{
    public string displayName = "Oyuncu";
    public int maxHealth = 100;

    [HideInInspector] public int currentHealth;
    [HideInInspector] public float damageMultiplier = 1f;

    public event Action<HealthComponent> OnDied;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int amount)
    {
        if (currentHealth <= 0 || amount <= 0) return;

        int finalAmount = Mathf.Max(1, Mathf.RoundToInt(amount * Mathf.Clamp01(damageMultiplier)));
        currentHealth = Mathf.Max(0, currentHealth - finalAmount);
        if (currentHealth <= 0)
        {
            OnDied?.Invoke(this);
        }
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
    }

    public int Heal(int amount)
    {
        if (currentHealth <= 0 || amount <= 0 || currentHealth >= maxHealth) return 0;
        int before = currentHealth;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        return currentHealth - before;
    }
}
