using UnityEngine;
namespace Soul
{
    [CreateAssetMenu(menuName = "Soul/Resonance Combat")]
    public sealed class ResonanceSettings : ScriptableObject
    {
        [Header("Telekinesis")]
        [Min(.1f)] public float pickupRange = 9f;
        public Vector3 orbitCenter = new Vector3(.88f, 1.18f, .32f);
        [Min(0)] public float orbitRadius = .28f;
        public float orbitDegreesPerSecond = 125f;
        [Min(.1f)] public float pullResponse = 13f;
        [Min(.01f)] public float shieldReadyDistance = .65f;
        [Min(1)] public float throwSpeed = 34f;
        [Min(1)] public float aimDistance = 65f;
        [Min(.1f)] public float flightLifetime = 3f;
        [Min(0)] public float throwPoise = 35f;
        [Header("Debris rewards and hit feedback")]
        [Min(.1f)] public float dropInner=3.4f, dropOuter=5.5f, dropLift=3.6f, comboGap=1.15f;
        [Min(.01f)] public float bossFlashTime=.08f, armorKick=.14f, edgeDuration=.35f, knockbackTime=.14f;
        [Min(0)] public float knockbackDistance=.48f;
        [Range(0,1)] public float edgeOpacity=.82f;
        [Header("Blade and guard")]
        [Min(0)] public float meleeDamageMultiplier = 1.22f;
        [Min(.1f)] public float slashReach = 3.4f;
        [Range(1,180)] public float slashArc = 135f;
        [Min(.01f)] public float slashDuration = .19f, slashRecovery = .29f, parryWindow = .19f, guardRecovery = .28f;
        [Min(0)] public float slashPoise = 15f, slashCost = 10f, blockCost = 18f, reflectedPoise = 65f;
        [Min(0)] public float meleeHitstop = .04f;
        [Min(0)] public int meleeSparks = 8;
        [Header("Five-hit melee (real seconds)")]
        [Min(.02f)] public float inputBuffer = .24f;
        [Min(.1f)] public float spinDurationScale = 1.55f, crossDurationScale = 1.32f, slamDurationScale = 1.85f;
        [Min(.1f)] public float comboRecoveryScale = .78f, slamRecoveryScale = 1.28f;
        [Min(0)] public float comboStep = .35f, crossStep = .82f, slamStep = .62f;
        [Min(1)] public float slamDamageScale = 2f, slamPostureScale = 3f, slamReachScale = 1.2f;
        [Min(0)] public float slamHitstop = .07f;
        [Header("Practice construct (world seconds)")]
        [Min(1)] public float maxPoise = 100f, firingRange = 26f, boltSpeed = 8f, returnSpeed = 22f;
        [Min(.05f)] public float shotInterval = 2.8f, telegraph = .55f, staggerDuration = 2.2f, boltLifetime = 6f, boltRadius = .14f;
        [Min(0)] public float shotDamage = 9f;
        [Header("Perfect parry")]
        [Min(1)] public float returnMultiplier = 2.5f;
        [Min(.01f)] public float cueLeadSeconds = .145f;
        [Header("Reward feedback")]
        [Min(.1f)] public float parryRingRadius = 2.2f, finisherRingRadius = 7f, ringDuration = .48f;
        [Header("Impact feedback")]
        [Min(0)] public int fragmentCount = 12;
        [Min(0)] public float fragmentSpeed = 4f, fragmentSize = .12f, fragmentLifetime = .4f;
    }
}
