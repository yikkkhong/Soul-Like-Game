using UnityEngine;

// Procedural animation for the Hollow Duelist.
// The whole attack is authored as one pose: hips, chest, head, shoulders, arms,
// elbows and the wrist that carries the sword. Poses are captured on every
// state change and blended from the pose actually on screen, so chains and
// recoveries never snap back to rest.
public partial class Boss2Rig : MonoBehaviour
{
    [Header("Joints")]
    public Transform body, torso, head, skirt, halo, sword;
    [Header("Trail")]
    public Material trailMaterial;
    public float trailSeconds = 0.22f;
    public float trailWidth = 0.14f;
    public Transform shoulderL, shoulderR;
    public Transform armL, armR;
    public Transform elbowL, elbowR;
    public Transform handL, handR;

    [Header("Legs")]
    public Transform thighL, thighR, shinL, shinR, footL, footR;

    struct Pose
    {
        public Vector3 bodyOffset;
        public Vector3 body, torso, head, skirt;
        public Vector3 shoulderL, shoulderR;
        public Vector3 armL, armR, elbowL, elbowR, handL;
        public Vector3 thighL, thighR, shinL, shinR, footL, footR;
        public Vector3 blade;
    }

    // Tuning is authored on Boss2 and handed over every frame; the rig only
    // interprets it. Keeps all the exposed knobs in one Inspector panel.
    public struct LocomotionInput
    {
        public float time;
        public float phase;
        public float gait;
        public float stride;
        public float bob;
        public float kneeLift;
        public float thighLiftScale;
        public float bobKneePerMetre;
        public float armSwing;
        public float shoulderSwingScale;
        public float torsoTwist;
        public float headTwistScale;
        public float torsoLean;
        public float headLeanScale;
        public float bodyTwistScale;
        public float runLean;
        public float chestBreathAmount;
        public float chestBreathRate;
        public float blendTime;
    }

    Vector3 bodyRestPos;
    Quaternion bodyRest, torsoRest, headRest, skirtRest, haloRest;
    Quaternion shoulderLRest, shoulderRRest;
    Quaternion armLRest, armRRest, elbowLRest, elbowRRest, handLRest;
    Quaternion thighLRest, thighRRest, shinLRest, shinRRest, footLRest, footRRest;
    Transform gripPoint, tipPoint;
    TrailRenderer trail;
    Vector3 bladeRest;
    Vector3 bladeInHand;
    Renderer[] soleL, soleR;
    float groundY = float.NegativeInfinity;

    Pose applied, fromPose;
    float driftTime;
    Vector3 hurtOffset, hurtEuler;

    void Awake()
    {
        if (!body) body = transform.Find("Body");
        if (body)
        {
            if (!torso) torso = body.Find("Torso");
            if (!head && torso) head = torso.Find("Head");
            if (!head) head = body.Find("Head");
            if (!halo && head) halo = head.Find("Halo");
            if (!skirt) skirt = body.Find("Skirt");
            if (!sword) sword = body.Find("Sword");
        }
        if (torso)
        {
            if (!shoulderL) shoulderL = torso.Find("Shoulder L");
            if (!shoulderR) shoulderR = torso.Find("Shoulder R");
        }
        if (shoulderL && !armL) armL = shoulderL.Find("Arm L");
        if (shoulderR && !armR) armR = shoulderR.Find("Arm R");
        if (armL)
        {
            if (!elbowL) elbowL = armL.Find("Pivot Elbow L");
            if (!handL) handL = armL.Find("Pivot Hand L");
        }
        if (armR)
        {
            if (!elbowR) elbowR = armR.Find("Pivot Elbow R");
            if (!handR) handR = armR.Find("Pivot Hand R");
        }
        if (shoulderR && !sword) sword = shoulderR.Find("Arm R/Pivot Elbow R/Pivot Hand R/Sword");

        if (body)
        {
            if (!thighL) thighL = body.Find("Hip L/Thigh L");
            if (!thighR) thighR = body.Find("Hip R/Thigh R");
            if (!shinL && thighL) shinL = thighL.Find("Knee L/Shin L");
            if (!shinR && thighR) shinR = thighR.Find("Knee R/Shin R");
            if (!footL && shinL) footL = shinL.Find("Foot L");
            if (!footR && shinR) footR = shinR.Find("Foot R");
        }

        if (body) { bodyRestPos = body.localPosition; bodyRest = body.localRotation; }
        if (torso) torsoRest = torso.localRotation;
        if (head) headRest = head.localRotation;
        if (skirt) skirtRest = skirt.localRotation;
        if (halo) haloRest = halo.localRotation;
        if (shoulderL) shoulderLRest = shoulderL.localRotation;
        if (shoulderR) shoulderRRest = shoulderR.localRotation;
        if (armL) armLRest = armL.localRotation;
        if (armR) armRRest = armR.localRotation;
        if (elbowL) elbowLRest = elbowL.localRotation;
        if (elbowR) elbowRRest = elbowR.localRotation;
        if (handL) handLRest = handL.localRotation;
        if (thighL) thighLRest = thighL.localRotation;
        if (thighR) thighRRest = thighR.localRotation;
        if (shinL) shinLRest = shinL.localRotation;
        if (shinR) shinRRest = shinR.localRotation;
        if (footL) footLRest = footL.localRotation;
        if (footR) footRRest = footR.localRotation;

        if (sword && body)
        {
            gripPoint = sword.Find("Grip");
            tipPoint = sword.Find("Blade tip");
            if (gripPoint && tipPoint)
            {
                Vector3 edge = tipPoint.position - gripPoint.position;
                bladeRest = body.InverseTransformDirection(edge).normalized;
                if (handR) bladeInHand = handR.InverseTransformDirection(edge).normalized;
            }
        }
        else
        {
            bladeRest = Vector3.forward;
            bladeInHand = Vector3.forward;
        }

        applied = StancePose();
        fromPose = applied;

        CacheSoles();
        BuildTrail();
    }

