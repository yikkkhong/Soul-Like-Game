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
        HeavyWindup,
        HeavySlash,
        HeavyImpact,
        HeavyRecover,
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
    public float probeWindup = 0.55f;
    public float probeActive = 0.14f;
    public float probeRecover = 0.38f;
    public float probeDamage = 12f;
    public float probeCooldown = 0.7f;

    [Header("Probe A2")]
    public float probeA2Windup = 0.30f;
    public float probeA2Active = 0.14f;
    public float probeA2Recover = 0.55f;
    public float probeA2Damage = 14f;
    public float probeA2Cooldown = 0.9f;
    [Range(0f, 1f)] public float probeA2Trigger = 0.5f;

    [Header("Feel")]
    [Range(0f, 1f)] public float hitWindowStart = 0.35f;
    [Range(0f, 1f)] public float hitWindowEnd = 0.8f;
    [Min(0.1f)] public float bladeHitRadius = 0.85f;
    public float probeHitstop = 0.07f;
    public float probeA2Hitstop = 0.09f;

    [Header("Heavy")]
    public float heavyRange = 6.5f;
    public float heavyWindup = 1.15f;
    public float heavyActive = 0.20f;
    public float heavyImpact = 0.35f;
    public float heavyRecover = 0.85f;
    public float heavyDamage = 26f;
    public float heavyHitstop = 0.11f;
    public float heavyCooldown = 1.8f;
    public float heavyLunge = 1.5f;
    public float heavyShockDamage = 16f;
    public float heavyShockSpeed = 12f;
    public float heavyShockReach = 5.6f;
    public Boss2Shockwave shockwave;

    bool a2Triggered;
    bool bladeHit;
    Vector3 heavyFrom, heavyTo;


    public float Health => health;
    public float MaxHealth => maxHealth;
    public string DisplayName => displayName;
    public bool Defeated => health <= 0f;
    public event Action<float> Damaged;

    public State Current => state;

    State state;
    float stateStart;
    float nextProbe;
    float held;
    bool hitDone;
    CoreBlade blade;
    CoreVitals vitals;
    Animator animator;

    void Start()
    {
        if (!rig) rig = GetComponent<Boss2Rig>();

        if (!animator) animator = GetComponent<Animator>();
        if (!animator && rig) animator = rig.GetComponent<Animator>();

        if (rig && rig.useAnimator && !animator)
            Debug.LogWarning("Boss2: useAnimator is on but no Animator/AnimatorController is " +
                             "attached. Run Tools > Boss2 > 3. Export Clips And Animator, or " +
                             "turn useAnimator off.", this);

        if (player)
        {
            blade = player.GetComponent<CoreBlade>();
            vitals = player.GetComponent<CoreVitals>();
        }

        if (rig && blade && blade.impact)
            rig.SetTrailMaterial(blade.impact.cyan);

        nextProbe = TimeManager.GameTime + 1f;
    }

    void Update()
    {
        // The Animator advances on scaled time while hitstop is measured in
        // unscaled game time. Freeze the clip for the whole pause so contact
        // reads on the exact impact frame, then resume it.
        bool hitStopped = blade && blade.impact && blade.impact.clock && blade.impact.clock.HitStopped;
        if (animator) animator.speed = hitStopped ? 0f : 1f;

        if (TimeManager.GameplaySuspended) return;
        if (Defeated || !player || !blade || !vitals) return;
        if (vitals.Health <= 0f) return;

        // Hitstop advances unscaled game time; hold the state timers with it so
        // the boss freezes on the frame of impact instead of sliding through it.
        if (hitStopped)
            held += Time.unscaledDeltaTime;

        float now = TimeManager.GameTime - held;
        FacePlayer();
        if (rig) rig.Drift(now);

        float t = now - stateStart;

        switch (state)
        {
            case State.Idle:
                if (rig) rig.Idle(now);
                if (TimeManager.GameTime >= nextProbe)
                {
                    float dist = FlatDistance();
                    if (dist <= probeRange)
                    {
                        a2Triggered = false;
                        Enter(State.ProbeWindup);
                    }
                    else if (dist <= heavyRange)
                    {
                        Enter(State.HeavyWindup);
                    }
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
                float p1 = t / probeActive;
                if (!hitDone && p1 >= hitWindowStart && p1 <= hitWindowEnd &&
                    TryProbeHit(probeDamage, probeHitstop))
                    hitDone = true;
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
                float p2 = t / probeA2Active;
                if (!hitDone && p2 >= hitWindowStart && p2 <= hitWindowEnd &&
                    TryProbeHit(probeA2Damage, probeA2Hitstop))
                    hitDone = true;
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

            case State.HeavyWindup:
                if (rig) rig.HeavyWindup(Mathf.Clamp01(t / heavyWindup));
                if (shockwave) shockwave.Charge(transform.position, Mathf.Clamp01(t / heavyWindup));
                if (t >= heavyWindup)
                {
                    hitDone = false;
                    bladeHit = false;
                    heavyFrom = transform.position;
                    Vector3 fwd = transform.forward;
                    fwd.y = 0f;
                    heavyTo = heavyFrom + fwd.normalized * heavyLunge;
                    Enter(State.HeavySlash);
                }
                break;

            case State.HeavySlash:
                float h = Mathf.Clamp01(t / heavyActive);
                if (rig) rig.HeavySlash(h);
                transform.position = Vector3.Lerp(heavyFrom, heavyTo, Mathf.SmoothStep(0f, 1f, h));
                if (!hitDone && h >= 0.5f && h <= 0.95f &&
                    TryBladeHit(heavyDamage, heavyHitstop, bladeHitRadius * 1.3f))
                {
                    hitDone = true;
                    bladeHit = true;
                }
                if (t >= heavyActive) Enter(State.HeavyImpact);
                break;

            case State.HeavyImpact:
                if (rig) rig.HeavyImpact(Mathf.Clamp01(t / heavyImpact));
                if (t >= heavyImpact) Enter(State.HeavyRecover);
                break;

            case State.HeavyRecover:
                if (rig) rig.HeavyRecover(Mathf.Clamp01(t / heavyRecover));
                if (t >= heavyRecover)
                {
                    nextProbe = TimeManager.GameTime + heavyCooldown;
                    Enter(State.Idle);
                }
                break;
        }
    }

    void Enter(State next)
    {
        state = next;
        stateStart = TimeManager.GameTime - held;

        if (rig)
            rig.Capture();

        PlayAnimator(next);

        if (next == State.ProbeSlash || next == State.ProbeA2Slash || next == State.HeavySlash)
        {
            if (rig) rig.TrailOn();
            if (blade.impact && blade.impact.synth)
                blade.impact.synth.Play(CombatSound.Swing);
        }
        else if (rig)
        {
            rig.TrailOff();
        }

        if (next == State.HeavyWindup && blade.impact && blade.impact.synth)
            blade.impact.synth.Play(CombatSound.Warning);

        if (next == State.Defeated && shockwave)
            shockwave.Cancel();

        if (next == State.HeavyImpact)
        {
            Vector3 tip = rig ? rig.BladeTip : transform.position;
            tip.y = 0.06f;
            if (shockwave) shockwave.Release(tip, !bladeHit);
            if (blade.impact)
            {
                if (blade.impact.synth) blade.impact.synth.Play(CombatSound.Boom);
                blade.impact.Strike(tip, false);
                GroundBurst(tip, 18);
            }
        }
    }

    // State changes pick the authored clip. Each clip already contains its own
    // windup, slash and recover, so the later sub-states keep playing it without
    // restarting the animation.
    void PlayAnimator(State next)
    {
        if (!animator || !rig || !rig.useAnimator) return;

        string clip;
        switch (next)
        {
            case State.Idle: clip = "Idle"; break;
            case State.ProbeWindup: clip = "A1"; break;
            case State.ProbeA2Windup: clip = "A2"; break;
            case State.HeavyWindup: clip = "Heavy"; break;
            default: return;
        }

        animator.CrossFade(clip, 0.08f, 0, 0f);
    }

    float FaceRate => state == State.Idle ? 8f :
        (state == State.ProbeSlash || state == State.ProbeA2Slash || state == State.HeavySlash) ? 0f : 3f;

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

        if (rig)
        {
            Vector3 origin = player ? player.position + Vector3.up : transform.position;
            Vector3 surface = point ?? (transform.position + Vector3.up);
            Vector3 direction = incoming ?? (transform.position - origin);
            rig.Hurt(surface, direction);
        }

        health = Mathf.Max(0f, health - damage);
        Damaged?.Invoke(damage);

        if (health <= 0f)
        {
            Enter(State.Defeated);
            Debug.Log("Boss2 defeated");
        }

        return true;
    }

    bool TryProbeHit(float damage, float hitstop) =>
        TryBladeHit(damage, hitstop, bladeHitRadius);

    bool TryBladeHit(float damage, float hitstop, float radius)
    {
        if (!player) return false;

        // The blade is the hitbox: the strike lands when the steel crosses the player.
        Vector3 center = player.position + Vector3.up * 1f;
        if (!rig || rig.BladeDistance(center) > radius) return false;

        Vector3 point = center;
        if (blade.Receive(point, damage, transform.position, true) != GuardResult.Hit) return false;

        if (blade.impact && blade.impact.clock)
            blade.impact.clock.ContactPause(hitstop);

        GroundBurst(point, 5);
        return true;
    }

    void GroundBurst(Vector3 point, int count)
    {
        var impact = blade ? blade.impact : null;
        if (!impact || !impact.shards) return;

        var tuning = impact.settings;
        for (int i = 0; i < count; i++)
        {
            var spark = new ParticleSystem.EmitParams
            {
                position = point,
                velocity = (Vector3.up * 0.7f + UnityEngine.Random.insideUnitSphere).normalized *
                    (tuning.fragmentSpeed * UnityEngine.Random.Range(0.8f, 1.6f)),
                startSize = tuning.fragmentSize * 0.7f,
                startLifetime = tuning.fragmentLifetime * 0.8f
            };
            impact.shards.Emit(spark, 1);
        }
    }
}