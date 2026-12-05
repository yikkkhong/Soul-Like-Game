using UnityEngine;
namespace Soul
{
    public enum CombatReward { Dodge = 1, Parry, Finisher }

    public sealed class TimeManager : MonoBehaviour
    {
        public static bool Paused { get; private set; }
        static float pausedAt, pausedDuration;
        static int resumeFrame = -1;
        public static bool GameplaySuspended => Paused || Time.frameCount == resumeFrame;
        public static float GameTime => (Paused ? pausedAt : Time.unscaledTime) - pausedDuration;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPause()
        {
            Paused = false;
            pausedDuration = 0f;
            resumeFrame = -1;
        }

        public void SetPaused(bool value)
        {
            if (Paused == value) return;
            if (value) pausedAt = Time.unscaledTime;
            else
            {
                pausedDuration += Time.unscaledTime - pausedAt;
                resumeFrame = Time.frameCount;
            }
            Paused = value;
            AudioListener.pause = value;
            LateUpdate();
        }

        bool executionSlow;
        public void SetExecutionSlow(bool active)
        {
            executionSlow = active;
            LateUpdate();
        }

        public TimeSettings settings;
        float stopUntil, rewardUntil, slowScale, originalStep, originalScale;
        CombatReward priority;
        public bool HitStopped => TimeManager.GameTime < stopUntil;

        void OnEnable()
        {
            pausedDuration = 0f;
            originalStep = Time.fixedDeltaTime;
            originalScale = Time.timeScale;
            Apply(1f);
        }

        public void Reward(CombatReward reward, bool includeStop = true)
        {
            float now = TimeManager.GameTime;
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
            if (!includeStop) stop = 0f;
            stopUntil = now + stop;
            rewardUntil = stopUntil + duration;
            Apply(stop > 0f ? 0f : slowScale);
        }

        public void ContactPause(float seconds)
        {
            if (seconds <= 0) return;
            stopUntil = Mathf.Max(stopUntil,TimeManager.GameTime + seconds);
            Apply(0f);
        }

        void LateUpdate() => Apply(Paused || HitStopped ? 0f : executionSlow ? .35f : TimeManager.GameTime < rewardUntil ? slowScale : 1f);

        void Apply(float scale)
        {
            Time.timeScale = scale;
            if (scale > 0f) Time.fixedDeltaTime = originalStep * scale;
        }

        void OnDisable()
        {
            executionSlow = false;
            SetPaused(false);
            stopUntil = rewardUntil = 0f;
            Time.timeScale = originalScale;
            Time.fixedDeltaTime = originalStep;
        }
    }
}