    // A short ribbon on the tip sells the arc even when the camera is behind the player.
    // In Boss Lab the TrailRenderer is authored in the scene on "Blade tip"; reuse it
    // (and keep its authored material/widths) instead of building a second one.
    void BuildTrail()
    {
        if (!tipPoint) return;
        var existing = tipPoint.GetComponent<TrailRenderer>();
        if (existing)
        {
            trail = existing;
            trail.emitting = false;
            return;
        }
        var go = new GameObject("Blade trail");
        go.transform.SetParent(tipPoint, false);
        trail = go.AddComponent<TrailRenderer>();
        trail.sharedMaterial = trailMaterial;
        trail.time = trailSeconds;
        trail.minVertexDistance = 0.025f;
        trail.numCapVertices = 2;
        trail.alignment = LineAlignment.View;
        trail.textureMode = LineTextureMode.Stretch;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.startWidth = trailWidth;
        trail.endWidth = 0f;
        trail.colorGradient = FadeGradient();
        trail.emitting = false;
    }

    static Gradient FadeGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.55f, 0.45f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    public void SetTrailMaterial(Material mat)
    {
        trailMaterial = mat;
        if (trail) trail.sharedMaterial = mat;
    }

    public void TrailOn()
    {
        if (!trail) return;
        trail.Clear();
        trail.emitting = true;
    }

    public void TrailOff()
    {
        if (trail) trail.emitting = false;
    }

    // Called whenever the state changes: the next animation starts from what is on screen.
    public void Capture() => fromPose = applied;

    // Always-on motion. Recorded here and folded into the next pose application.
    public void Drift(float time) => driftTime = time;

    // Floor line used to keep the sabatons from clipping during any pose blend.
    public void SetGround(float y) => groundY = y;

    public void Idle(float time)
    {
        Pose p = StancePose();

        // Heavy, readable breathing on top of the stance: the chest heaves, the
        // shoulders ride with it and the blade floats. Tuned for a low-poly
        // silhouette where subtle motion disappears at camera distance.
        float breath = Mathf.Sin(time * 2.6f);
        float sway = Mathf.Sin(time * 1.15f + 1.1f);

        // Chest, head, shoulders and blade carry the breathing. The lower body
        // stays put so both sabatons remain planted on the scaled stance.
        p.torso.x += breath * 3.3f;
        p.torso.y += sway * 3.0f;
        p.head.x -= breath * 2.4f;
        p.head.y -= sway * 3.0f;
        p.skirt.x += breath * 1.8f;

        p.shoulderL.z += breath * 2.4f;
        p.shoulderR.z -= breath * 2.4f;
        p.armL.x += breath * 3.5f;
        p.armR.x += breath * 2.5f;
        p.blade += new Vector3(0f, breath * 0.035f, sway * 0.030f);

        Apply(applied, p, 1f - Mathf.Exp(-4f * Time.deltaTime));
    }

