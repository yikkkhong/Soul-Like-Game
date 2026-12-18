using System;
using UnityEngine;
using Soul;

public partial class Boss2 : MonoBehaviour, IBossHudTarget
{
    public enum State
    {
        Idle,
        Move,
        Defeated
    }

    [Header("Target")]
    public Transform player;
    public Boss2Rig rig;

    [Header("Identity")]
    public float maxHealth = 600f;
    public float health = 600f;
    public string displayName = "Boss2";

    [Header("Audio")]
    public BossAudioController music;

    [Header("Chase")]
    [Tooltip("Heavy, deliberate approach speed.")]
    public float walkSpeed = 1.35f;
    [Tooltip("Charging speed once the player is far away; above player run speed so the boss keeps closing the gap between attacks.")]
    public float runSpeed = 7.2f;
    [Tooltip("The boss stops once it gets this close, then settles into its stance.")]
    public float stopDistance = 4.6f;
    [Tooltip("Beyond this distance the boss charges instead of walking; kept near stopDistance so it stays glued to a retreating player.")]
    public float runThresholdDistance = 5f;
    [Tooltip("How quickly the boss reaches its walk/run speed (lets it snap onto a fleeing player).")]
    public float acceleration = 14f;
    [Tooltip("How quickly the boss settles back to a stop so a fast charge does not overshoot.")]
    public float deceleration = 20f;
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

    [Header("Feel")]
    [Min(0.1f)] public float bladeHitRadius = 0.85f;

    [Header("Heavy VFX")]
    public Boss2Shockwave shockwave;
    public Boss2SlamVfx slamVfx;

    [Header("Flying Swords")]
    [Tooltip("Pre-placed sword slots under FlyingSwords; launched one by one from the off-hand.")]
    public Boss2FlyingSword[] flyingSwords;
    [Tooltip("Minimum number of swords thrown in one volley (chosen randomly each cast).")]
    [Min(0)] public int swordCountMin = 2;
    [Tooltip("Maximum number of swords thrown in one volley (chosen randomly each cast).")]
    [Min(0)] public int swordCountMax = 3;
    [Tooltip("Seconds between consecutive sword throws.")]
    [Min(0.05f)] public float swordThrowInterval = 0.46f;
    [Tooltip("Seconds from the start of Active until the first sword leaves the hand (covers the first cross-body sweep).")]
    [Min(0f)] public float swordThrowLead = 0.16f;
    [Tooltip("Seconds held after the last throw before the boss starts recovering.")]
    [Min(0f)] public float swordFollowThrough = 0.18f;
    [Tooltip("Flat distance below which the player counts as closing in: remaining throws stop immediately.")]
    [Min(0f)] public float swordStopDistance = 4.8f;
    [Min(0f)] public float swordDamage = 10f;
    [Min(0f)] public float swordHitstop = 0.05f;
    [Tooltip("Flight speed of thrown swords (metres per second).")]
    [Min(0.1f)] public float swordSpeed = 38f;
    [Tooltip("Maximum steering rate while flying toward the player (degrees per second).")]
    [Min(0f)] public float swordTurnRate = 60f;
    [Tooltip("Seconds before a sword that missed everything dissolves and returns to its slot.")]
    [Min(0.1f)] public float swordLifetime = 1.8f;
    [Min(0.05f)] public float swordHitRadius = 0.5f;
    [Tooltip("Height above the player's feet the swords aim for.")]
    public float swordAimHeight = 1.1f;

    float currentSpeed;
    float gaitPhase;
    bool hasGround;
    float groundOffset;
    float lastFloorY;
    Vector3 lastPlayerPosition;
    Vector3 playerVelocity;
    bool playerMotionSampled;
    int swordsTotal;
    int swordsPending;
    float nextSwordLaunchAt;
    float volleyStopAt = float.PositiveInfinity;
    int nextSwordSlot;
    float activeDuration = 0.14f;
    float activePrevH;
    readonly RaycastHit[] groundHits = new RaycastHit[8];
    readonly RaycastHit[] stepHits = new RaycastHit[8];
    readonly RaycastHit[] lungeHits = new RaycastHit[16];


    public float Health => health;
    public float MaxHealth => maxHealth;
    public string DisplayName => displayName;
    public bool Defeated => health <= 0f;
    public event Action<float> Damaged;

    public State Current => state;

