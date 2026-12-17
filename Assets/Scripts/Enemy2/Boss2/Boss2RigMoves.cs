using UnityEngine;

// Phase-based entry point used by the Boss2 move tree. This file is dispatch
// only: every pose, easing curve and blend still lives untouched in Boss2Rig.cs,
// and the old per-state methods (Windup, Slash, Recover, ...) remain the single
// source of truth for the animation itself.
public partial class Boss2Rig
{
    [Header("Finisher settle")]
    [Tooltip("Extra forward pitch (degrees) on top of the stance while the light chain winds down.")]
    [SerializeField] float lightFinisherSag = 4f;
    [Tooltip("Extra forward pitch (degrees) on top of the stance while the heavy chain winds down.")]
    [SerializeField] float heavyFinisherSag = 8f;
    [Tooltip("Extra forward pitch (degrees) after the mid thrust has spent its reach.")]
    [SerializeField] float thrustFinisherSag = 6f;
    [Tooltip("Extra forward pitch (degrees) while broken posture leaves the boss doubled over.")]
    [SerializeField] float poiseStaggerSag = 14f;
    [Tooltip("Extra forward pitch (degrees) after the far rush chain spends its momentum.")]
    [SerializeField] float farFinisherSag = 5f;

    [Header("Defeat")]
    [Tooltip("Final forward pitch of the whole body (degrees) when the boss collapses.")]
    [SerializeField] float defeatBodyPitch = 54f;
    [Tooltip("Final forward pitch of the torso on top of the body (degrees).")]
    [SerializeField] float defeatTorsoPitch = 26f;

    public void PlayMove(Boss2MoveId id, Boss2MovePhase phase, float t)
    {
        switch (id)
        {
            case Boss2MoveId.LightCut_Opener:
                switch (phase)
                {
                    case Boss2MovePhase.Windup: Windup(t); break;
                    case Boss2MovePhase.Active: Slash(t); break;
                    case Boss2MovePhase.Recover: Recover(t); break;
                }
                break;

            case Boss2MoveId.LightCut_FollowUp:
                switch (phase)
                {
                    case Boss2MovePhase.Windup: A2Windup(t); break;
                    case Boss2MovePhase.Active: A2Slash(t); break;
                    case Boss2MovePhase.Recover: A2Recover(t); break;
                }
                break;

            case Boss2MoveId.LightCut_Cross:
                switch (phase)
                {
                    case Boss2MovePhase.Windup: CrossWindup(t); break;
                    case Boss2MovePhase.Active: CrossSlash(t); break;
                    case Boss2MovePhase.Recover: CrossRecover(t); break;
                }
                break;

            case Boss2MoveId.HeavyCleave_Opener:
                switch (phase)
                {
                    case Boss2MovePhase.Windup: HeavyWindup(t); break;
                    case Boss2MovePhase.Active: HeavySlash(t); break;
                    case Boss2MovePhase.Impact: HeavyImpact(t); break;
                    case Boss2MovePhase.Recover: HeavyRecover(t); break;
                }
                break;

            case Boss2MoveId.HeavyCleave_Charged:
                switch (phase)
                {
                    case Boss2MovePhase.Windup: ChargedWindup(t); break;
                    case Boss2MovePhase.Active: ChargedSlash(t); break;
                    case Boss2MovePhase.Impact: HeavyImpact(t); break;
                    case Boss2MovePhase.Recover: HeavyRecover(t); break;
                }
                break;

            case Boss2MoveId.MidThrust_Opener:
                switch (phase)
                {
                    case Boss2MovePhase.Windup: ThrustWindup(t); break;
                    case Boss2MovePhase.Active: ThrustSlash(t); break;
                    case Boss2MovePhase.Recover: ThrustRecover(t); break;
                }
                break;

            case Boss2MoveId.Far_Volley:
                switch (phase)
                {
                    case Boss2MovePhase.Windup: VolleyWindup(t); break;
                    case Boss2MovePhase.Active: VolleyCast(t); break;
                    case Boss2MovePhase.Recover: VolleyRecover(t); break;
                }
                break;

            case Boss2MoveId.Far_RushCut:
                switch (phase)
                {
                    case Boss2MovePhase.Windup: RushCutWindup(t); break;
                    case Boss2MovePhase.Active: RushCutSlash(t); break;
                    case Boss2MovePhase.Recover: RushCutRecover(t); break;
                }
                break;

            case Boss2MoveId.Far_RushDirect:
                switch (phase)
                {
                    case Boss2MovePhase.Windup: RushDirectWindup(t); break;
                    case Boss2MovePhase.Active: RushDirectSlash(t); break;
                    case Boss2MovePhase.Recover: RushDirectRecover(t); break;
                }
                break;

            case Boss2MoveId.LightCut_Finisher:
                if (phase == Boss2MovePhase.Recover) FinisherSettle(t, lightFinisherSag);
                break;

            case Boss2MoveId.HeavyCleave_Finisher:
                if (phase == Boss2MovePhase.Recover) FinisherSettle(t, heavyFinisherSag);
                break;

            case Boss2MoveId.MidThrust_Finisher:
                if (phase == Boss2MovePhase.Recover) FinisherSettle(t, thrustFinisherSag);
                break;

            case Boss2MoveId.PoiseBreak_Stagger:
                if (phase == Boss2MovePhase.Recover) FinisherSettle(t, poiseStaggerSag);
                break;

            case Boss2MoveId.Far_Finisher:
                if (phase == Boss2MovePhase.Recover) FinisherSettle(t, farFinisherSag);
                break;
        }
    }

