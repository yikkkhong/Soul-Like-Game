using UnityEngine;
namespace Soul
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class ResonanceCube : MonoBehaviour
    {
        public ResonanceImpact impact;
        enum Phase { Loose, Held, Flying, Spent }
        Phase phase;
        Rigidbody body;
        Collider shape;
        Renderer skin;
        Collider owner;
        public bool Spent => phase==Phase.Spent;
        float deadline;
        public bool Available => phase == Phase.Loose;
        ResonanceSettings Tuning => impact.settings;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            shape = GetComponent<Collider>();
            skin = GetComponent<Renderer>();
        }

        public void Lift(Collider owner)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            this.owner=owner;
            Physics.IgnoreCollision(shape, owner);
            phase = Phase.Held;
        }

        public void Pull(Vector3 slot, Quaternion rotation)
        {
            float weight = 1f - Mathf.Exp(-Tuning.pullResponse * Time.unscaledDeltaTime);
            body.position = Vector3.Lerp(body.position, slot, weight);
            body.rotation = Quaternion.Slerp(body.rotation, rotation, weight);
        }

        public void Launch(Vector3 aim)
        {
            phase = Phase.Flying;
            body.isKinematic = false;
            body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity = (aim - body.position).normalized * Tuning.throwSpeed;
            deadline = Time.time + Tuning.flightLifetime;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (phase != Phase.Flying) return;
            var receiver = collision.collider.GetComponentInParent<WardEmitter>();
            if (receiver) receiver.Hit(Tuning.throwPoise, WardStrike.Debris,collision.GetContact(0).point,-collision.GetContact(0).normal);
            var gear = collision.collider.GetComponentInParent<GearConstruct>();
            if (gear && gear.Targetable) gear.Strike(20f, Tuning.throwPoise);
            Shatter(collision.GetContact(0).point);
        }

        public void Shatter(Vector3 point)
        {
            if (phase == Phase.Spent) return;
            Store();
            impact.Strike(point, true);
        }

        public void Store()
        {
            phase = Phase.Spent;
            if (owner && shape.enabled) Physics.IgnoreCollision(shape,owner,false);
            owner=null;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = true;
            shape.enabled = skin.enabled = false;
        }

        void Update()
        {
            if (TimeManager.GameplaySuspended) return;
            if (phase == Phase.Flying)
            {
                if (Time.time >= deadline) Shatter(body.position);
            }
        }

        public void Eject(Vector3 point, Vector3 velocity)
        {
            body.position=point;
            body.rotation=Random.rotation;
            shape.enabled=skin.enabled=true;
            body.isKinematic=false;
            body.useGravity=true;
            body.linearVelocity=velocity;
            body.angularVelocity=Random.insideUnitSphere*4f;
            phase=Phase.Loose;
        }
    }
}
