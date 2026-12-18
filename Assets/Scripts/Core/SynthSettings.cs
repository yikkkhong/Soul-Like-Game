using UnityEngine;
namespace Soul
{
    [CreateAssetMenu(menuName = "Soul/Synth Mix")]
    public sealed class SynthSettings : ScriptableObject
    {
        [Range(0,1)] public float master = .67f;
        [Range(0,1)] public float clang = .82f, debris = .66f, pull = .38f, dash = .45f, warning = .62f, boom = .95f;
        [Range(0,1)] public float swing = .55f, meleeHit = .72f, ignition = .6f, powerUp = .8f, shieldCrack = .85f;

        [Header("Boss2 Combat")]
        [Range(0,1)] public float boss2Swing = .82f;
        [Range(0,1)] public float boss2Windup = .86f;
        [Range(0,1)] public float boss2Slam = 1f;
        [Range(0,1)] public float boss2SwordThrow = .58f;
        [Range(0,1)] public float boss2Rush = .80f;
        [Range(0,1)] public float boss2Hit = .72f;
        [Range(0,1)] public float boss2Block = .78f;
        [Range(0,.25f)] public float boss2PitchJitter = .05f;

        [Header("Boss2 Synthesis")]
        [Min(.1f)] public float boss2SwingSeconds = .46f;
        [Min(.1f)] public float boss2WindupSeconds = 1.15f;
        [Min(.1f)] public float boss2SlamSeconds = .98f;
        [Min(.05f)] public float boss2SwordThrowSeconds = .26f;
        [Min(.1f)] public float boss2RushSeconds = .80f;
        [Min(.05f)] public float boss2HitSeconds = .42f;
        [Min(.1f)] public float boss2BlockSeconds = .55f;
        [Tooltip("Low body frequency of the greatsword swing, in Hz. Also sets the falling air edge.")]
        [Range(30f,160f)] public float boss2SwingHz = 64f;
        [Tooltip("Starting frequency of the rising charge rumble, in Hz.")]
        [Range(20f,100f)] public float boss2WindupHz = 44f;
        [Tooltip("Sub-bass landing frequency of the ground slam, in Hz.")]
        [Range(22f,80f)] public float boss2SlamHz = 38f;
        [Tooltip("Metallic 'shing' frequency of a thrown flying sword, in Hz.")]
        [Range(500f,2200f)] public float boss2SwordThrowHz = 1080f;
        [Tooltip("Base growl frequency of the armored rush charge, in Hz.")]
        [Range(20f,120f)] public float boss2RushHz = 54f;
        [Tooltip("Base frequency of the greatsword hit on the player, in Hz.")]
        [Range(40f,260f)] public float boss2HitHz = 92f;
        [Tooltip("Base clang frequency of the greatsword caught on guard, in Hz.")]
        [Range(80f,520f)] public float boss2BlockHz = 210f;
    }
}