    // Heavy armored locomotion. The leg phase comes from the distance the root
    // actually travelled (see Boss2.Chase), so stride length and speed stay in
    // sync. StancePose and all attack poses are left untouched: this only adds
    // a gait on top of the stance, and the attack states capture whatever is on
    // screen when they start.
    public void Locomote(LocomotionInput m)
    {
        float gait = Mathf.Clamp01(m.gait);
        if (gait <= 0.0001f)
        {
            Idle(m.time);
            return;
        }

        Pose p = StancePose();

        float swing = Mathf.Sin(m.phase);
        float cos = Mathf.Cos(m.phase);
        float stride = m.stride * gait;

        // Legs swing in opposition around the authored stance.
        p.thighL.x += -swing * stride;
        p.thighR.x += swing * stride;

        // Swing leg folds as it travels forward (left leads on the cos-positive
        // half), giving a deliberate, heavy heel lift instead of a stiff scissor.
        float liftL = Mathf.Max(0f, cos) * gait;
        float liftR = Mathf.Max(0f, -cos) * gait;
        p.thighL.x += -m.kneeLift * m.thighLiftScale * liftL;
        p.thighR.x += -m.kneeLift * m.thighLiftScale * liftR;
        p.shinL.x += m.kneeLift * liftL;
        p.shinR.x -= m.kneeLift * liftR;

        // Weight: at the long ends of the step the knees give and the hips sink
        // onto the support leg. The sole snap below converts that fold into the
        // visible bob while keeping the sabatons on the floor.
        float support = 0.5f - 0.5f * Mathf.Cos(2f * m.phase);
        float bob = m.bob * gait * support;
        if (bob > 0f)
        {
            p.shinL.x += bob * m.bobKneePerMetre;
            p.shinR.x -= bob * m.bobKneePerMetre;
        }

        // Counter-swing: left foot forward pulls the sword shoulder back and the
        // shield shoulder forward, so the walk never reads as same-side.
        float arm = m.armSwing * gait;
        p.armR.x -= arm * swing;
        p.armL.x += arm * swing;
        p.shoulderR.x -= arm * m.shoulderSwingScale * swing;
        p.shoulderL.x += arm * m.shoulderSwingScale * swing;

        // Torso sway / twist against the stepping leg; the head keeps looking
        // down the walk instead of being dragged around.
        p.torso.y += -m.torsoTwist * gait * swing;
        p.torso.z += m.torsoLean * gait * swing;
        p.head.y += m.torsoTwist * m.headTwistScale * gait * swing;
        p.head.z -= m.torsoLean * m.headLeanScale * gait * swing;
        p.body.y += m.torsoTwist * m.bodyTwistScale * gait * swing;
        p.body.x += m.runLean;
        p.torso.x += Mathf.Sin(m.time * m.chestBreathRate) * gait * m.chestBreathAmount;

        float blend = m.blendTime <= 0.001f
            ? 1f
            : Mathf.Clamp01(Time.deltaTime / m.blendTime);
        Apply(applied, p, blend);

        // Walking has no flight phase: the lowest sole is the support foot, so
        // let the hips ride its exact height. This both removes the bounce that
        // would float the boss and turns knee fold into the visible body bob.
        SettleFeet(groundY, true);
    }

    // Guards the soles against the sampled floor. When plant is true the lowest
    // sole is snapped exactly onto it (walk); otherwise the body is only lifted
    // out of the floor and authored airborne poses are left alone (attacks).
    void SettleFeet(float floorY, bool plant)
    {
        if (!body || float.IsInfinity(floorY)) return;

        float low = LowestSoleY();
        if (float.IsInfinity(low)) return;

        float lift = floorY - low;
        if (!plant && lift <= 0.0005f) return;
        if (Mathf.Abs(lift) < 0.0005f) return;

        body.localPosition += Vector3.up * lift;
        applied.bodyOffset.y += lift;
    }

    float LowestSoleY()
    {
        float y = float.PositiveInfinity;
        y = MinRendererY(soleL, y);
        y = MinRendererY(soleR, y);
        return y;
    }

