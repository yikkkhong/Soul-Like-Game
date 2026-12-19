using UnityEngine;
using UnityEngine.InputSystem;
namespace Soul
{
    [RequireComponent(typeof(CharacterController), typeof(CoreVitals))]
    public sealed class CoreMotor : MonoBehaviour
    {
        public TimeManager clock;
        public OrbitCamera view;
        public ProceduralAudioManager synth;
        public bool ScriptedMotion { get; set; }
        ResonanceFlask flask;
        public bool Drinking => flask && flask.Channeling;
        CharacterController body;
        CoreVitals vitals;
        Vector3 velocity, dashHeading;
        public event System.Action DodgeStarted, DodgeFinished;
        public Vector3 DodgeHeading => dashHeading;
        public float DodgeProgress => 1f-Mathf.Clamp01(dashLeft/vitals.tuning.dashDuration);
        public bool Dodging => dashLeft > 0f;
        float dashLeft, nextDodge, fallSpeed;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            flask = GetComponent<ResonanceFlask>();
            vitals = GetComponent<CoreVitals>();
        }

        public void PlaceAt(Vector3 position, Quaternion rotation)
        {
            if (!body) body = GetComponent<CharacterController>();
            body.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            body.enabled = true;
            velocity = Vector3.zero;
            fallSpeed = dashLeft = nextDodge = 0f;
        }

        /// <summary>
        /// Drives the CharacterController while <see cref="ScriptedMotion"/> is on
        /// (gate walk-ins, cinematic swaps). Gravity is still applied so the player
        /// stays glued to the floor.
        /// </summary>
        public void ScriptedMove(Vector3 worldVelocity, float dt)
        {
            if (!body) body = GetComponent<CharacterController>();
            if (dt <= 0f || !body.enabled) return;
            if (body.isGrounded && fallSpeed < 0f) fallSpeed = -2f;
            fallSpeed += Physics.gravity.y * dt;
            body.Move(worldVelocity * dt + Vector3.up * (fallSpeed * dt));
        }

        public void ScriptedFace(Vector3 worldDirection, float degreesPerSecond, float dt)
        {
            worldDirection.y = 0f;
            if (dt <= 0f || worldDirection.sqrMagnitude <= 0.000001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(worldDirection), degreesPerSecond * dt);
        }

        public void ClearScriptedMomentum()
        {
            velocity = Vector3.zero;
            fallSpeed = 0f;
        }

        void Update()
        {
            if (TimeManager.GameplaySuspended) return;
            var keyboard = Keyboard.current;
            if (ScriptedMotion || clock.HitStopped || keyboard == null) return;
            int x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
            int z = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
            Vector3 wish = Quaternion.Euler(0, view.transform.eulerAngles.y, 0) * new Vector3(x, 0, z).normalized;
            var tuning = vitals.tuning;
            float dt = Time.unscaledDeltaTime;
            if (!Drinking && keyboard.spaceKey.wasPressedThisFrame && TimeManager.GameTime >= nextDodge && vitals.BeginDodge())
            {
                if (view.framing) view.framing.Dash();
                if (synth) synth.Play(CombatSound.Dash);
                dashHeading = wish.sqrMagnitude > 0 ? wish : transform.forward;
                dashLeft = tuning.dashDuration;
                DodgeStarted?.Invoke();
                nextDodge = TimeManager.GameTime + dashLeft + tuning.recovery;
                velocity = Vector3.zero;
            }

            float dashStep = Mathf.Min(dt, dashLeft);
            dashLeft -= dashStep;
            float walkStep = dt - dashStep;
            float speed = tuning.speed * (Drinking ? flask.walkMultiplier : 1f);
            velocity = Vector3.ClampMagnitude(velocity, speed);
            velocity = Vector3.MoveTowards(velocity, wish * speed, tuning.acceleration * walkStep);
            Vector3 travel = dashHeading * (tuning.dashSpeed * dashStep) + velocity * walkStep;
            if (body.isGrounded && fallSpeed < 0) fallSpeed = -2f;
            fallSpeed += Physics.gravity.y * dt;
            body.Move(travel + Vector3.up * (fallSpeed * dt));
            if (dashStep > 0f && dashLeft <= 0f) DodgeFinished?.Invoke();


            Vector3 facing = view.Locked ? view.practiceTarget.position - transform.position : travel;
            facing.y = 0;
            if (facing.sqrMagnitude > 0.000001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(facing), 720f * dt);
        }
    }
}
