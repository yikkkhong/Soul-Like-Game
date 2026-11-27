using UnityEngine;
namespace Soul
{
    public sealed class PracticeRotor : MonoBehaviour
    {
        public float degreesPerSecond = 65f;
        void Update() => transform.Rotate(Vector3.forward, degreesPerSecond * Time.deltaTime);
    }
}
