using UnityEngine;

// Drives the three-layer upward slam VFX. The ground ring keeps its own timing
// in Boss2Shockwave; this component only plays the particle layers from the
// same blade-tip point on the same HeavyImpact frame.
[DisallowMultipleComponent]
public sealed class Boss2SlamVfx : MonoBehaviour
{
    [Header("Layers")]
    public ParticleSystem upwardShockPillar;
    public ParticleSystem lavaSparks;
    public ParticleSystem rockDebris;
    public ParticleSystem risingDust;

    [Tooltip("Height above the impact point that all layers are rooted at.")]
    public float groundOffset = 0.06f;

    public void Play(Vector3 point)
    {
        point.y = groundOffset;
        transform.position = point;

        Restart(upwardShockPillar);
        Restart(lavaSparks);
        Restart(rockDebris);
        Restart(risingDust);
    }

    static void Restart(ParticleSystem system)
    {
        if (!system) return;
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        system.Play();
    }
}
