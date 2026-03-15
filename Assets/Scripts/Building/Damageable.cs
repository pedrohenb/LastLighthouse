using UnityEngine;
using System;

public class Damageable : MonoBehaviour
{
    [SerializeField] float maxHP = 100f;

    float currentHP;

    public float MaxHP => maxHP;
    public float CurrentHP => currentHP;
    public float HPRatio => maxHP > 0 ? currentHP / maxHP : 0f;
    public bool IsAlive => currentHP > 0f;

    public event Action<float> OnDamaged;
    public event Action<float> OnHealed;
    public event Action OnDied;

    void Awake()
    {
        currentHP = maxHP;
    }

    public void Init(float hp)
    {
        maxHP = hp;
        currentHP = hp;
    }

    public void TakeDamage(float amount)
    {
        if (!IsAlive || amount <= 0) return;
        currentHP = Mathf.Max(0, currentHP - amount);
        OnDamaged?.Invoke(amount);
        if (currentHP <= 0) OnDied?.Invoke();
    }

    public void Heal(float amount)
    {
        if (!IsAlive || amount <= 0) return;
        float before = currentHP;
        currentHP = Mathf.Min(currentHP + amount, maxHP);
        if (currentHP > before) OnHealed?.Invoke(currentHP - before);
    }

    public void FullHeal() => currentHP = maxHP;
}