    static float MinRendererY(Renderer[] renderers, float y)
    {
        if (renderers == null) return y;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r && r.enabled) y = Mathf.Min(y, r.bounds.min.y);
        }
        return y;
    }

    void CacheSoles()
    {
        soleL = footL ? footL.GetComponentsInChildren<Renderer>(true) : null;
        soleR = footR ? footR.GetComponentsInChildren<Renderer>(true) : null;
    }

    // A1: coiled overhead diagonal cut from the right shoulder.
    public void Windup(float t)
    {
        // Snaps into the coil almost immediately, then holds the taut pose.
        float reach = EaseOutExpo(t);
        float tremble = Mathf.Clamp01((t - 0.55f) / 0.45f);
        Pose p = ProbeWindupPose();
        p.body += new Vector3(Mathf.Sin(Time.time * 47f) * 0.5f,
            Mathf.Sin(Time.time * 41f) * 0.4f,
            Mathf.Sin(Time.time * 53f) * 0.5f) * tremble;
        p.torso += new Vector3(Mathf.Sin(Time.time * 39f) * 0.4f, 0f, 0f) * tremble;
        p.blade += new Vector3(Mathf.Sin(Time.time * 44f), 0f, Mathf.Cos(Time.time * 37f)) * 0.012f * tremble;
        Apply(fromPose, p, reach);
    }

    public void Slash(float t)
    {
        // Slow wind, explosive release, then the blade carries past the target.
        Apply(fromPose, ProbeSlashOvershootPose(), EaseInOutExpo(t));
    }

    public void Recover(float t)
    {
        // Pulls back fast out of the overshoot, then settles slowly into the guard.
        Apply(fromPose, StancePose(), EaseOutCubic(t));
    }

    // A2: collects the follow-through and rips a rising cut back across the body.
    public void A2Windup(float t)
    {
        Apply(fromPose, ProbeA2WindupPose(), EaseOutExpo(t));
    }

    public void A2Slash(float t)
    {
        Apply(fromPose, ProbeA2SlashOvershootPose(), EaseInOutExpo(t));
    }

    public void A2Recover(float t)
    {
        Apply(fromPose, StancePose(), EaseOutCubic(t));
    }

    // Heavy: both hands haul the blade overhead, then a full-body chop into the floor.
    public void HeavyWindup(float t)
    {
        // Hauls the blade up early, then hangs at the top with a heavy tremble.
        float reach = EaseOutExpo(t);
        float tremble = Mathf.Clamp01((t - 0.55f) / 0.45f);
        Pose p = HeavyWindupPose();
        p.body += new Vector3(Mathf.Sin(Time.time * 43f) * 0.6f,
            Mathf.Sin(Time.time * 37f) * 0.4f,
            Mathf.Sin(Time.time * 49f) * 0.6f) * tremble;
        p.torso += new Vector3(Mathf.Sin(Time.time * 33f) * 0.5f, 0f, 0f) * tremble;
        p.blade += new Vector3(Mathf.Sin(Time.time * 47f), 0f, Mathf.Cos(Time.time * 39f)) * 0.02f * tremble;
        Apply(fromPose, p, reach);
    }

    public void HeavySlash(float t)
    {
        Apply(fromPose, HeavySlashOvershootPose(), EaseInOutExpo(t));
    }

    // The blade is on the floor: the body keeps sinking a little so the hit reads as weight.
    public void HeavyImpact(float t)
    {
        Pose p = HeavySlamPose();
        // The slam pose is already solved to sit on the floor; sinking the body
        // further would push both the sabatons and the blade through it.
        p.body.x += 4f;
        p.torso.x += 3f;
        p.skirt.x += 4f;
        Apply(fromPose, p, EaseOutCubic(t));
    }

    public void HeavyRecover(float t)
    {
        Apply(fromPose, StancePose(), EaseOutCubic(t));
    }

    // Distance from a point to the blade segment, used so the strike lands when
    // the steel actually crosses the player, not on a timer unrelated to the pose.
    public float BladeDistance(Vector3 point)
    {
        if (!gripPoint || !tipPoint) return float.PositiveInfinity;
        Vector3 a = gripPoint.position, ab = tipPoint.position - a;
        float length = ab.sqrMagnitude;
        Vector3 closest = length < 1e-6f ? a : a + ab * Mathf.Clamp01(Vector3.Dot(point - a, ab) / length);
        return Vector3.Distance(point, closest);
    }

    public bool BladeNear(Vector3 point, float radius) => BladeDistance(point) <= radius;

    public Vector3 BladeTip => tipPoint ? tipPoint.position : transform.position;

    // Knocked back by an incoming hit: the whole body is displaced for a beat.
    public void Hurt(Vector3 point, Vector3 incoming)
    {
        if (!body) return;
        Vector3 dir = body.InverseTransformDirection(incoming.normalized);
        hurtOffset += dir * 0.14f;
        hurtEuler += new Vector3(dir.z * 6f, -dir.x * 3f, -dir.x * 5f);
    }

    // Wide archer stance: left leg forward with a soft knee, right leg back and
    // braced. Every attack pose inherits this, so the feet stay planted through
    // the upper-body swings unless a pose overrides them.
    Pose RestPose() => new Pose
    {
        blade = bladeRest,
        thighL = new Vector3(-30f, 0f, 0f),
        shinL = new Vector3(18f, 0f, 0f),
        footL = new Vector3(12f, 0f, 0f),
        thighR = new Vector3(30f, 0f, 0f),
        shinR = new Vector3(-18f, 0f, 0f),
        footR = new Vector3(-12f, 0f, 0f),
    };

    // Default combat stance: deep forward crouch, torso turned well off-axis,
    // sword hand hauled back low, off-hand hanging heavy and straight at the
    // flank. Pushed hard so the stance reads as a silhouette from a distant
    // low-poly camera.
    Pose StancePose()
    {
        Pose p = RestPose();
        // Feet planted at the scaled height: body rolled level, back leg
        // straightened, and raised so both sabatons sit on the floor line.
        p.bodyOffset = new Vector3(0f, -0.034f, 0.02f);
        p.body = new Vector3(10f, 14f, 0f);
        p.torso = new Vector3(12f, 16f, 6f);
        p.head = new Vector3(-12f, -20f, -4f);
        p.skirt = new Vector3(6f, 0f, 0f);
        p.thighR = new Vector3(10f, 0f, 0f);
        p.shinR = new Vector3(-20f, 0f, 0f);
        p.shoulderR = new Vector3(-8f, 0f, 10f);
        p.shoulderL = new Vector3(3f, 0f, -8f);
        p.armR = new Vector3(-34f, 0f, 16f);
        p.elbowR = new Vector3(78f, 0f, 0f);
        // Off-hand hangs plated and nearly straight down from the shoulder:
        // only a small elbow break so the upper arm, bracer and big gauntlet
        // read as one continuous limb at the boss's left flank. Folding the
        // forearm up across the chest kinks the oversized gauntlet at the elbow
        // and reads as a broken arm from the player camera.
        p.armL = new Vector3(-21f, 30f, -21f);
        p.elbowL = new Vector3(0f, 0f, 0f);
        p.handL = new Vector3(0f, 0f, 0f);
        // The extended greatsword now reaches the floor at this angle; hold it
        // low but clear so the tip does not pierce the ground.
        p.blade = new Vector3(0.34f, -0.34f, 0.61f).normalized;
        return p;
    }

    Pose ProbeWindupPose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(0f, 0.02f, -0.14f);
        p.body = new Vector3(-10f, 26f, 8f);
        p.torso = new Vector3(-8f, 24f, 6f);
        p.head = new Vector3(10f, -42f, -6f);
        p.skirt = new Vector3(-12f, 0f, 0f);
        p.shoulderR = new Vector3(-7f, 0f, 10f);
        p.shoulderL = new Vector3(4f, 0f, -8f);
        p.armR = new Vector3(92f, 0f, 18f);
        p.elbowR = new Vector3(108f, 0f, 0f);
        p.armL = new Vector3(30f, 0f, -26f);
        p.elbowL = new Vector3(70f, 0f, 0f);
        p.handL = new Vector3(-10f, 0f, 0f);
        p.blade = new Vector3(0.46f, 0.78f, -0.44f).normalized;
        p.thighL = new Vector3(-32f, 0f, 0f);
        p.shinL = new Vector3(30f, 0f, 0f);
        p.thighR = new Vector3(34f, 0f, 0f);
        p.shinR = new Vector3(-32f, 0f, 0f);
        return p;
    }

    Pose ProbeSlashPose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(0f, -0.06f, 0.46f);
        p.body = new Vector3(11f, -22f, -6f);
        p.torso = new Vector3(9f, -19f, -5f);
        p.head = new Vector3(-6f, 38f, 4f);
        p.skirt = new Vector3(16f, 0f, 0f);
        p.shoulderR = new Vector3(4f, 0f, -10f);
        p.armR = new Vector3(-62f, 0f, -26f);
        p.elbowR = new Vector3(20f, 0f, 0f);
        p.armL = new Vector3(-40f, 0f, -22f);
        p.elbowL = new Vector3(28f, 0f, 0f);
        p.blade = new Vector3(0.02f, -0.42f, 0.91f).normalized;
        p.thighL = new Vector3(-42f, 0f, 0f);
        p.shinL = new Vector3(26f, 0f, 0f);
        p.thighR = new Vector3(40f, 0f, 0f);
        p.shinR = new Vector3(-24f, 0f, 0f);
        return p;
    }

    // The swing keeps travelling past the contact pose: torso, shoulder and
    // sword arm all carry a few degrees further while the off-hand flings out.
    Pose ProbeSlashOvershootPose()
    {
        Pose p = ProbeSlashPose();
        p.bodyOffset.z += 0.08f;
        p.body = new Vector3(15f, -30f, -9f);
        p.torso = new Vector3(12f, -26f, -8f);
        p.head = new Vector3(-9f, 46f, 6f);
        p.skirt = new Vector3(21f, 0f, 0f);
        p.shoulderR = new Vector3(6f, 0f, -15f);
        p.shoulderL = new Vector3(0f, 0f, 10f);
        p.armR = new Vector3(-72f, 0f, -34f);
        p.elbowR = new Vector3(14f, 0f, 0f);
        p.armL = new Vector3(-30f, 0f, -38f);
        p.elbowL = new Vector3(10f, 0f, 0f);
        // Level the cut so the steel crosses a small target at the reach the
        // enlarged boss actually engages from (see TuneBlade tuning).
        p.blade = new Vector3(0.20f, 0.26f, 0.945f).normalized;
        return p;
    }

    Pose ProbeA2WindupPose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(0f, 0.01f, -0.10f);
        p.body = new Vector3(-8f, -30f, -10f);
        p.torso = new Vector3(-6f, -26f, -8f);
        p.head = new Vector3(9f, 46f, 6f);
        p.skirt = new Vector3(-10f, 0f, 0f);
        p.shoulderR = new Vector3(-4f, 0f, -8f);
        p.shoulderL = new Vector3(3f, 0f, 8f);
        p.armR = new Vector3(-30f, 0f, -62f);
        p.elbowR = new Vector3(102f, 0f, 0f);
        p.armL = new Vector3(-26f, 0f, -24f);
        p.elbowL = new Vector3(70f, 0f, 0f);
        p.blade = new Vector3(-0.60f, -0.22f, 0.77f).normalized;
        p.thighL = new Vector3(-30f, 0f, 0f);
        p.shinL = new Vector3(30f, 0f, 0f);
        p.thighR = new Vector3(32f, 0f, 0f);
        p.shinR = new Vector3(-32f, 0f, 0f);
        return p;
    }

    Pose ProbeA2SlashPose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(0f, -0.05f, 0.62f);
        p.body = new Vector3(9f, 26f, 6f);
        p.torso = new Vector3(7f, 22f, 5f);
        p.head = new Vector3(-5f, -42f, -4f);
        p.skirt = new Vector3(15f, 0f, 0f);
        p.shoulderR = new Vector3(-3f, 0f, -12f);
        p.shoulderL = new Vector3(2f, 0f, -4f);
        p.armR = new Vector3(10f, 0f, 64f);
        p.elbowR = new Vector3(22f, 0f, 0f);
        p.armL = new Vector3(-16f, 0f, -30f);
        p.elbowL = new Vector3(26f, 0f, 0f);
        p.blade = new Vector3(0.10f, 0.50f, 0.86f).normalized;
        p.thighL = new Vector3(-44f, 0f, 0f);
        p.shinL = new Vector3(24f, 0f, 0f);
        p.thighR = new Vector3(42f, 0f, 0f);
        p.shinR = new Vector3(-26f, 0f, 0f);
        return p;
    }

    Pose ProbeA2SlashOvershootPose()
    {
        Pose p = ProbeA2SlashPose();
        p.bodyOffset.z += 0.08f;
        p.body = new Vector3(13f, 34f, 9f);
        p.torso = new Vector3(10f, 28f, 8f);
        p.head = new Vector3(-8f, -52f, -6f);
        p.skirt = new Vector3(20f, 0f, 0f);
        p.shoulderR = new Vector3(-4f, 0f, -17f);
        p.shoulderL = new Vector3(4f, 0f, -10f);
        p.armR = new Vector3(16f, 0f, 78f);
        p.elbowR = new Vector3(12f, 0f, 0f);
        p.armL = new Vector3(-26f, 0f, -44f);
        p.elbowL = new Vector3(16f, 0f, 0f);
        p.blade = new Vector3(0.15f, 0.10f, 0.98f).normalized;
        return p;
    }

    Pose HeavyWindupPose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(0f, 0.08f, -0.16f);
        p.body = new Vector3(-17f, -5f, 5f);
        p.torso = new Vector3(-12f, -8f, 4f);
        p.head = new Vector3(14f, 10f, -2f);
        p.skirt = new Vector3(-15f, 0f, 0f);
        p.shoulderR = new Vector3(-11f, 0f, 9f);
        p.shoulderL = new Vector3(-11f, 0f, -9f);
        p.armR = new Vector3(156f, 0f, 12f);
        p.elbowR = new Vector3(108f, 0f, 0f);
        p.armL = new Vector3(150f, 0f, -12f);
        p.elbowL = new Vector3(100f, 0f, 0f);
        p.handL = new Vector3(-32f, 0f, 0f);
        p.blade = new Vector3(0.04f, 0.92f, -0.38f).normalized;
        p.thighL = new Vector3(-26f, 0f, 0f);
        p.shinL = new Vector3(44f, 0f, 0f);
        p.thighR = new Vector3(26f, 0f, 0f);
        p.shinR = new Vector3(-44f, 0f, 0f);
        return p;
    }

    Pose HeavySlamPose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(0f, -0.18f, 0.40f);
        p.body = new Vector3(24f, 0f, 0f);
        p.torso = new Vector3(16f, 0f, 0f);
        p.head = new Vector3(-13f, 0f, 0f);
        p.skirt = new Vector3(22f, 0f, 0f);
        p.shoulderR = new Vector3(9f, 0f, -7f);
        p.shoulderL = new Vector3(4f, 0f, -14f);
        p.armR = new Vector3(44f, 0f, -8f);
        p.elbowR = new Vector3(20f, 0f, 0f);
        p.armL = new Vector3(6f, 0f, -40f);
        p.elbowL = new Vector3(24f, 0f, 0f);
        p.handL = new Vector3(-14f, 0f, 0f);
        // Scaled slam: the blade is nearly level in body space, which the 28-degree
        // body pitch turns into a ~36-degree chop whose tip mesh just touches the
        // floor instead of sinking a metre through it.
        p.blade = new Vector3(0f, -0.11f, 0.75f).normalized;
        // Deep lunge solved so both sabatons stay planted at the slam height.
        p.thighL = new Vector3(-75f, 0f, 0f);
        p.shinL = new Vector3(55f, 0f, 0f);
        p.thighR = new Vector3(10f, 0f, 0f);
        p.shinR = new Vector3(-10f, 0f, 0f);
        return p;
    }

    // The slam bottoms out a touch past the contact pose; HeavyImpact then
    // settles it the rest of the way into the floor.
    Pose HeavySlashOvershootPose()
    {
        Pose p = HeavySlamPose();
        p.bodyOffset.z += 0.06f;
        p.body.x += 4f;
        p.torso.x += 3f;
        p.skirt.x += 3f;
        p.shoulderR.z -= 2f;
        p.armR.x += 4f;
        p.elbowR.x -= 4f;
        return p;
    }

    // Pose sampling for swept hit checks: same pose evaluation as PlayMove
    // without aging the hurt recoil once per sub-sample.
    bool samplingMove;

    public void SampleMove(Boss2MoveId id, Boss2MovePhase phase, float t)
    {
        samplingMove = true;
        PlayMove(id, phase, t);
        samplingMove = false;
    }

    void Apply(Pose a, Pose b, float t)
    {
        if (!samplingMove) DecayHurt();
        Pose n = Blend(a, b, t);

        // Keep the feet flat: the ankle counter-rotates against the thigh + shin.
        n.footL.x = -(n.thighL.x + n.shinL.x);
        n.footR.x = -(n.thighR.x + n.shinR.x);
        applied = n;

        if (body)
        {
            body.localPosition = bodyRestPos + n.bodyOffset + hurtOffset;
            body.localRotation = bodyRest * Quaternion.Euler(n.body + hurtEuler);
        }
        Set(torso, torsoRest, n.torso);
        Set(head, headRest, n.head);
        Set(skirt, skirtRest, n.skirt);

        float sway = Mathf.Sin(driftTime * 1.6f) * 1.2f;
        Set(shoulderL, shoulderLRest, n.shoulderL + new Vector3(0f, 0f, sway));
        Set(shoulderR, shoulderRRest, n.shoulderR + new Vector3(0f, 0f, -sway));

        Set(armL, armLRest, n.armL);
        Set(armR, armRRest, n.armR);
        Set(elbowL, elbowLRest, n.elbowL);
        Set(elbowR, elbowRRest, n.elbowR);
        Set(handL, handLRest, n.handL);

        Set(thighL, thighLRest, n.thighL);
        Set(thighR, thighRRest, n.thighR);
        Set(shinL, shinLRest, n.shinL);
        Set(shinR, shinRRest, n.shinR);
        Set(footL, footLRest, n.footL);
        Set(footR, footRRest, n.footR);

        AimBlade(n.blade);

        if (halo)
            halo.localRotation = haloRest * Quaternion.Euler(
                Mathf.Sin(driftTime * 0.9f) * 4f, Mathf.Sin(driftTime * 0.6f) * 10f, 0f);

        // Poses and their blends are authored above the floor, but some
        // recovery blends pass a few centimetres through it. Nudge the whole
        // body up only when a sole actually goes under the sampled floor.
        SettleFeet(groundY, false);
    }

    // The wrist solves the blade direction. It keeps the roll the sword rests with,
    // so the guard stays readable while the edge tracks the authored arc.
    void AimBlade(Vector3 dir)
    {
        if (!handR || !elbowR || !body) return;
        if (bladeInHand.sqrMagnitude < 1e-6f) return;
        Vector3 want = elbowR.InverseTransformDirection(body.TransformDirection(dir.normalized));
        handR.localRotation = Quaternion.FromToRotation(bladeInHand, want);
    }

    void DecayHurt()
    {
        float k = 1f - Mathf.Exp(-16f * Time.deltaTime);
        hurtOffset = Vector3.Lerp(hurtOffset, Vector3.zero, k);
        hurtEuler = Vector3.Lerp(hurtEuler, Vector3.zero, k);
    }

    static void Set(Transform part, Quaternion rest, Vector3 euler)
    {
        if (part) part.localRotation = rest * Quaternion.Euler(euler);
    }

    static Pose Blend(Pose a, Pose b, float t)
    {
        Pose p = new Pose
        {
            bodyOffset = Vector3.Lerp(a.bodyOffset, b.bodyOffset, t),
            body = Vector3.Lerp(a.body, b.body, t),
            torso = Vector3.Lerp(a.torso, b.torso, t),
            head = Vector3.Lerp(a.head, b.head, t),
            skirt = Vector3.Lerp(a.skirt, b.skirt, t),
            shoulderL = Vector3.Lerp(a.shoulderL, b.shoulderL, t),
            shoulderR = Vector3.Lerp(a.shoulderR, b.shoulderR, t),
            armL = Vector3.Lerp(a.armL, b.armL, t),
            armR = Vector3.Lerp(a.armR, b.armR, t),
            elbowL = Vector3.Lerp(a.elbowL, b.elbowL, t),
            elbowR = Vector3.Lerp(a.elbowR, b.elbowR, t),
            handL = Vector3.Lerp(a.handL, b.handL, t),
            thighL = Vector3.Lerp(a.thighL, b.thighL, t),
            thighR = Vector3.Lerp(a.thighR, b.thighR, t),
            shinL = Vector3.Lerp(a.shinL, b.shinL, t),
            shinR = Vector3.Lerp(a.shinR, b.shinR, t),
            footL = Vector3.Lerp(a.footL, b.footL, t),
            footR = Vector3.Lerp(a.footR, b.footR, t),
            blade = SlerpDir(a.blade, b.blade, t)
        };
        return p;
    }

    static Vector3 SlerpDir(Vector3 a, Vector3 b, float t)
    {
        if (a.sqrMagnitude < 1e-6f) return b;
        if (b.sqrMagnitude < 1e-6f) return a;
        a.Normalize();
        b.Normalize();
        if (Vector3.Dot(a, b) > 0.9995f) return Vector3.Lerp(a, b, t).normalized;
        if (Vector3.Dot(a, b) < -0.9995f) return a;
        return Vector3.Slerp(a, b, t).normalized;
    }

    // Snaps to the pose early, then hangs there: used for windups so the coil
    // arrives fast and the last stretch is a taut, trembling hold.
    static float EaseOutExpo(float t)
    {
        t = Mathf.Clamp01(t);
        return t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
    }

    // Slow off the windup, then an almost instantaneous release through the arc.
    static float EaseInOutExpo(float t)
    {
        t = Mathf.Clamp01(t);
        if (t <= 0f) return 0f;
        if (t >= 1f) return 1f;
        return t < 0.5f
            ? 0.5f * Mathf.Pow(2f, 20f * t - 10f)
            : 1f - 0.5f * Mathf.Pow(2f, -20f * t + 10f);
    }

    // Fast initial pull-back that eases into the final pose: recovery inertia.
    static float EaseOutCubic(float t)
    {
        t = 1f - Mathf.Clamp01(t);
        return 1f - t * t * t;
    }
}