    State state;
    float held;
    CoreBlade blade;
    CoreVitals vitals;
    ResonanceFlask flask;

    public CoreBlade PlayerBlade => blade;
    public CoreVitals PlayerVitals => vitals;

    void Start()
    {
        if (!rig) rig = GetComponent<Boss2Rig>();

        if (player)
        {
            blade = player.GetComponent<CoreBlade>();
            vitals = player.GetComponent<CoreVitals>();
            flask = player.GetComponent<ResonanceFlask>();
        }
        if (flyingSwords == null || flyingSwords.Length == 0)
            flyingSwords = GetComponentsInChildren<Boss2FlyingSword>(true);

        if (rig && blade && blade.impact)
            rig.SetTrailMaterial(blade.impact.cyan);

        InitMoveTree(TimeManager.GameTime);

        if (SampleGround(out float groundY))
        {
            hasGround = true;
            lastFloorY = groundY;
            groundOffset = transform.position.y - groundY;
        }

        if (!music) music = GetComponent<BossAudioController>();
        if (music) music.StartEncounter();
    }

    // Moves the root along the current attack's dash for a given Active
    // progress. Reused by the swept hit check to sample the exact blade pose.
    void PlaceAtActiveProgress(float h)
    {
        Boss2MoveNode node = currentNode;
        if (node == null || (node.lunge <= 0f && !node.lungeAtPlayer)) return;
        transform.position = Vector3.Lerp(attackFrom, attackTo, Mathf.SmoothStep(0f, 1f, h));
        // Long aimed rushes can cross uneven ground; keep the body planted on
        // the floor under it throughout the dash.
        if (hasGround && SampleGround(out float floorY))
        {
            lastFloorY = floorY;
            Vector3 grounded = transform.position;
            grounded.y = floorY + groundOffset;
            transform.position = grounded;
        }
    }

