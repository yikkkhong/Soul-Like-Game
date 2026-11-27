using UnityEngine;
using UnityEngine.InputSystem;
namespace Soul
{
    public sealed class CoreExecution : MonoBehaviour
    {
        public ThresholdWarden boss;
        CoreMotor motor;
        CharacterController body;
        Vector3 start, contact, reset;
        float elapsed;
        enum Motion { Ready, Approach, Recoil }
        Motion motion;
        public bool Active => motion != Motion.Ready;

        void Awake()
        {
            motor = GetComponent<CoreMotor>();
            body = GetComponent<CharacterController>();
        }

        public bool TryInput()
        {
            if (Active || boss.State != WardenState.Exposed || !boss.InExecutionRange) return false;
            bool execute = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            bool attack = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked;
            if (!execute && !attack) return false;
            start = transform.position;
            contact = boss.core.transform.position - Vector3.up;
            contact.y = Mathf.Max(start.y, contact.y);
            Vector3 away = Vector3.ProjectOnPlane(start-boss.transform.position,Vector3.up).normalized;
            if (away.sqrMagnitude < .01f) away = -transform.forward;
            reset = boss.transform.position + away*boss.tuning.recoilDistance;
            reset.y = start.y;
            Physics.IgnoreCollision(body,boss.ward.hurtbox,true);
            transform.rotation = Quaternion.LookRotation(-away);
            motor.ScriptedMotion = true;
            if (motor.view.framing) motor.view.framing.Strike(boss.core.transform,boss.ward.hurtbox);
            motion = Motion.Approach;
            elapsed = 0f;
            return true;
        }

        void Update()
        {
            if (!Active || motor.clock.HitStopped) return;
            elapsed += Time.unscaledDeltaTime;
            bool advancing = motion == Motion.Approach;
            float t = Mathf.Clamp01(elapsed / (advancing ? boss.tuning.lungeSeconds : boss.tuning.recoilSeconds));
            Vector3 target = advancing ? Vector3.Lerp(start,contact,t) : Vector3.Lerp(contact,reset,1f-(1f-t)*(1f-t));
            body.Move(target-transform.position);
            if (t < 1f) return;
            if (advancing)
            {
                if (Vector3.Distance(transform.position,contact) > body.radius)
                {
                    if (motor.view.framing) motor.view.framing.CancelStrike();
                    Finish();
                    return;
                }
                boss.CompleteExecution();
                elapsed = 0f;
                motion = Motion.Recoil;
            }
            else Finish();
        }

        void Finish()
        {
            if (boss.ward.hurtbox.enabled) Physics.IgnoreCollision(body,boss.ward.hurtbox,false);
            motor.ScriptedMotion = false;
            motion = Motion.Ready;
        }

        void OnDisable() { if (Active && motor) Finish(); }
    }
}
