using UnityEngine;
namespace Soul
{
    public enum WardStrike { Slash, Debris, Reflection, HeavySlash }

    [CreateAssetMenu(menuName = "Soul/Warden Encounter")]
    public sealed class WardenSettings : ScriptableObject
    {
        [Header("Core and armor")]
        [Min(1)] public float health = 300f, unboundHealth = 300f, posture = 315f, phaseTwoPosture = 260f;
        [Min(0)] public float slashDamage = 10f, debrisDamage = 18f, reflectionDamage = 22f;
        [Min(1)] public float heavySlashMultiplier = 1.8f;
        [Min(.1f)] public float exposedTime = 4.5f, executionReach = 2.6f;
        [Range(.01f,1f)] public float executionFraction = .15f;
        [Header("Pattern timing (world seconds)")]
        [Min(.1f)] public float openingDelay = 1.4f, recovery = 1.2f, orbCue = .72f, slamCue = 1.05f;
        [Range(.25f,1f)] public float phaseTwoDurationScale = .7f;
        [Min(1)] public float phaseTwoBoltSpeedScale = 1.35f;
        [Header("Overdrive transformation (real seconds)")]
        [Min(.5f)] public float transformationTime = 3f;
        [Min(.1f)] public float overdriveLift = 1.65f, spinSpeed = 320f;
        [Min(1f)] public float formationScale = 1.23f;
        [Min(0)] public float shoveDistance = 2.7f;
        [Min(.05f)] public float shockDuration = .4f;
        [Header("Overdrive pressure")]
        [Range(.1f,1f)] public float recoveryMultiplier = .43f;
        [Min(1f)] public float glideMultiplier = 1.65f;
        [Min(.1f)] public float minimumCue = .52f, minimumSlamCue = .72f;
        [Range(2,12)] public int barrageCount = 7;
        [Min(.2f)] public float barrageDuration = 1.8f;
        [Min(1f)] public float barrageSpeed = 34f;
        [Header("Orb cadence (world seconds)")]
        [Min(1)] public float orbSpeed = 16f;
        [Min(.15f)] public float beatInterval = .55f;
        [Header("Unbound saw chase (world seconds)")]
        [Min(.1f)] public float sawWindup = .85f, sawDuration = 3f, sawRecovery = 1.2f;
        [Min(.05f)] public float sawRamp = .55f;
        [Min(.15f)] public float sawDriftTime = .62f;
        [Min(.1f)] public float sawOvershoot = 2.8f;
        [Min(1f)] public float sawSpeed = 15f, sawTurnDegrees = 30f, sawSpinDegrees = 1080f;
        [Min(2.6f)] public float sawRadius = 3.7f;
        [Min(0f)] public float sawDamage = 34f, sawSparksPerSecond = 48f;
        [Min(1)] public int attacksBetweenSaws = 2;
        [Header("Saw cooldown and overload (world seconds)")]
        [Min(0)] public float sawCooldown = 13f, exhaustionDuration = 7f;
        [Range(0,1)] public float overloadChance = .2f;
        [Range(.1f,1f)] public float exhaustedMoveScale = .85f;
        [Min(1)] public float exhaustedRecoveryScale = 1.25f, exhaustedPostureScale = 1.2f;
        [Header("Posture break presentation")]
        [Min(.05f)] public float collapseSeconds = .36f, collapsedCoreHeight = 1.05f;
        [Min(.05f)] public float fallenRingHeight = .46f;
        [Range(0,25)] public float armorSlumpDegrees = 9f;
        [Min(0)] public float staggerSparksPerSecond = 12f, staggerSmokePerSecond = 8f;
        [Header("Execution movement (real seconds)")]
        [Min(.02f)] public float lungeSeconds = .13f, recoilSeconds = .26f;
        [Min(.1f)] public float recoilDistance = 3.6f;
        [Header("Detached armor rail-volley")]
        [Min(.1f)] public float railRange=8f, railCooldown=7f, railTell=.55f;
        [Range(0,1)] public float railChance=.38f;
        [Min(.05f)] public float railInterval=.22f, railRecall=.36f;
        [Min(.1f)] public float railSpeed=29f, railDistance=10f, railSpacing=1.35f, railRadius=.42f;
        [Min(0)] public float railDamage=13f, railParryPosture=32f;
        [Header("Crimson sphere presentation")]
        [Min(1)] public float fireballScale=2.5f, flameRate=80f;
        [Min(.1f)] public float impactFlameLifetime=1.1f, scorchWaveSeconds=.45f;
        [Min(1)] public float ringSpinSpeed=265f;
        [Header("Crimson rupture orb (world seconds)")]
        [Range(0,1)] public float flaskPunishChance = .8f;
        [Min(0f)] public float postureRegenDelay = 6f;
        public Vector2 postureRegenPerSecond = new Vector2(12f,18f);
        [Range(0,1)] public float punishChance = .36f;
        [Min(.1f)] public float punishCooldown = 6f, punishTell = .44f, punishSpeed = 22f;
        [Min(.1f)] public float punishBlastRadius = 1.65f, punishDamage = 19f;
        [Header("Ground rupture")]
        [Min(.1f)] public float waveSpeed = 10f, warningOffset = 2.8f;
        [Min(.01f)] public float waveWidth = .24f;
        [Min(.1f)] public float slamRadius = 3.1f, shockFlash = .22f;
        [Min(0)] public float slamDamage = 24f;
        [Header("Tactical glide and arena limits")]
        [Min(.1f)] public float glideSpeed = 2.3f, approachSpeed = 3.3f;
        public Vector2 arenaHalfSize = new Vector2(7.5f,20f);
        [Range(0,20)] public float glideBank = 8f;
        [Min(1)] public float poseResponse = 10f;
        [Header("Attack selection and dash")]
        [Min(1)] public float closeRange = 5.2f, farRange = 12f;
        [Min(.05f)] public float lungeTell = .78f, lungeSpeed = 21f;
        [Min(.1f)] public float lungeReach = 17f, impactRadius = 1.8f, lungeDamage = 18f;
        [Range(0,45)] public float chargeTilt = 23f;
        [Range(0,85)] public float thrusterFold = 63f;
        [Header("Slam lift and drop")]
        [Min(.1f)] public float riseHeight = 2.1f, dropSpeed = 17f;
        [Min(1)] public float slamRingScale = 1.25f;
        [Header("Armor motion")]
        public float innerSpin = 44f, outerSpin = -27f;
        [Min(1)] public float phaseTwoSpinScale = 1.55f, exposedRingScale = 1.35f;
    }
}
