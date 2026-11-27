using UnityEngine;
namespace Soul
{
    [CreateAssetMenu(menuName = "Soul/Time Settings")]
    public sealed class TimeSettings : ScriptableObject
    {
        [Min(0)] public float parryStop = .10f, parryDuration = .4f;
        [Range(.01f,1)] public float parryScale = .25f;
        [Min(0)] public float dodgeDuration = .35f;
        [Range(.01f,1)] public float dodgeScale = .25f;
        [Min(0)] public float finisherStop = .15f, finisherDuration = 1.2f;
        [Range(.01f,1)] public float finisherScale = .2f;
    }
}
