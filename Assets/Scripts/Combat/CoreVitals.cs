using UnityEngine;
namespace Soul
{
    public sealed class CoreVitals : MonoBehaviour
    {
        public CoreTuning tuning;
        public float Health { get; private set; }
        public float Stamina { get; private set; }
        public bool Invulnerable => TimeManager.GameTime < protectedUntil;
        float protectedUntil, regenAt;

        void Awake() { Health = tuning.health; Stamina = tuning.stamina; }

        public bool BeginDodge()
        {
            if (Health <= 0 || Stamina < tuning.dodgeCost) return false;
            Stamina -= tuning.dodgeCost;
            protectedUntil = TimeManager.GameTime + Mathf.Min(tuning.invulnerability, tuning.dashDuration);
            regenAt = TimeManager.GameTime + tuning.dashDuration + tuning.regenDelay;
            return true;
        }

        public bool Heal(float amount)
        {
            if (Health <= 0f || Health >= tuning.health || amount <= 0f) return false;
            Health = Mathf.Min(tuning.health, Health + amount);
            return true;
        }

        public void RefillStamina() => Stamina = tuning.stamina;

        public bool SpendStamina(float cost)
        {
            if (Health <= 0f || Stamina < cost) return false;
            Stamina -= cost;
            regenAt = TimeManager.GameTime + tuning.regenDelay;
            return true;
        }

        public event System.Action<Vector3> Damaged;
        public bool TryDamage(float amount, Vector3? source=null)
        {
            if (Invulnerable || amount <= 0 || Health <= 0) return false;
            Health = Mathf.Max(0, Health - amount);
            Damaged?.Invoke(source ?? transform.position+transform.forward);
            return true;
        }

        void Update()
        {
            if (TimeManager.GameplaySuspended) return;
            if (TimeManager.GameTime >= regenAt)
                Stamina = Mathf.Min(tuning.stamina, Stamina + tuning.regenPerSecond * Time.unscaledDeltaTime);
        }
    }
}
