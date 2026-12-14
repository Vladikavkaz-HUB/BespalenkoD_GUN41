using System;
using UnityEngine;

public sealed class Damageable : MonoBehaviour
{
    [SerializeField, Min(1)] private int _maximumHealth = 100;

    public event Action<int> HealthChanged;

    public int Health { get; private set; }

    private void OnEnable() => Health = _maximumHealth;

    public bool RestoreHealth(int amount)
    {
        if (Health == 0 || Health >= _maximumHealth || amount <= 0)
            return false;

        Health = Mathf.Min(_maximumHealth, Health + amount);
        HealthChanged?.Invoke(Health);
        return true;
    }

    public bool ApplyDamage(int damage)
    {
        if (Health == 0 || damage <= 0)
            return false;

        Health = Mathf.Max(0, Health - damage);
        HealthChanged?.Invoke(Health);
        if (Health > 0)
            return false;

        gameObject.SetActive(false);
        return true;
    }
}
