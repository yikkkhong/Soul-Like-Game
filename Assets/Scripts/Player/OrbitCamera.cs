using UnityEngine;
using UnityEngine.InputSystem;
namespace Soul
{
    public sealed class OrbitCamera : MonoBehaviour
    {
        public Transform player, practiceTarget;
        public LayerMask obstructions = 1;
        [Min(1f)] public float distance = 5.5f;
        public float sensitivity = 0.12f;
        public CombatFraming framing;
        public bool Locked { get; private set; }

        [Header("Cinematic")]
        [Tooltip("While set, the camera aims at this focus and ignores mouse look (boss gate walk-in).")]
        public Transform cinematicFocus;
        [Min(0.01f)] public float cinematicDamping = 0.4f;

        public void SetCinematicFocus(Transform focus) => cinematicFocus = focus;
        public void ClearCinematicFocus() => cinematicFocus = null;

        float yaw, pitch = 12f, yawVelocity, pitchVelocity, reach, reachVelocity;
        Vector3 pivot, pivotVelocity;
        bool ready;
        void OnEnable() => ready = false;

        public void ArrivalPose(float heading, out Vector3 position, out Quaternion rotation)
        {
            yaw = heading;
            pitch = 12f;
            yawVelocity = pitchVelocity = reachVelocity = 0f;
            ready = false;
            rotation = Quaternion.Euler(pitch, yaw, 0f);
            position = player.position + Vector3.up * framing.tuning.pivotHeight + rotation * Vector3.back * distance;
        }

        public void ReleaseTarget()
        {
            Locked = false;
            practiceTarget = null;
        }

        void Start() => Capture(true);
        void OnDisable() => Capture(false);
        static void Capture(bool active)
        {
            Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !active;
        }

        void LateUpdate()
        {
            if (TimeManager.GameplaySuspended) return;
            var mouse = Mouse.current;
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) Capture(false);
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) Capture(true);
            if (keys != null && keys.tabKey.wasPressedThisFrame && !framing.TransformShot && practiceTarget)
                Locked = !Locked;

            var settings = framing.tuning;
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            Vector3 anchor = player.position + Vector3.up * settings.pivotHeight;
            if (!ready)
            {
                pivot = anchor;
                pivotVelocity = Vector3.zero;
                reach = distance;
                ready = true;
            }
            if (Vector3.Dot(anchor - pivot,pivotVelocity) < 0f) pivotVelocity = Vector3.zero;
            pivot = Vector3.SmoothDamp(pivot,anchor,ref pivotVelocity,settings.followDamping,Mathf.Infinity,dt);
            pivot = anchor + Vector3.ClampMagnitude(pivot-anchor,settings.maxLag);
            if (cinematicFocus)
            {
                Vector3 offset = cinematicFocus.position - pivot;
                float targetYaw = Mathf.Atan2(offset.x,offset.z)*Mathf.Rad2Deg;
                float targetPitch = Mathf.Clamp(-Mathf.Atan2(offset.y,new Vector2(offset.x,offset.z).magnitude)*Mathf.Rad2Deg,-3f,15f);
                yaw = Mathf.SmoothDampAngle(yaw,targetYaw,ref yawVelocity,cinematicDamping,Mathf.Infinity,dt);
                pitch = Mathf.SmoothDampAngle(pitch,targetPitch,ref pitchVelocity,cinematicDamping,Mathf.Infinity,dt);
            }
            else if (Locked && practiceTarget)
            {
                Vector3 offset = practiceTarget.position - pivot;
                float targetYaw = Mathf.Atan2(offset.x,offset.z)*Mathf.Rad2Deg;
                float targetPitch = Mathf.Clamp(-Mathf.Atan2(offset.y,new Vector2(offset.x,offset.z).magnitude)*Mathf.Rad2Deg,-3f,15f);
                yaw = Mathf.SmoothDampAngle(yaw,targetYaw,ref yawVelocity,settings.lockDamping,Mathf.Infinity,dt);
                pitch = Mathf.SmoothDampAngle(pitch,targetPitch,ref pitchVelocity,settings.lockDamping,Mathf.Infinity,dt);
            }
            else if (!framing.TransformShot && mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue() * sensitivity;
                yaw += delta.x;
                pitch = Mathf.Clamp(pitch - delta.y, -20f, 65f);
            }
            Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 back = orbit * Vector3.back;
            float limit = distance;
            if (Physics.SphereCast(pivot,.22f,back,out var hit,distance,obstructions,QueryTriggerInteraction.Ignore))
                limit = Mathf.Max(.05f,hit.distance-.04f);
            if (limit < reach) { reach = limit; reachVelocity = 0f; }
            else reach = Mathf.SmoothDamp(reach,limit,ref reachVelocity,settings.boomRecovery,Mathf.Infinity,dt);
            transform.SetPositionAndRotation(pivot+back*reach,orbit);
        }
    }
}
