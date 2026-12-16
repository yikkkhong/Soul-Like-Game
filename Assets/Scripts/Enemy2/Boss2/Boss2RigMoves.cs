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

            case Boss2MoveId.HeavyCleave_Opener:
                switch (phase)
                {
                    case Boss2MovePhase.Windup: HeavyWindup(t); break;
                    case Boss2MovePhase.Active: HeavySlash(t); break;
                    case Boss2MovePhase.Impact: HeavyImpact(t); break;
                    case Boss2MovePhase.Recover: HeavyRecover(t); break;
                }
                break;

            case Boss2MoveId.LightCut_Finisher:
                if (phase == Boss2MovePhase.Recover) FinisherSettle(t, lightFinisherSag);
                break;

            case Boss2MoveId.HeavyCleave_Finisher:
                if (phase == Boss2MovePhase.Recover) FinisherSettle(t, heavyFinisherSag);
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
}