    void Update()
    {
        if (TimeManager.GameplaySuspended) return;
        if (state == State.Defeated)
        {
            UpdateDefeat();
            return;
        }
        if (Defeated || !player || !blade || !vitals) return;
        if (vitals.Health <= 0f) return;
        SamplePlayerMotion();

        // Hitstop advances unscaled game time; hold the animation with it so the
        // boss freezes on the frame of impact instead of sliding through it.
        if (blade.impact && blade.impact.clock && blade.impact.clock.HitStopped)
            held += Time.unscaledDeltaTime;

        float now = TimeManager.GameTime - held;
        FacePlayer();
        if (rig) rig.Drift(now);
        if (rig) rig.SetGround(hasGround ? lastFloorY : float.NegativeInfinity);
        TickPoise(now);

        if (state == State.Idle)
        {
            float dist = FlatDistance();

            // Attacks keep priority: if a node is ready and the player is in
            // its band, start it and never move on the same frame.
            if (TryPickMove(now, dist, out Boss2MoveNode picked))
            {
                EnterNode(picked, now, false);
                return;
            }
            Chase(now, dist);
            return;
        }

        if (state != State.Move || currentNode == null) return;

        Boss2MoveNode node = currentNode;
        float t = now - phaseStart;

        switch (phase)
        {
            case Boss2MovePhase.Windup:
            {
                float w = Mathf.Clamp01(t / Mathf.Max(0.0001f, node.windup));
                if (rig) rig.PlayMove(node.id, phase, w);
                if (node.shockwaveOnImpact && shockwave)
                    shockwave.Charge(transform.position, w);
                if (t >= node.windup) EnterPhase(Boss2MovePhase.Active, now);
                break;
            }

            case Boss2MovePhase.Active:
            {
                if (node.flyingSwordsOnActive && now >= volleyStopAt)
                {
                    EnterPhase(Boss2MovePhase.Recover, now);
                    break;
                }

                float h = Mathf.Clamp01(t / Mathf.Max(0.0001f, activeDuration));
                if (rig) rig.PlayMove(node.id, phase, h);
                if (node.flyingSwordsOnActive)
                {
                    // Throws tick after the pose update so the sword leaves
                    // from the off-hand at its release pose.
                    TickVolley(now);
                    if (now >= volleyStopAt)
                    {
                        EnterPhase(Boss2MovePhase.Recover, now);
                        break;
                    }
                }
                PlaceAtActiveProgress(h);

                // Swept strike check: the release easing crosses most of the
                // arc in a couple of frames, so checking only the rendered pose
                // lets the blade pass through the player between frames. Sample
                // the pose/root across this frame's progress and stop on the
                // first contact, then restore the real pose for rendering.
                if (!outcomeFinal && node.bladeHit)
                {
                    float from = Mathf.Max(activePrevH, node.hitWindowStart);
                    float to = Mathf.Min(h, node.hitWindowEnd);
                    if (to >= from)
                    {
                        float span = Mathf.Max(0f, to - from);
                        int steps = Mathf.CeilToInt(span / Mathf.Max(0.001f, bladeHitSampleStep));
                        steps = Mathf.Clamp(steps, Mathf.Max(1, bladeHitSubsteps), 128);
                        Boss2MoveOutcome result = Boss2MoveOutcome.Pending;
                        for (int i = 0; i <= steps; i++)
                        {
                            float sampleH = Mathf.Lerp(from, to, i / (float)steps);
                            if (rig) rig.SampleMove(node.id, phase, sampleH);
                            PlaceAtActiveProgress(sampleH);
                            result = TryBladeHit(node);
                            if (result != Boss2MoveOutcome.Pending) break;
                        }
                        if (rig) rig.SampleMove(node.id, phase, h);
                        PlaceAtActiveProgress(h);
                        if (result != Boss2MoveOutcome.Pending)
                        {
                            outcome = result;
                            outcomeFinal = true;
                            if (outcome == Boss2MoveOutcome.Reflected && parryAbortsChain &&
                                TryEnterFinisher(node, now))
                                return;
                        }
                    }
                }
                activePrevH = h;

                if (t >= activeDuration)
                {
                    if (outcome == Boss2MoveOutcome.Pending)
                    {
                        outcome = Boss2MoveOutcome.Missed;
                        outcomeFinal = true;
                    }
                    if (node.impact > 0f) EnterPhase(Boss2MovePhase.Impact, now);
                    else EnterPhase(Boss2MovePhase.Recover, now);
                }
                break;
            }

            case Boss2MovePhase.Impact:
            {
                if (rig) rig.PlayMove(node.id, phase, Mathf.Clamp01(t / Mathf.Max(0.0001f, node.impact)));
                if (t >= node.impact) EnterPhase(Boss2MovePhase.Recover, now);
                break;
            }

            case Boss2MovePhase.Recover:
            {
                if (rig) rig.PlayMove(node.id, phase, Mathf.Clamp01(t / Mathf.Max(0.0001f, node.recover)));

                if (!chainEvaluated && t >= node.recover * node.chainAt)
                {
                    EvaluateChain(now);
                    if (currentNode != node || phase != Boss2MovePhase.Recover) break;
                }

                if (t >= node.recover) FinishNode(now);
                break;
            }
        }
    }

    void UpdateDefeat()
    {
        if (blade && blade.impact && blade.impact.clock && blade.impact.clock.HitStopped)
            held += Time.unscaledDeltaTime;

        float now = TimeManager.GameTime - held;
        if (rig)
        {
            rig.Drift(now);
            rig.SetGround(hasGround ? lastFloorY : float.NegativeInfinity);
            float t = (now - phaseStart) / Mathf.Max(0.0001f, defeatDuration);
            rig.PlayDefeat(Mathf.Clamp01(t));
        }
    }

    // Flat player velocity for far-range trigger checks (drinking/back turned/
    // retreating). Teleport-sized deltas are clamped so probe placements cannot
    // poison the retreat check.
    void SamplePlayerMotion()
    {
        if (!player) { playerVelocity = Vector3.zero; return; }
        Vector3 current = player.position;
        if (!playerMotionSampled)
        {
            lastPlayerPosition = current;
            playerMotionSampled = true;
            return;
        }
        float dt = Time.deltaTime;
        if (dt > 1e-4f)
        {
            Vector3 delta = current - lastPlayerPosition;
            delta.y = 0f;
            Vector3 velocity = delta / dt;
            if (velocity.magnitude > 25f) velocity = velocity.normalized * 25f;
            playerVelocity = velocity;
        }
        lastPlayerPosition = current;
    }

