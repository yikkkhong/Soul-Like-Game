using System;
using UnityEngine;
using Soul;

public class Boss2 : MonoBehaviour, IBossHudTarget
{
    public enum State
    {
        Idle,
        ProbeWindup,
        ProbeSlash,
        ProbeRecover,
        ProbeA2Windup,
        ProbeA2Slash,
        ProbeA2Recover,
        Defeated
    }

    [Header("Target")]
    public Transform player;
    public Boss2Rig rig;

    [Header("Identity")]
    public float maxHealth = 600f;
    public float health = 600f;
    public string displayName = "Boss2";

    [Header("Probe")]
    public float probeRange = 3.8f;
    public float probeArc = 120f;
    public float probeWindup = 0.30f;
    public float probeActive = 0.10f;
    public float probeRecover = 0.30f;
    public float probeDamage = 12f;
    public float probeCooldown = 0.6f;

    [Header("Probe A2")]
    public float probeA2Windup = 0.18f;
    public float probeA2Active = 0.10f;
    public float probeA2Recover = 0.45f;
    public float probeA2Damage = 14f;
    public float probeA2Cooldown = 0.9f;
    [Range(0f, 1f)] public float probeA2Trigger = 0.5f;

    bool a2Triggered;


    public float Health => health;
    public float MaxHealth => maxHealth;
    public string DisplayName => displayName;
    public bool Defeated => health <= 0f;
    public event Action<float> Damaged;

    public State Current => state;

    State state;
    float stateStart;
    float nextProbe;
    bool hitDone;
    CoreBlade blade;
    CoreVitals vitals;

    void Start()
    {
        if (!rig) rig = GetComponent<Boss2Rig>();

        if (player)
        {
            blade = player.GetComponent<CoreBlade>();
            vitals = player.GetComponent<CoreVitals>();
        }

        nextProbe = TimeManager.GameTime + 1f;
    }

    void Update()
    {
        if (TimeManager.GameplaySuspended) return;
        if (Defeated || !player || !blade || !vitals) return;
        if (vitals.Health <= 0f) return;

        FacePlayer();

        float t = TimeManager.GameTime - stateStart;

        switch (state)
        {
            case State.Idle:
                if (rig) rig.Idle(TimeManager.GameTime);
                if (TimeManager.GameTime >= nextProbe && FlatDistance() <= probeRange)
                {
                    a2Triggered = false;
                    Enter(State.ProbeWindup);
                }
                break;

            case State.ProbeWindup:
                if (rig) rig.Windup(Mathf.Clamp01(t / probeWindup));
                if (t >= probeWindup)
                {
                    hitDone = false;
                    Enter(State.ProbeSlash);
                }
                break;

            case State.ProbeSlash:
                if (rig) rig.Slash(Mathf.Clamp01(t / probeActive));
                if (!hitDone && t >= probeActive * 0.5f)
                {
                    TryProbeHit(probeDamage);
                    hitDone = true;
                }
                if (t >= probeActive) Enter(State.ProbeRecover);
                break;

            case State.ProbeRecover:
                if (rig) rig.Recover(Mathf.Clamp01(t / probeRecover));

                if (!a2Triggered && t >= probeRecover * probeA2Trigger && FlatDistance() <= probeRange)
                {
                    a2Triggered = true;
                    Enter(State.ProbeA2Windup);
                    break;
                }

                if (t >= probeRecover)
                {
                    nextProbe = TimeManager.GameTime + probeCooldown;
                    Enter(State.Idle);
                }
                break;

            case State.ProbeA2Windup:
                if (rig) rig.A2Windup(Mathf.Clamp01(t / probeA2Windup));
                if (t >= probeA2Windup)
                {
                    hitDone = false;
                    Enter(State.ProbeA2Slash);
                }
                break;

            case State.ProbeA2Slash:
                if (rig) rig.A2Slash(Mathf.Clamp01(t / probeA2Active));
                if (!hitDone && t >= probeA2Active * 0.5f)
                {
                    TryProbeHit(probeA2Damage);
                    hitDone = true;
                }
                if (t >= probeA2Active) Enter(State.ProbeA2Recover);
                break;

            case State.ProbeA2Recover:
                if (rig) rig.A2Recover(Mathf.Clamp01(t / probeA2Recover));
                if (t >= probeA2Recover)
                {
                    nextProbe = TimeManager.GameTime + probeA2Cooldown;
                    Enter(State.Idle);
                }
                break;
        }
    }

    void Enter(State next)
    {
        state = next;
        stateStart = TimeManager.GameTime;

        if (rig)
            rig.Capture();
    }

    float FaceRate => state == State.Idle ? 8f :
        (state == State.ProbeSlash || state == State.ProbeA2Slash) ? 0f : 3f;

    void FacePlayer()
    {
        if (FaceRate <= 0f || !player) return;

        Vector3 flat = player.position - transform.position;
        flat.y = 0f;
        if (flat.sqrMagnitude < 0.001f) return;

        transform.rotation = Quaternion.Slerp(transform.rotation,
            Quaternion.LookRotation(flat), 1f - Mathf.Exp(-FaceRate * Time.deltaTime));
    }

    float FlatDistance()
    {
        Vector3 flat = player.position - transform.position;
        flat.y = 0f;
        return flat.magnitude;
    }


    [Header("Damage taken")]
    public float lightSlashDamage = 12f;
    public float heavySlashDamage = 24f;
    public float reflectionDamage = 22f;
    public float debrisDamage = 18f;

    public bool ReceiveStrike(float posture, WardStrike strike = WardStrike.Slash,
        Vector3? point = null, Vector3? incoming = null)
    {
        if (Defeated) return false;

        float damage = strike == WardStrike.Reflection ? reflectionDamage :
            strike == WardStrike.Debris ? debrisDamage :
            strike == WardStrike.HeavySlash ? heavySlashDamage : lightSlashDamage;

        if (strike == WardStrike.Slash || strike == WardStrike.HeavySlash)
            damage *= blade.impact.settings.meleeDamageMultiplier;

        health = Mathf.Max(0f, health - damage);
        Damaged?.Invoke(damage);

        if (health <= 0f)
        {
            Enter(State.Defeated);
            Debug.Log("Boss2 defeated");
        }

        return true;
    }

    void TryProbeHit(float damage)
    {
        Vector3 flat = player.position - transform.position;
        flat.y = 0f;

        if (flat.magnitude > probeRange) return;
        if (Vector3.Angle(transform.forward, flat) > probeArc * 0.5f) return;

        Vector3 point = player.position + Vector3.up * 1f;
        blade.Receive(point, damage, transform.position, true);
    }
}