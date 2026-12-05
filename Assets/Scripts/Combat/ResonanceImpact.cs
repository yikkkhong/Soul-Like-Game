using UnityEngine;
namespace Soul
{
    [DefaultExecutionOrder(200)]
    public sealed class ResonanceImpact : MonoBehaviour
    {
        public ResonanceSettings settings;
        public TimeManager clock;
        public OrbitCamera view;
        public ParticleSystem shards;
        public ProceduralAudioManager synth;
        public LineRenderer rewardRing;
        public Material cyan, gold;
        float ringStart, radius;

        public void Strike(Vector3 point, bool shatter)
        {
            if (view.framing) view.framing.Impulse(view.framing.tuning.impactLift);
            if (!shatter) return;
            if (synth) synth.Play(CombatSound.Debris);
            Burst(point, settings.fragmentCount, 1f);
        }

        public void BladeContact(Vector3 point,bool slam = false)
        {
            Strike(point,false);
            if (synth) synth.Play(CombatSound.MeleeHit);
            Burst(point,settings.meleeSparks*(slam ? 3 : 1),slam ? 2f : 1.3f);
            clock.ContactPause(slam ? settings.slamHitstop : settings.meleeHitstop);
        }

        public void Reward(CombatReward reward, Vector3 point, bool includeStop = true)
        {
            clock.Reward(reward, includeStop);
            if (reward == CombatReward.Dodge) return;
            bool big = reward == CombatReward.Finisher;
            if (synth) synth.Play(big ? CombatSound.Boom : CombatSound.Clang);
            if (view.framing) view.framing.Impulse(big ? view.framing.tuning.finisherLift : view.framing.tuning.parryLift);
            if (big) Burst(point, settings.fragmentCount * 4, 2f);
            if (!rewardRing) return;
            radius = big ? settings.finisherRingRadius : settings.parryRingRadius;
            ringStart = TimeManager.GameTime;
            rewardRing.transform.SetPositionAndRotation(point, view.transform.rotation);
            rewardRing.transform.localScale = Vector3.one * .1f;
            rewardRing.sharedMaterial = big ? gold : cyan;
            rewardRing.enabled = true;
        }

        void Burst(Vector3 point, int count, float speedScale)
        {
            for (int i = 0; i < count; i++)
            {
                var particle = new ParticleSystem.EmitParams {
                    position = point, velocity = Random.onUnitSphere * (settings.fragmentSpeed * speedScale),
                    startSize = settings.fragmentSize, startLifetime = settings.fragmentLifetime
                };
                shards.Emit(particle,1);
            }
        }

        void LateUpdate()
        {
            if (TimeManager.GameplaySuspended) return;
            if (rewardRing && rewardRing.enabled)
            {
                float t = Mathf.Clamp01((TimeManager.GameTime-ringStart)/settings.ringDuration);
                rewardRing.transform.localScale = Vector3.one * Mathf.Lerp(.12f,radius,1f-(1f-t)*(1f-t));
                rewardRing.widthMultiplier = .12f * (1f-t);
                rewardRing.enabled = t < 1f;
            }
        }
    }
}
