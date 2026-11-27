using UnityEngine;
namespace Soul
{
    [CreateAssetMenu(menuName = "Soul/Synth Mix")]
    public sealed class SynthSettings : ScriptableObject
    {
        [Range(0,1)] public float master = .67f;
        [Range(0,1)] public float clang = .82f, debris = .66f, pull = .38f, dash = .45f, warning = .62f, boom = .95f;
        [Range(0,1)] public float swing = .55f, meleeHit = .72f, ignition = .6f, powerUp = .8f, shieldCrack = .85f;
    }
}
