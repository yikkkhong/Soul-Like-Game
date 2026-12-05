using UnityEngine;
namespace Soul
{
    [CreateAssetMenu(menuName = "Soul/Core Tuning")]
    public sealed class CoreTuning : ScriptableObject
    {
        [Header("Movement")]
        [Min(0.1f)] public float speed = 6f;
        [Min(1f)] public float acceleration = 42f;
        [Header("Dodge (real seconds)")]
        [Min(1f)] public float dashSpeed = 17f;
        [Min(0.01f)] public float dashDuration = 0.24f;
        [Min(0f)] public float invulnerability = 0.16f;
        [Min(0f)] public float recovery = 0.14f;
        [Header("Procedural dodge")]
        [Range(0,75)] public float divePitch=42f;
        [Min(0)] public float rollLift=.24f, dashTrailSeconds=.14f;
        [Header("Vitals")]
        [Min(1f)] public float health = 100f;
        [Min(1f)] public float stamina = 100f;
        [Min(0f)] public float dodgeCost = 26f;
        [Min(0f)] public float regenDelay = 0.65f;
        [Min(0f)] public float regenPerSecond = 32.2f;
        [Min(0f)] public float liftCost = 12f;
    }
}
