using UnityEngine;

namespace Soul
{
    [CreateAssetMenu(menuName = "Soul/Combat Camera")]
    public sealed class CombatCameraSettings : ScriptableObject
    {
        [Header("Follow (real seconds and metres)")]
        [Min(.01f)] public float followDamping = .10f, lockDamping = .20f, boomRecovery = .20f;
        [Min(0f)] public float maxLag = .30f;
        public float pivotHeight = 2.0f;
        [Header("Lens (vertical degrees)")]
        [Range(35,85)] public float normalFov = 56f;
        [Range(0,4)] public float dashKick = 2.4f, launchKick = 1.5f;
        [Min(.01f)] public float kickHold = .12f, kickAttack = .045f, kickRelease = .16f;
        [Header("Vertical impulse (metres, real seconds)")]
        [Range(0,.05f)] public float impactLift = .009f, parryLift = .016f, finisherLift = .026f, playerHitLift = .045f;
        [Min(.01f)] public float impulseDuration = .10f;
        [Header("Execution two-shot")]
        [Range(35,80)] public float executionFov = 56f;
        [Range(0,60)] public float sideAngle = 30f;
        [Min(0)] public float cameraHeight = 1.45f, dollyTravel = .55f;
        [Min(1)] public float minimumDistance = 7.1f, frameMargin = 1.15f;
        [Min(.01f)] public float shotEnter = .50f, shotHold = .65f, shotExit = .55f;
    }
}