    // Terminal wind-down: eases into the stance with the shoulders dropping a
    // little further, so the end of a chain reads as an opening instead of a
    // snap back to rest.
    void FinisherSettle(float t, float sag)
    {
        Pose p = StancePose();
        p.body.x += sag;
        p.torso.x += sag * 0.5f;
        p.head.x -= sag * 0.4f;
        Apply(fromPose, p, EaseOutCubic(t));
    }

    // Third light cut: collects the rising cut and whips a flat backhand across
    // the front. Reuses the same torso/arm channels as A1/A2 with a horizontal
    // blade path so it reads as a distinct finisher before the recovery.
    void CrossWindup(float t)
    {
        Apply(fromPose, CrossWindupPose(), EaseOutExpo(t));
    }

    void CrossSlash(float t)
    {
        Apply(fromPose, CrossSlashPose(), EaseInOutExpo(t));
    }

    void CrossRecover(float t)
    {
        Apply(fromPose, StancePose(), EaseOutCubic(t));
    }

    Pose CrossWindupPose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(0f, -0.02f, -0.10f);
        p.body = new Vector3(4f, 34f, -6f);
        p.torso = new Vector3(2f, 28f, -5f);
        p.head = new Vector3(-2f, -44f, 4f);
        p.skirt = new Vector3(-6f, 0f, 0f);
        p.shoulderR = new Vector3(-2f, 0f, 12f);
        p.shoulderL = new Vector3(2f, 0f, -8f);
        p.armR = new Vector3(12f, 0f, 68f);
        p.elbowR = new Vector3(88f, 0f, 0f);
        p.armL = new Vector3(-24f, 0f, -26f);
        p.elbowL = new Vector3(64f, 0f, 0f);
        p.blade = new Vector3(-0.70f, 0.12f, 0.70f).normalized;
        p.thighL = new Vector3(-32f, 0f, 0f);
        p.shinL = new Vector3(28f, 0f, 0f);
        p.thighR = new Vector3(34f, 0f, 0f);
        p.shinR = new Vector3(-30f, 0f, 0f);
        return p;
    }

    Pose CrossSlashPose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(0f, -0.05f, 0.28f);
        p.body = new Vector3(8f, -36f, 8f);
        p.torso = new Vector3(6f, -28f, 7f);
        p.head = new Vector3(-5f, 48f, -5f);
        p.skirt = new Vector3(14f, 0f, 0f);
        p.shoulderR = new Vector3(2f, 0f, -14f);
        p.shoulderL = new Vector3(-2f, 0f, 8f);
        p.armR = new Vector3(-10f, 0f, -66f);
        p.elbowR = new Vector3(18f, 0f, 0f);
        p.armL = new Vector3(-22f, 0f, -34f);
        p.elbowL = new Vector3(22f, 0f, 0f);
        p.blade = new Vector3(0.36f, 0.12f, 0.92f).normalized;
        p.thighL = new Vector3(-42f, 0f, 0f);
        p.shinL = new Vector3(24f, 0f, 0f);
        p.thighR = new Vector3(40f, 0f, 0f);
        p.shinR = new Vector3(-24f, 0f, 0f);
        return p;
    }

    // Charged second heavy: the overhead haul is deeper and trembles harder
    // before the second slam, so the follow-up telegraphed longer than the first.
    void ChargedWindup(float t)
    {
        float reach = EaseOutExpo(t);
        float tremble = Mathf.Clamp01((t - 0.5f) / 0.5f);
        Pose p = HeavyWindupPose();
        p.body += new Vector3(-5f, 2f, 0f);
        p.torso += new Vector3(-4f, 0f, 0f);
        p.armR += new Vector3(8f, 0f, 0f);
        p.body += new Vector3(Mathf.Sin(Time.time * 47f) * 0.9f,
            Mathf.Sin(Time.time * 41f) * 0.6f,
            Mathf.Sin(Time.time * 53f) * 0.9f) * tremble;
        p.torso += new Vector3(Mathf.Sin(Time.time * 37f) * 0.7f, 0f, 0f) * tremble;
        p.blade += new Vector3(Mathf.Sin(Time.time * 43f), 0f, Mathf.Cos(Time.time * 39f)) * 0.03f * tremble;
        Apply(fromPose, p, reach);
    }

    void ChargedSlash(float t)
    {
        Pose p = HeavySlashOvershootPose();
        p.body.x += 4f;
        p.torso.x += 2f;
        p.armR.x += 4f;
        Apply(fromPose, p, EaseInOutExpo(t));
    }

    // Mid-range thrust: sword drawn level at the hip, then a straight lunge
    // down the centre line. The root movement is driven by the move node's lunge.
    void ThrustWindup(float t)
    {
        Apply(fromPose, ThrustWindupPose(), EaseOutExpo(t));
    }

    void ThrustSlash(float t)
    {
        Apply(fromPose, ThrustSlashPose(), EaseInOutExpo(t));
    }

    void ThrustRecover(float t)
    {
        Apply(fromPose, StancePose(), EaseOutCubic(t));
    }

    Pose ThrustWindupPose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(0f, -0.02f, -0.12f);
        p.body = new Vector3(-4f, 34f, 4f);
        p.torso = new Vector3(0f, 26f, 2f);
        p.head = new Vector3(-2f, -44f, 0f);
        p.skirt = new Vector3(-8f, 0f, 0f);
        p.shoulderR = new Vector3(-6f, 0f, 12f);
        p.shoulderL = new Vector3(2f, 0f, -8f);
        p.armR = new Vector3(18f, 0f, -46f);
        p.elbowR = new Vector3(102f, 0f, 0f);
        p.armL = new Vector3(-42f, 0f, -18f);
        p.elbowL = new Vector3(46f, 0f, 0f);
        p.blade = new Vector3(0.05f, 0.08f, 0.99f).normalized;
        p.thighL = new Vector3(-42f, 0f, 0f);
        p.shinL = new Vector3(34f, 0f, 0f);
        p.thighR = new Vector3(32f, 0f, 0f);
        p.shinR = new Vector3(-28f, 0f, 0f);
        return p;
    }

    Pose ThrustSlashPose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(0f, -0.08f, 0.38f);
        p.body = new Vector3(14f, -8f, 0f);
        p.torso = new Vector3(8f, -4f, 0f);
        p.head = new Vector3(-8f, 10f, 0f);
        p.skirt = new Vector3(18f, 0f, 0f);
        p.shoulderR = new Vector3(6f, 0f, -6f);
        p.shoulderL = new Vector3(0f, 0f, 14f);
        p.armR = new Vector3(-56f, 0f, -10f);
        p.elbowR = new Vector3(6f, 0f, 0f);
        p.armL = new Vector3(12f, 0f, -44f);
        p.elbowL = new Vector3(16f, 0f, 0f);
        p.blade = new Vector3(0.02f, 0.05f, 0.998f).normalized;
        p.thighL = new Vector3(-52f, 0f, 0f);
        p.shinL = new Vector3(28f, 0f, 0f);
        p.thighR = new Vector3(44f, 0f, 0f);
        p.shinR = new Vector3(-24f, 0f, 0f);
        return p;
    }

    // Death wrap-up: the body folds onto both knees and the torso pitches
    // forward. Built from the Heavy slam kneel so it blends cleanly from any
    // captured pose without new art.
    public void PlayDefeat(float t)
    {
        Apply(fromPose, DefeatPose(), EaseOutCubic(Mathf.Clamp01(t)));
    }

    Pose DefeatPose()
    {
        Pose p = HeavySlamPose();
        p.bodyOffset = new Vector3(0f, -0.36f, 0.26f);
        p.body = new Vector3(defeatBodyPitch, 6f, 5f);
        p.torso = new Vector3(defeatTorsoPitch, 8f, 4f);
        p.head = new Vector3(22f, -8f, 6f);
        p.skirt = new Vector3(30f, 0f, 0f);
        p.shoulderR = new Vector3(10f, 0f, -8f);
        p.shoulderL = new Vector3(8f, 0f, -12f);
        p.armR = new Vector3(38f, 0f, -10f);
        p.elbowR = new Vector3(26f, 0f, 0f);
        p.armL = new Vector3(10f, 0f, -32f);
        p.elbowL = new Vector3(20f, 0f, 0f);
        p.handL = new Vector3(-10f, 0f, 0f);
        p.blade = new Vector3(0.14f, 0.58f, 0.80f).normalized;
        p.thighL = new Vector3(-78f, 0f, 0f);
        p.shinL = new Vector3(96f, 0f, 0f);
        p.thighR = new Vector3(-46f, 0f, 0f);
        p.shinR = new Vector3(88f, 0f, 0f);
        return p;
    }

    // Far volley: the free hand reaches wide out to the side, then slices
    // across the front of the body once per sword; the blade stays held back.
    // Timing is fed from Boss2 so every release lands at the end of a sweep.
    int volleyThrows = 3;
    float volleyActiveDuration = 1.26f;
    float volleyLead = 0.16f;
    float volleyInterval = 0.46f;

    public void SetVolleyTiming(int throws, float activeDuration, float lead, float interval)
    {
        volleyThrows = Mathf.Max(1, throws);
        volleyActiveDuration = Mathf.Max(0.01f, activeDuration);
        volleyLead = Mathf.Max(0.001f, lead);
        volleyInterval = Mathf.Max(0.05f, interval);
    }

    void VolleyWindup(float t)
    {
        Apply(fromPose, VolleyWindupPose(), EaseOutExpo(t));
    }

    void VolleyCast(float t)
    {
        int throws = Mathf.Max(1, volleyThrows);
        float elapsed = Mathf.Clamp01(t) * volleyActiveDuration;
        float lead = volleyLead;
        float interval = volleyInterval;
        float lastThrow = lead + (throws - 1) * interval;
        Pose coil = VolleyWindupPose();
        Pose cast = VolleyCastPose();
        Pose pose;
        if (elapsed <= lead)
        {
            float u = Mathf.Clamp01(elapsed / lead);
            pose = Blend(coil, cast, u * u);
        }
        else if (elapsed >= lastThrow)
        {
            pose = cast;
        }
        else
        {
            int prev = Mathf.FloorToInt((elapsed - lead) / interval);
            float since = elapsed - (lead + prev * interval);
            float u = since / interval;
            if (u < 0.62f)
                pose = Blend(cast, coil, EaseOutCubic(u / 0.62f));
            else
                pose = Blend(coil, cast, EaseInOutExpo((u - 0.62f) / 0.38f));
        }
        Apply(fromPose, pose, 1f);
    }

    void VolleyRecover(float t)
    {
        Apply(fromPose, StancePose(), EaseOutCubic(t));
    }

    Pose VolleyWindupPose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(-0.03f, 0.04f, -0.14f);
        p.body = new Vector3(-6f, -18f, -4f);
        p.torso = new Vector3(-4f, -4f, -3f);
        p.head = new Vector3(4f, 17f, 3f);
        p.skirt = new Vector3(-10f, 0f, 0f);
        p.shoulderR = new Vector3(-8f, 0f, 12f);
        p.armR = new Vector3(-30f, 0f, 26f);
        p.elbowR = new Vector3(76f, 0f, 0f);
        // Off-hand stretched straight out to the left, open toward the player.
        p.shoulderL = new Vector3(-75f, 0f, 0f);
        p.armL = new Vector3(0f, 0f, 0f);
        p.elbowL = new Vector3(0f, 0f, 0f);
        p.handL = new Vector3(-24f, 0f, 0f);
        p.blade = new Vector3(-0.46f, 0.32f, 0.83f).normalized;
        p.thighL = new Vector3(-34f, 0f, 0f);
        p.shinL = new Vector3(30f, 0f, 0f);
        p.thighR = new Vector3(32f, 0f, 0f);
        p.shinR = new Vector3(-30f, 0f, 0f);
        return p;
    }

    Pose VolleyCastPose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(0.03f, -0.04f, 0.12f);
        p.body = new Vector3(-6f, 18f, -4f);
        p.torso = new Vector3(-4f, 10f, -3f);
        p.head = new Vector3(4f, -21f, 3f);
        p.skirt = new Vector3(10f, 0f, 0f);
        p.shoulderR = new Vector3(-4f, 0f, 8f);
        p.armR = new Vector3(-22f, 0f, 34f);
        p.elbowR = new Vector3(70f, 0f, 0f);
        // Off-hand finishes the sweep across the front of the chest to the right.
        p.shoulderL = new Vector3(-60f, 0f, 45f);
        p.armL = new Vector3(-30f, 0f, 0f);
        p.elbowL = new Vector3(20f, 0f, 0f);
        p.handL = new Vector3(22f, 0f, 0f);
        p.blade = new Vector3(-0.28f, 0.44f, 0.85f).normalized;
        p.thighL = new Vector3(-38f, 0f, 0f);
        p.shinL = new Vector3(26f, 0f, 0f);
        p.thighR = new Vector3(36f, 0f, 0f);
        p.shinR = new Vector3(-26f, 0f, 0f);
        return p;
    }

    // Far rush cut: deep coiled dash followed by a wide diagonal cleave.
    void RushCutWindup(float t)
    {
        Apply(fromPose, RushCutWindupPose(), EaseOutExpo(t));
    }

    void RushCutSlash(float t)
    {
        Apply(fromPose, RushCutSlashPose(), EaseInOutExpo(t));
    }

    void RushCutRecover(float t)
    {
        Apply(fromPose, StancePose(), EaseOutCubic(t));
    }

    Pose RushCutWindupPose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(0f, -0.12f, -0.18f);
        p.body = new Vector3(-10f, 28f, 6f);
        p.torso = new Vector3(-8f, 26f, 5f);
        p.head = new Vector3(10f, -46f, -4f);
        p.skirt = new Vector3(-12f, 0f, 0f);
        p.shoulderR = new Vector3(-8f, 0f, 10f);
        p.shoulderL = new Vector3(4f, 0f, -8f);
        p.armR = new Vector3(58f, 0f, 32f);
        p.elbowR = new Vector3(96f, 0f, 0f);
        p.armL = new Vector3(24f, 0f, -34f);
        p.elbowL = new Vector3(74f, 0f, 0f);
        p.blade = new Vector3(0.62f, 0.36f, -0.70f).normalized;
        p.thighL = new Vector3(-30f, 0f, 0f);
        p.shinL = new Vector3(34f, 0f, 0f);
        p.thighR = new Vector3(32f, 0f, 0f);
        p.shinR = new Vector3(-36f, 0f, 0f);
        return p;
    }

    Pose RushCutSlashPose()
    {
        Pose p = RestPose();
        p.bodyOffset = new Vector3(0f, -0.10f, 0.62f);
        p.body = new Vector3(18f, -26f, 8f);
        p.torso = new Vector3(10f, -22f, 6f);
        p.head = new Vector3(-8f, 44f, -5f);
        p.skirt = new Vector3(22f, 0f, 0f);
        p.shoulderR = new Vector3(4f, 0f, -12f);
        p.shoulderL = new Vector3(2f, 0f, 12f);
        p.armR = new Vector3(-70f, 0f, -32f);
        p.elbowR = new Vector3(12f, 0f, 0f);
        p.armL = new Vector3(-24f, 0f, -36f);
        p.elbowL = new Vector3(14f, 0f, 0f);
        p.blade = new Vector3(0.12f, 0.18f, 0.97f).normalized;
        p.thighL = new Vector3(-52f, 0f, 0f);
        p.shinL = new Vector3(28f, 0f, 0f);
        p.thighR = new Vector3(44f, 0f, 0f);
        p.shinR = new Vector3(-22f, 0f, 0f);
        return p;
    }

    // Far rush direct: tight follow-up thrust along the dash line.
    void RushDirectWindup(float t)
    {
        Apply(fromPose, ThrustWindupPose(), EaseOutExpo(t));
    }

    void RushDirectSlash(float t)
    {
        Apply(fromPose, ThrustSlashPose(), EaseInOutExpo(t));
    }

    void RushDirectRecover(float t)
    {
        Apply(fromPose, StancePose(), EaseOutCubic(t));
    }
}
