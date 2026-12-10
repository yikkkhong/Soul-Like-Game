using UnityEngine;
using UnityEngine.InputSystem;
namespace Soul
{
    public sealed class CoreTelekinesis : MonoBehaviour
    {
        public CoreMotor motor;
        public ResonanceImpact impact;
        public ResonanceCube[] debris;
        public event System.Action PullStarted;
        CoreVitals vitals;
        CharacterController body;
        void Awake()
        {
            vitals = GetComponent<CoreVitals>();
            body = GetComponent<CharacterController>();
        }
        ResonanceCube held;
        public bool Holding => held;
        Vector3 slot;
        float orbit;
        ResonanceSettings Tuning => impact.settings;
        public bool ShieldReady => held && Vector3.Distance(held.transform.position, slot) <= Tuning.shieldReadyDistance;

        void Update()
        {
            if (TimeManager.GameplaySuspended) return;
            var mouse = Mouse.current;
            if (motor.Drinking || mouse == null || motor.ScriptedMotion || impact.clock.HitStopped) return;
            if (mouse.rightButton.isPressed && Cursor.lockState == CursorLockMode.Locked)
            {
                if (!held) Acquire();
                if (held) Orbit();
            }
            else if (held) Launch();
        }

        void Acquire()
        {
            ResonanceCube candidate = null;
            float closest = Tuning.pickupRange;
            foreach (var cube in debris)
            {
                if (!cube || !cube.Available) continue;
                Vector3 from = transform.position + Vector3.up;
                Vector3 offset = cube.transform.position - from;
                float d = offset.magnitude;
                if (d > closest) continue;
                if (Physics.Raycast(from, offset, out var hit, d) && hit.collider.gameObject != cube.gameObject) continue;
                candidate = cube;
                closest = d;
            }
            if (candidate && vitals.SpendStamina(vitals.tuning.liftCost))
            {
                held = candidate;
                held.Lift(body);
                PullStarted?.Invoke();
                if (impact.synth) impact.synth.Play(CombatSound.Pull);
            }
        }

        void Orbit()
        {
            orbit = Mathf.Repeat(orbit + Tuning.orbitDegreesPerSecond * Time.unscaledDeltaTime, 360f);
            Quaternion yaw = Quaternion.Euler(0, motor.view.transform.eulerAngles.y, 0);
            Vector3 offset = Tuning.orbitCenter + Quaternion.Euler(0, orbit, 0) * Vector3.forward * Tuning.orbitRadius;
            slot = transform.position + yaw * offset;
            held.Pull(slot, Quaternion.Euler(orbit, orbit, 0));
        }

        void Launch()
        {
            var view = motor.view;
            Vector3 aim = view.transform.position + view.transform.forward * Tuning.aimDistance;
            if (view.Locked && view.practiceTarget) aim = view.practiceTarget.position;
            else if (Physics.Raycast(view.transform.position, view.transform.forward, out var hit, Tuning.aimDistance)
                     && hit.collider.gameObject != held.gameObject) aim = hit.point;
            held.Launch(aim);
            if (view.framing) view.framing.Launch();
            held = null;
        }

        public bool Absorb(ResonanceCube contact = null)
        {
            if (!held || (contact ? contact != held : !ShieldReady)) return false;
            held.Shatter(held.transform.position);
            held = null;
            return true;
        }
    }
}