    void StartVolley(float now)
    {
        int lo = Mathf.Max(0, swordCountMin);
        int hi = Mathf.Max(lo, swordCountMax);
        swordsTotal = lo == hi ? lo : UnityEngine.Random.Range(lo, hi + 1);
        swordsPending = swordsTotal;
        nextSwordLaunchAt = now + Mathf.Max(0f, swordThrowLead);
        volleyStopAt = swordsTotal > 0
            ? float.PositiveInfinity
            : now + Mathf.Max(0f, swordFollowThrough);
    }

    void TickVolley(float now)
    {
        if (swordsPending <= 0) return;

        // Closing in shuts the volley down: no more swords, even if only the
        // first throw has left the hand. Swords already airborne keep flying.
        if (player && FlatDistance() < swordStopDistance)
        {
            swordsPending = 0;
            volleyStopAt = now;
            return;
        }
        if (now < nextSwordLaunchAt) return;

        Vector3 origin = rig && rig.handL
            ? rig.handL.position
            : transform.position + Vector3.up * swordAimHeight + transform.forward * 0.8f;
        Vector3 aimPoint = player ? player.position + Vector3.up * swordAimHeight : origin + transform.forward;

        int slots = flyingSwords != null ? flyingSwords.Length : 0;
        bool launched = false;
        if (slots > 0 && player)
        {
            for (int attempt = 0; attempt < slots; attempt++)
            {
                int index = (nextSwordSlot + attempt) % slots;
                Boss2FlyingSword slot = flyingSwords[index];
                if (!slot || slot.InFlight) continue;
                slot.gameObject.SetActive(true);
                slot.Launch(this, origin, aimPoint);
                nextSwordSlot = (index + 1) % slots;
                launched = true;
                break;
            }
        }
        if (launched && blade && blade.impact && blade.impact.synth)
            blade.impact.synth.Play(CombatSound.Boss2SwordThrow);
        swordsPending--;
        nextSwordLaunchAt = now + Mathf.Max(0.05f, swordThrowInterval);
        if (swordsPending <= 0)
            volleyStopAt = now + Mathf.Max(0f, swordFollowThrough);
    }

    void CancelVolley()
    {
        swordsPending = 0;
        volleyStopAt = float.PositiveInfinity;
        if (flyingSwords == null) return;
        for (int i = 0; i < flyingSwords.Length; i++)
            if (flyingSwords[i]) flyingSwords[i].Cancel();
    }

    float FaceRate
    {
        get
        {
            if (state == State.Idle)
                return currentSpeed > turnSpeedThreshold ? turnRate : idleTurnRate;
            if (state != State.Move || currentNode == null) return attackTurnRate;
            if (phase == Boss2MovePhase.Active) return 0f;
            if (phase == Boss2MovePhase.Recover && currentNode.slot == Boss2MoveSlot.Finisher)
                return finisherTurnRate;
            return attackTurnRate;
        }
    }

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
            // Catching breath: move deliberately at a walk instead of charging.
            bool breathing = now < breathUntil;
            bool charging = !breathing && distance >= runThresholdDistance;
            target = charging ? runSpeed : walkSpeed;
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

    Vector3 FlatForward()
    {
        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 1e-5f) fwd = Vector3.forward;
        fwd.Normalize();
        return fwd;
    }

    // Distance an aimed lunge can travel along direction before the boss body
    // (same capsule as Blocked) touches a wall. Lets long rushes stop short of
    // obstacles instead of tunnelling or cancelling the whole dash.
    float FreeLungeDistance(Vector3 direction, float maxDistance)
    {
        if (maxDistance <= 0f) return 0f;
        Vector3 low = transform.position + Vector3.up * 1.0f;
        Vector3 high = transform.position + Vector3.up * 3.4f;
        int count = Physics.CapsuleCastNonAlloc(low, high, 1.1f, direction, lungeHits,
            maxDistance + 0.06f, ~0, QueryTriggerInteraction.Ignore);
        float allowed = maxDistance;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = lungeHits[i];
            if (!hit.collider) continue;
            Transform other = hit.collider.transform;
            if (other == transform || other.IsChildOf(transform)) continue;
            if (player && (other == player || other.IsChildOf(player))) continue;
            if (Mathf.Abs(hit.normal.y) > 0.55f) continue;
            float reach = Mathf.Max(0f, hit.distance - 0.04f);
            if (reach < allowed) allowed = reach;
        }
        return allowed;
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
            EnterDefeated();
            Debug.Log("Boss2 defeated");
        }
        else ApplyPosture(posture);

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