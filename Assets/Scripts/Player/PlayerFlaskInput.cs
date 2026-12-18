using UnityEngine;
using UnityEngine.InputSystem;

namespace Soul
{
    [RequireComponent(typeof(ResonanceFlask))]
    public sealed class PlayerFlaskInput : MonoBehaviour
    {
        [Header("Input")]
        public Key drinkKey = Key.R;

        [Header("Guard")]
        public bool ignoreDuringHitStop = true;

        ResonanceFlask flask;
        CoreMotor motor;

        void Awake()
        {
            flask = GetComponent<ResonanceFlask>();
            motor = GetComponent<CoreMotor>();
        }

        void Update()
        {
            if (TimeManager.GameplaySuspended || flask.Channeling) return;
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard[drinkKey].wasPressedThisFrame) return;
            if (motor != null)
            {
                if (motor.ScriptedMotion) return;
                if (ignoreDuringHitStop && motor.clock != null && motor.clock.HitStopped) return;
            }
            flask.Drink();
        }
    }
}
