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

    [Header("Chase")]
    [Tooltip("Heavy, deliberate approach speed.")]
    public float walkSpeed = 1.35f;
    [Tooltip("Charging speed once the player is far away.")]
    public float runSpeed = 2.7f;
    [Tooltip("The boss stops once it gets this close, then settles into its stance.")]
    public float stopDistance = 4.6f;
    [Tooltip("Beyond this distance the boss charges instead of walking.")]
    public float runThresholdDistance = 11f;
    public float acceleration = 3.5f;
    public float deceleration = 4.5f;
    [Tooltip("Yaw rate while walking (degrees-ish, used as an exponential rate).")]
    public float turnRate = 3.5f;
    [Tooltip("Distance over which the last approach eases to a stop.")]
    public float approachRadius = 1.1f;
    [Tooltip("Above this speed the boss uses the slower moving turn rate.")]
    public float turnSpeedThreshold = 0.05f;
    [Tooltip("Heading error below this stops forward drive while the boss pivots.")]
    public float headingDeadzone = 0.05f;
    [Tooltip("Heading range used to ramp drive from zero to full speed.")]
    public float headingRamp = 0.75f;
    [Tooltip("Below this speed the boss is considered stopped.")]
    public float stopSpeed = 0.02f;
    [Tooltip("Fraction of walkSpeed at which the gait reaches full amplitude.")]
    public float gaitFullSpeed = 0.8f;

    [Header("Locomotion")]
    [Tooltip("Stride cycles per second at walkSpeed.")]
    public float stepFrequency = 0.75f;
    [Tooltip("How far the thighs swing each way, in degrees.")]
    public float strideAngle = 24f;
    [Tooltip("Stride and swing multiplier when charging.")]
    public float runStrideScale = 1.35f;
    [Tooltip("How far the hips sink onto the support leg, in metres.")]
    public float bodyBobAmount = 0.09f;
    [Tooltip("Extra knee fold on the swing leg, in degrees.")]
    public float kneeLift = 20f;
    [Tooltip("Thigh lift as a fraction of kneeLift.")]
    public float thighLiftScale = 0.35f;
    [Tooltip("Knee fold in degrees per metre of body bob.")]
    public float bobKneePerMetre = 55f;
    [Tooltip("Opposite-arm swing in degrees.")]
    public float armSwing = 7f;
    [Tooltip("Shoulder counter-swing as a fraction of armSwing.")]
    public float shoulderSwingScale = 0.3f;
    [Tooltip("Torso twist against the legs, in degrees.")]
    public float torsoTwist = 5f;
    [Tooltip("Head counter-twist as a fraction of torsoTwist.")]
    public float headTwistScale = 0.7f;
    [Tooltip("Torso side lean with the stride, in degrees.")]
    public float torsoLean = 3.5f;
    [Tooltip("Head counter-lean as a fraction of torsoLean.")]
    public float headLeanScale = 0.6f;
    [Tooltip("Hip counter-twist as a fraction of torsoTwist.")]
    public float bodyTwistScale = 0.25f;
    [Tooltip("Extra forward lean while charging, in degrees.")]
    public float runLean = 6f;
    [Tooltip("Chest heave while walking, in degrees.")]
    public float chestBreathAmount = 1.2f;
    [Tooltip("Chest heave speed while walking.")]
    public float chestBreathRate = 2.4f;
    [Tooltip("Time to blend between stance and walk/run, in seconds.")]
    public float locomotionBlend = 0.2f;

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
    public Boss2SlamVfx slamVfx;

    bool a2Triggered;
    bool bladeHit;
    Vector3 heavyFrom, heavyTo;

    float currentSpeed;
    float gaitPhase;
    bool hasGround;
    float groundOffset;
    float lastFloorY;
    readonly RaycastHit[] groundHits = new RaycastHit[8];
    readonly RaycastHit[] stepHits = new RaycastHit[8];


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

    void Start()
    {
        if (!rig) rig = GetComponent<Boss2Rig>();

        if (player)
        {
            blade = player.GetComponent<CoreBlade>();
            vitals = player.GetComponent<CoreVitals>();
        }

        if (rig && blade && blade.impact)
            rig.SetTrailMaterial(blade.impact.cyan);

        nextProbe = TimeManager.GameTime + 1f;

        if (SampleGround(out float groundY))
        {
            hasGround = true;
            lastFloorY = groundY;
            groundOffset = transform.position.y - groundY;
        }
    }

    void Update()
    {
        if (TimeManager.GameplaySuspended) return;
        if (Defeated || !player || !blade || !vitals) return;
        if (vitals.Health <= 0f) return;

        // Hitstop advances unscaled game time; hold the animation with it so the
        // boss freezes on the frame of impact instead of sliding through it.
        if (blade.impact && blade.impact.clock && blade.impact.clock.HitStopped)
            held += Time.unscaledDeltaTime;

        float now = TimeManager.GameTime - held;
        FacePlayer();
        if (rig) rig.Drift(now);
        if (rig) rig.SetGround(hasGround ? lastFloorY : float.NegativeInfinity);

        float t = now - stateStart;

        switch (state)
        {
            case State.Idle:
            {
                float dist = FlatDistance();

                // Attacks keep priority: if a swing is ready and the player is in
                // reach, start it and never move on the same frame.
                bool attacking = false;
                if (TimeManager.GameTime >= nextProbe)
                {
                    if (dist <= probeRange)
                    {
                        a2Triggered = false;
                        Enter(State.ProbeWindup);
                        attacking = true;
                    }
                    else if (dist <= heavyRange)
                    {
                        Enter(State.HeavyWindup);
                        attacking = true;
                    }
                }

                if (!attacking) Chase(now, dist);
                break;
            }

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

        // Every attack owns the body: no chasing, no footsteps. The stance is
        // picked up again from the pose actually on screen when Idle resumes.
        currentSpeed = 0f;
        gaitPhase = 0f;

        if (rig)
            rig.Capture();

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
            if (slamVfx) slamVfx.Play(tip);
            if (blade.impact)
            {
                if (blade.impact.synth) blade.impact.synth.Play(CombatSound.Boom);
                blade.impact.Strike(tip, false);
                GroundBurst(tip, 18);
            }
        }
    }

    float FaceRate => state == State.Idle
        ? (currentSpeed > turnSpeedThreshold ? turnRate : 8f)
        : (state == State.ProbeSlash || state == State.ProbeA2Slash || state == State.HeavySlash) ? 0f : 3f;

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

    // Walk/run chase. The root is moved directly (no CharacterController), the
    // ground height is re-sampled with a downward ray, and a capsule cast keeps
    // the body out of walls. An attack state never reaches this method.
    void Chase(float now, float distance)
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            if (rig) rig.Idle(now);
            return;
        }

        Vector3 flatForward = transform.forward;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude < 1e-5f) flatForward = Vector3.forward;
        flatForward.Normalize();

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 1e-5f)
        {
            currentSpeed = 0f;
            if (rig) rig.Idle(now);
            return;
        }
        Vector3 heading = toPlayer.normalized;

        // Do not strafe: turn first, then walk forward. This keeps the feet and
        // the travelling direction aligned and avoids skating sideways.
        float align = Mathf.Clamp01(Vector3.Dot(flatForward, heading));
        float drive = Mathf.Clamp01((align - headingDeadzone) / Mathf.Max(0.01f, headingRamp));

        float target = 0f;
        if (distance > stopDistance)
        {
            target = distance >= runThresholdDistance ? runSpeed : walkSpeed;
            target *= Mathf.Clamp01((distance - stopDistance) / Mathf.Max(0.1f, approachRadius));
            target *= drive;
        }

        float rate = target >= currentSpeed ? acceleration : deceleration;
        currentSpeed = Mathf.MoveTowards(currentSpeed, target, rate * dt);

        if (currentSpeed < stopSpeed)
        {
            currentSpeed = 0f;
            if (rig) rig.Idle(now);
            return;
        }

        float step = currentSpeed * dt;
        Vector3 move = flatForward * step;

        if (Blocked(flatForward, step, out Vector3 normal))
        {
            Vector3 slide = Vector3.ProjectOnPlane(flatForward, normal);
            slide.y = 0f;
            if (slide.sqrMagnitude < 1e-4f || Blocked(slide.normalized, step, out _))
                move = Vector3.zero;
            else
                move = slide.normalized * step;
        }

        if (move.sqrMagnitude > 0f)
            transform.position += move;

        if (hasGround && SampleGround(out float floorY))
        {
            lastFloorY = floorY;
            Vector3 grounded = transform.position;
            grounded.y = floorY + groundOffset;
            transform.position = grounded;
        }

        if (rig)
        {
            float run01 = Mathf.InverseLerp(walkSpeed, runSpeed, currentSpeed);
            float stride = Mathf.Max(0.25f, walkSpeed / Mathf.Max(0.05f, stepFrequency));
            stride *= Mathf.Lerp(1f, runStrideScale, run01);

            // Phase advances with the distance actually covered, so a slow walk
            // takes short steps and a charge takes long ones: no foot skating.
            if (move.sqrMagnitude > 0f)
                gaitPhase += move.magnitude / stride * Mathf.PI * 2f;

            rig.Locomote(new Boss2Rig.LocomotionInput
            {
                time = now,
                phase = gaitPhase,
                gait = Mathf.Clamp01(currentSpeed / Mathf.Max(0.01f, walkSpeed * gaitFullSpeed)),
                stride = strideAngle * Mathf.Lerp(1f, runStrideScale, run01),
                bob = bodyBobAmount,
                kneeLift = kneeLift,
                thighLiftScale = thighLiftScale,
                bobKneePerMetre = bobKneePerMetre,
                armSwing = armSwing,
                shoulderSwingScale = shoulderSwingScale,
                torsoTwist = torsoTwist,
                headTwistScale = headTwistScale,
                torsoLean = torsoLean,
                headLeanScale = headLeanScale,
                bodyTwistScale = bodyTwistScale,
                runLean = runLean * run01,
                chestBreathAmount = chestBreathAmount,
                chestBreathRate = chestBreathRate,
                blendTime = locomotionBlend
            });
        }
    }

    bool Blocked(Vector3 direction, float distance, out Vector3 normal)
    {
        normal = Vector3.zero;
        Vector3 low = transform.position + Vector3.up * 1.0f;
        Vector3 high = transform.position + Vector3.up * 3.4f;

        int count = Physics.CapsuleCastNonAlloc(low, high, 1.1f, direction, stepHits,
            distance + 0.06f, ~0, QueryTriggerInteraction.Ignore);

        bool found = false;
        float best = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = stepHits[i];
            if (!hit.collider) continue;

            Transform other = hit.collider.transform;
            if (other == transform || other.IsChildOf(transform)) continue;

            // Floors and low steps are not walls.
            if (Mathf.Abs(hit.normal.y) > 0.55f) continue;

            if (hit.distance < best)
            {
                best = hit.distance;
                normal = hit.normal;
                found = true;
            }
        }

        if (!found) return false;

        normal.y = 0f;
        if (normal.sqrMagnitude < 1e-4f) return false;
        normal.Normalize();
        return true;
    }

    bool SampleGround(out float y)
    {
        y = lastFloorY;
        Vector3 origin = transform.position + Vector3.up * 6f;
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits, 30f,
            ~0, QueryTriggerInteraction.Ignore);

        float best = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = groundHits[i];
            if (!hit.collider) continue;

            Transform other = hit.collider.transform;
            if (other == transform || other.IsChildOf(transform)) continue;
            if (hit.point.y > transform.position.y + 0.75f) continue;
            if (hit.point.y < best) best = hit.point.y;
        }

        if (float.IsInfinity(best)) return false;
        y = best;
        return true;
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