using System;
using UnityEngine;
using Soul;

public class Boss2 : MonoBehaviour, IBossHudTarget
{
    public float maxHealth = 600f;
    public float health = 600f;
    public string displayName = "Boss2";

    public float Health => health;
    public float MaxHealth => maxHealth;
    public string DisplayName => displayName;

    public bool Defeated => health <= 0f;
    public event Action<float> Damaged;

    public bool ReceiveStrike(float amount, WardStrike strike = WardStrike.Slash,
        Vector3? point = null, Vector3? incoming = null)
    {
        if (Defeated) return false;

        health = Mathf.Max(0f, health - amount);
        Damaged?.Invoke(amount);

        if (health <= 0f)
            Debug.Log("Boss2 defeated");

        return true;
    }
}
