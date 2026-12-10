using UnityEngine;

namespace Soul
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Camera), typeof(OrbitCamera))]
    public sealed class CombatFraming : MonoBehaviour
    {
        public CombatCameraSettings tuning;
        Camera lens;
        OrbitCamera follow;
        float kick, kickVelocity, dashUntil, launchUntil, impulseAt, lift;
        float shotAt, firstDistance, startFov;
        bool shot;
        float shotDuration;
        public bool TransformShot { get; private set; }
        Vector3 focus, axis, openingPosition;
        Quaternion openingRotation, shotRotation;
        Collider bossHull;
        ThresholdWarden framedBoss;
        CharacterController playerBody;
        MeshRenderer[] armorParts;

        void Start()
        {
            var blade = follow.player.GetComponent<CoreBlade>();
            playerBody = follow.player.GetComponent<CharacterController>();
            if (blade && blade.opponent && blade.opponent.boss) CacheHull(blade.opponent.hurtbox);
        }

        void CacheHull(Collider hull)
        {
            bossHull = hull;
            framedBoss = hull.GetComponent<ThresholdWarden>();
            armorParts = hull.GetComponentsInChildren<MeshRenderer>(true);
        }
        readonly RaycastHit[] hits = new RaycastHit[16];

        void Awake()
        {
            lens = GetComponent<Camera>();
            follow = GetComponent<OrbitCamera>();
            lens.fieldOfView = tuning.normalFov;
        }

        public void Dash() => dashUntil = TimeManager.GameTime + tuning.kickHold;
        public void Launch() => launchUntil = TimeManager.GameTime + tuning.kickHold;

        public void Impulse(float height)
        {
            lift = Mathf.Max(height, LiftNow());
            impulseAt = TimeManager.GameTime;
        }

        float LiftNow()
        {
            float t = Mathf.Clamp01((TimeManager.GameTime-impulseAt)/tuning.impulseDuration);
            return lift * Mathf.Sin(Mathf.PI*t)*(1f-t)*(1f-t);
        }

        public void Strike(Collider hull, float duration)
        {
            Compose(hull, false, 0f, 1f, duration);
        }

        public void FrameTransformation(Collider hull,float lift,float expansion,float duration)
        {
            Compose(hull,true,lift,expansion,duration);
        }

        public void ReleaseTransformation()
        {
            TransformShot = false;
            shotDuration = TimeManager.GameTime-shotAt;
        }

        void Compose(Collider hull,bool transformation,float lift,float expansion,float duration)
        {
            TransformShot = transformation;
            shotDuration = duration;
            if (bossHull != hull) CacheHull(hull);
            Bounds bounds = hull.bounds;
            foreach (var part in armorParts)
                if (part.enabled && part.gameObject.activeInHierarchy) bounds.Encapsulate(part.bounds);
            var body = playerBody;
            if (transformation)
            {
                bounds.size *= expansion;
                var raised = bounds;
                raised.center += Vector3.up*lift;
                bounds.Encapsulate(raised);
            }
            else bounds.Encapsulate(body.bounds);
            Vector3 away = Vector3.ProjectOnPlane(follow.player.position-hull.transform.position,Vector3.up).normalized;
            if (away.sqrMagnitude < .01f) away = -follow.player.forward;
            var boss = framedBoss;
            if (boss && !transformation) bounds.Encapsulate(new Bounds(hull.transform.position+away*boss.tuning.recoilDistance
                + Vector3.up*(body.bounds.center.y-hull.transform.position.y),body.bounds.size));

            focus = bounds.center;
            openingPosition = transform.position;
            openingRotation = transform.rotation;
            startFov = lens.fieldOfView;
            float side = Vector3.SignedAngle(away,Vector3.ProjectOnPlane(openingPosition-focus,Vector3.up),Vector3.up);
            Vector3 horizontal = Quaternion.AngleAxis(side<0f ? -tuning.sideAngle : tuning.sideAngle,Vector3.up)*away;
            float height = follow.player.position.y+tuning.cameraHeight-focus.y;
            axis = (horizontal*tuning.minimumDistance + Vector3.up*height).normalized;
            shotRotation = Quaternion.LookRotation(-axis,Vector3.up);
            float tangent = Mathf.Tan(.5f*tuning.executionFov*Mathf.Deg2Rad);
            firstDistance = tuning.minimumDistance;
            // Fit all eight corners of the combined armor, player and recoil bounds.
            for (int i=0; i<8; i++)
            {
                var signs = new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
                var corner = Quaternion.Inverse(shotRotation)*Vector3.Scale(bounds.extents,signs);
                float projected = Mathf.Max(Mathf.Abs(corner.y),Mathf.Abs(corner.x)/lens.aspect);
                firstDistance = Mathf.Max(firstDistance,tuning.frameMargin*projected/tangent-corner.z);
            }
            shotAt = TimeManager.GameTime;
            shot = true;
        }

        public void CancelStrike() => shot = false;

        void LateUpdate()
        {
            if (TimeManager.GameplaySuspended) return;
            if (!follow.enabled && !shot) return;
            float now = TimeManager.GameTime, dt = Time.unscaledDeltaTime;
            float desired = Mathf.Max(now<dashUntil?tuning.dashKick:0f,now<launchUntil?tuning.launchKick:0f);
            kick = Mathf.SmoothDamp(kick,desired,ref kickVelocity,desired>kick?tuning.kickAttack:tuning.kickRelease,Mathf.Infinity,dt);
            float fov = tuning.normalFov + kick;
            if (shot) FrameStrike(now-shotAt,ref fov);
            lens.fieldOfView = fov;
            transform.position += Vector3.up * LiftNow();
        }

        void FrameStrike(float age, ref float fov)
        {
            float duration = Mathf.Max(.01f,shotDuration);
            float enterTime = TransformShot ? tuning.shotEnter : Mathf.Min(.21f, tuning.shotEnter);
            float enter = Mathf.SmoothStep(0,1,age/enterTime);
            float exit = follow.enabled ? Mathf.SmoothStep(0,1,(age-duration)/tuning.shotExit) : 0f;
            float dolly = Mathf.SmoothStep(0,1,age/duration)*tuning.dollyTravel;
            float distance = firstDistance+dolly;
            Vector3 pos = Vector3.Lerp(openingPosition,focus+axis*distance,enter);
            Quaternion rotation = Quaternion.Slerp(openingRotation,shotRotation,enter);
            pos = Vector3.Lerp(pos,transform.position,exit);
            rotation = Quaternion.Slerp(rotation,transform.rotation,exit);
            Vector3 offset = pos-focus;
            float reach = offset.magnitude;
            if (reach>.1f && exit<1f)
            {
                Vector3 ray = offset/reach;
                int count=Physics.SphereCastNonAlloc(focus,.18f,ray,hits,reach,follow.obstructions,QueryTriggerInteraction.Ignore);
                for (int i=0;i<count;i++)
                    if (hits[i].collider!=bossHull) reach=Mathf.Min(reach,Mathf.Max(.1f,hits[i].distance-.03f));
                pos=focus+ray*reach;
            }
            transform.SetPositionAndRotation(pos,rotation);
            float compensated = 2f*Mathf.Rad2Deg*Mathf.Atan(Mathf.Tan(.5f*tuning.executionFov*Mathf.Deg2Rad)*firstDistance/distance);
            fov = Mathf.Lerp(Mathf.Lerp(startFov,compensated,enter),fov,exit);
            if (exit>=1f || (!follow.enabled && age>=duration)) shot=false;
        }
    }
}
