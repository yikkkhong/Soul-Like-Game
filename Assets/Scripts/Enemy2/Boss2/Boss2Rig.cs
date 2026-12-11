using UnityEngine;

// Procedural animation for the Hollow Duelist.
// The whole attack is authored as one pose: hips, chest, head, shoulders, arms,
// elbows and the wrist that carries the sword. Poses are captured on every
// state change and blended from the pose actually on screen, so chains and
// recoveries never snap back to rest.
public class Boss2Rig : MonoBehaviour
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

    [Header("Driving")]
    [Tooltip("When on, the AnimatorController drives every bone and all procedural posing " +
             "is skipped. Blade queries, trails, hitstop and combat logic keep working.")]
    public bool useAnimator = true;

    [Header("Legs")]
    [Tooltip("True when legs and the proportion refit were baked into the scene " +
             "(Tools > Boss2 > 1. Bake Rig To Scene). Awake then reuses the scene " +
             "nodes instead of regenerating or rescaling them.")]
    public bool rigBakedInScene = false;
    public float hipY = -0.05f;
    public float legThickness = 0.22f;

    struct Pose
    {
        public Vector3 bodyOffset;
        public Vector3 body, torso, head, skirt;
        public Vector3 shoulderL, shoulderR;
        public Vector3 armL, armR, elbowL, elbowR, handL;
        public Vector3 thighL, thighR, shinL, shinR, footL, footR;
        public Vector3 blade;
    }

    Vector3 bodyRestPos;
    Quaternion bodyRest, torsoRest, headRest, skirtRest, haloRest;
    Quaternion shoulderLRest, shoulderRRest;
    Quaternion armLRest, armRRest, elbowLRest, elbowRRest, handLRest;
    Quaternion thighLRest, thighRRest, shinLRest, shinRRest, footLRest, footRRest;
    Transform hipL, hipR, thighL, thighR, kneeL, kneeR, shinL, shinR, footL, footR;
    Transform gripPoint, tipPoint;
    TrailRenderer trail;
    Vector3 bladeRest;
    Vector3 bladeInHand;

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

        // A baked rig may exist even when the flag was not saved (for example if
        // the scene was reloaded after baking). Detect the scene nodes so Play
        // Mode never stacks a second pair of legs or repeats RefitProportions.
        bool bakedLegsPresent = HasBakedLegs();

        if (bakedLegsPresent)
        {
            BindBakedLegs();
            if (!rigBakedInScene)
            {
                rigBakedInScene = true;
                Debug.LogWarning("Boss2Rig: baked legs were found while rigBakedInScene was off. " +
                                 "Using the existing rig; enable rigBakedInScene and save the scene.", this);
            }
        }
        else if (rigBakedInScene)
        {
            Debug.LogWarning("Boss2Rig: rigBakedInScene is on but Hip L/R are missing. " +
                             "Building legs only; proportions stay as baked.", this);
            BuildLegs();
        }

        applied = StancePose();
        fromPose = applied;

        if (!rigBakedInScene)
        {
            RefitProportions();
            BuildLegs();
        }
        BuildTrail();
    }

    bool HasBakedLegs()
    {
        if (!body) return false;
        return body.Find("Hip L") != null || body.Find("Hip R") != null;
    }

    // Reuses the leg hierarchy that the Editor bake wrote into the scene, so
    // Play Mode neither rescales proportions a second time nor builds a second
    // pair of legs.
    void BindBakedLegs()
    {
        if (!body) return;

        hipL = body.Find("Hip L");
        hipR = body.Find("Hip R");

        if (hipL)
        {
            thighL = hipL.Find("Thigh L");
            if (thighL) kneeL = thighL.Find("Knee L");
            if (kneeL) shinL = kneeL.Find("Shin L");
            if (shinL) footL = shinL.Find("Foot L");
        }
        if (hipR)
        {
            thighR = hipR.Find("Thigh R");
            if (thighR) kneeR = thighR.Find("Knee R");
            if (kneeR) shinR = kneeR.Find("Shin R");
            if (shinR) footR = shinR.Find("Foot R");
        }

        if (!hipL || !hipR)
            Debug.LogWarning("Boss2Rig: rigBakedInScene is on but Hip L/R were not found. " +
                             "Re-run Tools > Boss2 > 1. Bake Rig To Scene.", this);

        CacheLegRest();
    }

    // Pulls the silhouette toward a tall, narrow-waisted knight: hides the old
    // floor-length skirt blocks, slims the waist, lifts the head off the chest
    // and stretches the arms so the L-shaped elbows clear the torso.
    // Public so the Editor baker can run it once in Edit Mode; Awake also calls
    // it when rigBakedInScene is off.
    public void RefitProportions()
    {
        // 1. Remove the old lower-body skirt/robe blocks sitting between the legs.
        if (skirt)
            for (int i = 0; i < skirt.childCount; i++)
                skirt.GetChild(i).gameObject.SetActive(false);

        // 2. Narrow waist + belt against the broad chest = inverted triangle.
        if (torso)
        {
            var waist = torso.Find("Waist");
            if (waist) waist.localScale = new Vector3(waist.localScale.x * 0.72f, waist.localScale.y, waist.localScale.z * 0.74f);
            var belt = torso.Find("Belt");
            if (belt) belt.localScale = new Vector3(belt.localScale.x * 0.80f, belt.localScale.y, belt.localScale.z * 0.78f);
            var neck = torso.Find("Neck");
            if (neck) neck.localScale = new Vector3(neck.localScale.x, neck.localScale.y * 2.2f, neck.localScale.z);
        }

        // 3. Lift and shrink the head a touch; keep the halo at its old size.
        if (head)
        {
            head.localPosition += new Vector3(0f, 0.06f, 0f);
            head.localScale *= 0.9f;
            if (halo) halo.localScale *= 1.111f;
        }

        // 4. Push the shoulders out so folded elbows read outside the body line.
        if (shoulderR) shoulderR.localPosition += new Vector3(0.06f, 0f, 0f);
        if (shoulderL) shoulderL.localPosition += new Vector3(-0.06f, 0f, 0f);

        LongArm(armL, elbowL, handL);
        LongArm(armR, elbowR, handR);
    }

    static void LongArm(Transform arm, Transform elbow, Transform hand)
    {
        if (arm)
        {
            var upper = arm.Find("Upper arm");
            if (upper)
            {
                var s = upper.localScale;
                upper.localScale = new Vector3(s.x * 0.80f, s.y * 1.30f, s.z * 0.80f);
                var p = upper.localPosition;
                upper.localPosition = new Vector3(p.x * 1.05f, p.y + 0.05f, p.z);
            }
        }
        if (elbow)
        {
            var p = elbow.localPosition;
            elbow.localPosition = new Vector3(p.x + Mathf.Sign(p.x) * 0.05f, p.y - 0.05f, p.z);
            var joint = elbow.Find("Elbow");
            if (joint)
            {
                var s = joint.localScale;
                joint.localScale = new Vector3(s.x * 1.15f, s.y * 0.95f, s.z * 1.05f);
            }
        }
        if (hand)
        {
            var gauntlet = hand.Find("Gauntlet");
            if (gauntlet)
            {
                var s = gauntlet.localScale;
                gauntlet.localScale = new Vector3(s.x * 0.82f, s.y * 1.32f, s.z * 0.82f);
            }
        }
    }

    // Two low-poly legs (thigh + shin + foot) so the boss reads as standing on
    // the floor instead of floating. The feet are placed by raycasting down to
    // the walkable surface; no colliders are added to the legs.
    public void BuildLegs()
    {
        if (!body) return;

        Material mat = null;
        if (torso) { var r = torso.GetComponentInChildren<MeshRenderer>(); if (r) mat = r.sharedMaterial; }
        if (!mat && body) { var r = body.GetComponentInChildren<MeshRenderer>(); if (r) mat = r.sharedMaterial; }

        float ground = -1.55f; // fallback distance below the body pivot
        var origin = body.position;
        float best = float.NegativeInfinity;
        foreach (var h in Physics.RaycastAll(origin, Vector3.down, 6f))
        {
            var t = h.collider.transform;
            if (t == transform || t.IsChildOf(transform)) continue;
            if (h.point.y > best) best = h.point.y;
        }
        if (best > float.NegativeInfinity) ground = best - origin.y;

        float legLen = Mathf.Abs(ground - hipY);
        float thighLen = legLen * 0.5f;
        float shinLen = legLen * 0.5f;

        hipL = MakeLegPivot("Hip L", body, new Vector3(-0.30f, hipY, 0f));
        hipR = MakeLegPivot("Hip R", body, new Vector3(0.30f, hipY, 0f));

        thighL = MakeLegPivot("Thigh L", hipL);
        kneeL = MakeLegPivot("Knee L", thighL, new Vector3(0f, -thighLen, 0f));
        shinL = MakeLegPivot("Shin L", kneeL);
        footL = MakeLegPivot("Foot L", shinL, new Vector3(0f, -shinLen, 0f));
        MakeLegMesh("Thigh L mesh", thighL, new Vector3(0f, -thighLen * 0.5f, 0f), new Vector3(legThickness, thighLen, legThickness), mat);
        MakeLegMesh("Shin L mesh", shinL, new Vector3(0f, -shinLen * 0.5f, 0f), new Vector3(legThickness, shinLen, legThickness), mat);
        MakeLegMesh("Foot L mesh", footL, new Vector3(0f, legThickness * 0.4f, 0.14f), new Vector3(legThickness * 1.15f, legThickness * 0.55f, 0.34f), mat);

        thighR = MakeLegPivot("Thigh R", hipR);
        kneeR = MakeLegPivot("Knee R", thighR, new Vector3(0f, -thighLen, 0f));
        shinR = MakeLegPivot("Shin R", kneeR);
        footR = MakeLegPivot("Foot R", shinR, new Vector3(0f, -shinLen, 0f));
        MakeLegMesh("Thigh R mesh", thighR, new Vector3(0f, -thighLen * 0.5f, 0f), new Vector3(legThickness, thighLen, legThickness), mat);
        MakeLegMesh("Shin R mesh", shinR, new Vector3(0f, -shinLen * 0.5f, 0f), new Vector3(legThickness, shinLen, legThickness), mat);
        MakeLegMesh("Foot R mesh", footR, new Vector3(0f, legThickness * 0.4f, 0.14f), new Vector3(legThickness * 1.15f, legThickness * 0.55f, 0.34f), mat);

        CacheLegRest();
    }

    void CacheLegRest()
    {
        if (thighL) thighLRest = thighL.localRotation;
        if (thighR) thighRRest = thighR.localRotation;
        if (shinL) shinLRest = shinL.localRotation;
        if (shinR) shinRRest = shinR.localRotation;
        if (footL) footLRest = footL.localRotation;
        if (footR) footRRest = footR.localRotation;
    }

    static Transform MakeLegPivot(string name, Transform parent, Vector3? localPos = null)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        if (localPos.HasValue) t.localPosition = localPos.Value;
        return t;
    }

    static void MakeLegMesh(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        var col = go.GetComponent<Collider>();
        if (col) DestroyImmediate(col);
        var t = go.transform;
        t.SetParent(parent, false);
        t.localPosition = localPos;
        t.localScale = localScale;
        var mr = go.GetComponent<MeshRenderer>();
        if (mr && mat) mr.sharedMaterial = mat;
    }

    // A short ribbon on the tip sells the arc even when the camera is behind the player.
    void BuildTrail()
    {
        if (!tipPoint) return;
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

    public void Idle(float time)
    {
        if (useAnimator) return;
        Pose p = StancePose();

        // Heavy, readable breathing on top of the stance: the chest heaves, the
        // shoulders ride with it and the blade floats. Tuned for a low-poly
        // silhouette where subtle motion disappears at camera distance.
        float breath = Mathf.Sin(time * 2.6f);
        float sway = Mathf.Sin(time * 1.15f + 1.1f);

        p.bodyOffset.y += breath * 0.05f;
        p.body.x += breath * 2.7f;
        p.body.z += sway * 2.4f;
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

        // Knees absorb the chest rise/sink so the feet stay planted.
        p.shinL.x += breath * 4f;
        p.shinR.x -= breath * 4f;

        Apply(applied, p, 1f - Mathf.Exp(-4f * Time.deltaTime));
    }

    // A1: coiled overhead diagonal cut from the right shoulder.
    public void Windup(float t)
    {
        if (useAnimator) return;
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
        if (useAnimator) return;
        // Slow wind, explosive release, then the blade carries past the target.
        Apply(fromPose, ProbeSlashOvershootPose(), EaseInOutExpo(t));
    }

    public void Recover(float t)
    {
        if (useAnimator) return;
        // Pulls back fast out of the overshoot, then settles slowly into the guard.
        Apply(fromPose, StancePose(), EaseOutCubic(t));
    }

    // A2: collects the follow-through and rips a rising cut back across the body.
    public void A2Windup(float t)
    {
        if (useAnimator) return;
        Apply(fromPose, ProbeA2WindupPose(), EaseOutExpo(t));
    }

    public void A2Slash(float t)
    {
        if (useAnimator) return;
        Apply(fromPose, ProbeA2SlashOvershootPose(), EaseInOutExpo(t));
    }

    public void A2Recover(float t)
    {
        if (useAnimator) return;
        Apply(fromPose, StancePose(), EaseOutCubic(t));
    }

    // Heavy: both hands haul the blade overhead, then a full-body chop into the floor.
    public void HeavyWindup(float t)
    {
        if (useAnimator) return;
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
        if (useAnimator) return;
        Apply(fromPose, HeavySlashOvershootPose(), EaseInOutExpo(t));
    }

    // The blade is on the floor: the body keeps sinking a little so the hit reads as weight.
    public void HeavyImpact(float t)
    {
        if (useAnimator) return;
        Pose p = HeavySlamPose();
        p.bodyOffset.y -= 0.09f;
        p.body.x += 4f;
        p.torso.x += 3f;
        p.skirt.x += 4f;
        Apply(fromPose, p, EaseOutCubic(t));
    }

    public void HeavyRecover(float t)
    {
        if (useAnimator) return;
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
        if (useAnimator) return;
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
    // sword hand hauled back low, off-hand bent up as a forward guard. Pushed
    // hard so the stance reads as a silhouette from a distant low-poly camera.
    Pose StancePose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(0f, -0.09f, 0.02f);
        p.body = new Vector3(10f, 14f, 8f);
        p.torso = new Vector3(12f, 16f, 6f);
        p.head = new Vector3(-12f, -20f, -4f);
        p.skirt = new Vector3(6f, 0f, 0f);
        p.shoulderR = new Vector3(-8f, 0f, 10f);
        p.shoulderL = new Vector3(3f, 0f, -8f);
        p.armR = new Vector3(-34f, 0f, 16f);
        p.elbowR = new Vector3(78f, 0f, 0f);
        p.armL = new Vector3(26f, 0f, -30f);
        p.elbowL = new Vector3(92f, 0f, 0f);
        p.handL = new Vector3(-12f, 0f, 0f);
        p.blade = new Vector3(0.34f, -0.72f, 0.61f).normalized;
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
        p.blade = new Vector3(0.06f, -0.50f, 0.86f).normalized;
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
        p.blade = new Vector3(0.16f, 0.60f, 0.78f).normalized;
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
        p.blade = new Vector3(0f, -0.66f, 0.75f).normalized;
        p.thighL = new Vector3(-55f, 0f, 0f);
        p.shinL = new Vector3(34f, 0f, 0f);
        p.thighR = new Vector3(52f, 0f, 0f);
        p.shinR = new Vector3(-20f, 0f, 0f);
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

    void Apply(Pose a, Pose b, float t)
    {
        if (useAnimator) return;
        DecayHurt();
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
    }

    // The wrist solves the blade direction. It keeps the roll the sword rests with,
    // so the guard stays readable while the edge tracks the authored arc.
    void AimBlade(Vector3 dir)
    {
        if (useAnimator) return;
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
