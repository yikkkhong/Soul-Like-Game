using UnityEngine;
namespace Soul
{
    public sealed class WardEmitter : MonoBehaviour
    {
        public ResonanceSettings settings;
        public CoreBlade player;
        public Collider hurtbox;
        public PracticeRotor rotor;
        public Transform charge;
        public WardBolt bolt;
        public ThresholdWarden boss;
        public CombatDebris drops;
        public float Poise { get; private set; }
        float nextShot, brokenUntil;
        Vector3 restScale;

        [Header("Boss2")]
        public Boss2 target;

        void Start()
        {
            Poise = settings.maxPoise;
            restScale = charge.localScale;
            nextShot = Time.time + settings.shotInterval;
        }

        public bool Hit(float amount, WardStrike strike = WardStrike.Slash, Vector3? point=null, Vector3? incoming=null)
        {
            if (target) return target.ReceiveStrike(amount, strike, point, incoming);

            if (boss)
            {
                if (boss.State==WardenState.Transforming || boss.State==WardenState.Defeated) return false;
                boss.ReceiveStrike(amount,strike,point,incoming);
                return true;
            }

            if (Time.time < brokenUntil) return false;
            Poise = Mathf.Max(0f, Poise - amount);
            if (Poise > 0) return true;
            brokenUntil = Time.time + settings.staggerDuration;
            nextShot = brokenUntil + settings.shotInterval;
            rotor.enabled = false;
            return true;
        }

        void Update()
        {
            if (TimeManager.GameplaySuspended) return;
            if (Time.time < brokenUntil)
            {
                charge.localScale = restScale * .4f;
                return;
            }
            if (!rotor.enabled) { Poise = settings.maxPoise; rotor.enabled = true; }
            Vector3 aim = player.transform.position + Vector3.up;
            if (bolt.InFlight || Vector3.Distance(aim, transform.position) > settings.firingRange)
            {
                nextShot = Time.time + settings.shotInterval;
                charge.localScale = restScale;
                return;
            }
            float windup = Mathf.Clamp01(1f - (nextShot - Time.time) / settings.telegraph);
            charge.localScale = restScale * (1f + windup);
            if (Time.time < nextShot) return;
            bolt.Fire(transform.position, aim);
            nextShot = Time.time + settings.shotInterval;
        }
    }
}
