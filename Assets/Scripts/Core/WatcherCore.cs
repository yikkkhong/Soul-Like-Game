using UnityEngine;

namespace Soul
{
    public sealed class WatcherCore : MonoBehaviour
    {
        Vector3 rest;
        void Awake() => rest = transform.localScale;
        void Update()
        {
            float pulse = Mathf.PerlinNoise(Time.time * 4f, .37f);
            transform.localScale = rest * (.68f + .32f * pulse);

        }
    }
}
