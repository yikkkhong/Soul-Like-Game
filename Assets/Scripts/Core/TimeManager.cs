using UnityEngine;
namespace Soul
{
    public enum CombatReward { Dodge = 1, Parry, Finisher }

    public sealed class TimeManager : MonoBehaviour
    {
        public TimeSettings settings;
        float stopUntil, rewardUntil, slowScale, originalStep, originalScale;
        CombatReward priority;
        public bool HitStopped => Time.unscaledTime < stopUntil;

        void OnEnable()
        {
            originalStep = Time.fixedDeltaTime;
            originalScale = Time.timeScale;
            Apply(1f);
        }

        public void Reward(CombatReward reward)
        {
            float now = Time.unscaledTime;
            if (now < rewardUntil && (int)reward < (int)priority) return;
            priority = reward;
            float stop = 0f, duration = settings.dodgeDuration;
            slowScale = settings.dodgeScale;
            if (reward == CombatReward.Parry)
            {
                stop = settings.parryStop;
                duration = settings.parryDuration;
                slowScale = settings.parryScale;
            }
            else if (reward == CombatReward.Finisher)
            {
                stop = settings.finisherStop;
                duration = settings.finisherDuration;
                slowScale = settings.finisherScale;
            }
            stopUntil = now + stop;
            rewardUntil = stopUntil + duration;
            Apply(stop > 0f ? 0f : slowScale);
        }

        public void ContactPause(float seconds)
        {
            if (seconds <= 0) return;
            stopUntil = Mathf.Max(stopUntil,Time.unscaledTime + seconds);
            Apply(0f);
        }

        void LateUpdate() => Apply(HitStopped ? 0f : Time.unscaledTime < rewardUntil ? slowScale : 1f);

        void Apply(float scale)
        {
            Time.timeScale = scale;
            if (scale > 0f) Time.fixedDeltaTime = originalStep * scale;
        }

        void OnDisable()
        {
            stopUntil = rewardUntil = 0f;
            Time.timeScale = originalScale;
            Time.fixedDeltaTime = originalStep;
        }
    }
}
