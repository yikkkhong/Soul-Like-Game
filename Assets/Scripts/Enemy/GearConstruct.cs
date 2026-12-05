using UnityEngine;

namespace Soul
{
    public sealed class GearConstruct : MonoBehaviour
    {
        public WardenDemo flow;
        public SphereCollider hull;
        public Transform wheel;
        public Renderer lens;
        public Material idle, warning, stagger;
        public bool Targetable => isActiveAndEnabled && flow.Current == WardenDemo.Stage.Exploring;
        enum Mode { Patrol, Windup, Ram, Recover }
        Mode mode;
        Vector3 home, destination;
        float timer, patrolTime, health = 40f, posture = 30f;
        CharacterController player;
        CoreBlade blade;

        void Start()
        {
            home = transform.position;
            blade = flow.boss.ward.player;
            player = blade.GetComponent<CharacterController>();
        }

        public void RespawnIfDefeated()
        {
            if (health > 0f) return;
            health = 40f;
            posture = 30f;
            mode = Mode.Patrol;
            timer = patrolTime = 0f;
            transform.SetPositionAndRotation(home, Quaternion.identity);
            wheel.localRotation = Quaternion.identity;
            lens.sharedMaterial = idle;
            gameObject.SetActive(true);
        }

        public void Strike(float damage, float poise)
        {
            health -= damage;
            posture -= poise;
            if (health <= 0f)
            {
                blade.impact.Strike(transform.position, true);
                gameObject.SetActive(false);
            }
            else if (posture <= 0f)
            {
                posture = 30f;
                Recover(1.45f);
            }
        }

        void Recover(float delay)
        {
            mode = Mode.Recover;
            lens.sharedMaterial = stagger;
            timer = delay;
        }

        void Update()
        {
            if (TimeManager.GameplaySuspended) return;
            if (!Targetable || flow.approach.dialogue.activeSelf || blade.vitals.Health <= 0f) return;
            float dt = Time.deltaTime;
            wheel.Rotate(0, 0, (mode == Mode.Windup ? 480f : mode == Mode.Recover ? 24f : 95f)*dt);
            timer -= dt;
            Vector3 center = player.bounds.center;
            Vector3 flat = center - transform.position;
            flat.y = 0;
            switch (mode)
            {
                case Mode.Patrol:
                    patrolTime += dt;
                    transform.position = Vector3.MoveTowards(transform.position, home + Vector3.right * (1.8f*Mathf.Sin(patrolTime)), dt*2f);
                    if (flat.sqrMagnitude > 6.5f*6.5f || flat.sqrMagnitude < .001f) break;
                    mode = Mode.Windup;
                    timer = .85f;
                    lens.sharedMaterial = warning;
                    destination = transform.position + flat.normalized * (flat.magnitude + 1.3f);
                    destination.x = Mathf.Clamp(destination.x, -3.5f, 3.5f);
                    destination.z = Mathf.Clamp(destination.z, home.z-5f, home.z+5f);
                    transform.rotation = Quaternion.LookRotation(flat);
                    break;
                case Mode.Windup:
                    if (timer <= 0f) mode = Mode.Ram;
                    break;
                case Mode.Ram:
                    Vector3 before = transform.position;
                    Vector3 next = Vector3.MoveTowards(before, destination, dt*12f);
                    Vector3 step = next-before;
                    Vector3 near = before + step * Mathf.Clamp01(Vector3.Dot(center-before,step)/Mathf.Max(.00001f,step.sqrMagnitude));
                    // Sweep against the vertical spine of the player's capsule.
                    float radius = player.bounds.extents.x;
                    float halfSpine = Mathf.Max(0f, player.bounds.extents.y - radius);
                    Vector3 spine = center;
                    spine.y += Mathf.Clamp(near.y - center.y, -halfSpine, halfSpine);
                    float contactRadius = hull.radius + radius;
                    if ((spine-near).sqrMagnitude <= contactRadius*contactRadius)
                    {
                        Recover(.85f);
                        if (!blade.vitals.Invulnerable && blade.Receive(near, 10f, before, false) == GuardResult.Reflected)
                            Strike(15f, 30f);
                    }
                    else
                    {
                        transform.position = next;
                        if (next == destination) Recover(.85f);
                    }
                    break;
                case Mode.Recover:
                    if (timer <= 0f) { mode = Mode.Patrol; lens.sharedMaterial = idle; }
                    break;
            }
        }
    }
}
