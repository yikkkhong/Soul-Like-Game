using UnityEngine;
namespace Soul
{
    public sealed class OrbCadence : MonoBehaviour
    {
        public ThresholdWarden boss;
        public WardBolt[] orbs;
        int fired, count;
        float untilBeat;
        public bool Busy
        {
            get
            {
                if (fired < count) return true;
                foreach (var orb in orbs) if (orb.InFlight) return true;
                return false;
            }
        }

        public void Begin()
        {
            count = 2;
            if (boss.PhaseTwo)
            {
                count = Mathf.Clamp(boss.tuning.barrageCount, 2, 12);
                if (orbs.Length < count)
                {
                    int firstNew = orbs.Length;
                    System.Array.Resize(ref orbs, count);
                    for (int i = firstNew; i < count; i++)
                        orbs[i] = Instantiate(orbs[0], orbs[0].transform.parent);
                }
            }
            fired = 0;
            untilBeat = 0f;
            Shoot();
        }

        void Update()
        {
            if (TimeManager.GameplaySuspended) return;
            if (fired >= count) return;
            untilBeat -= Time.deltaTime;
            if (untilBeat <= 0f) Shoot();
        }

        void Shoot()
        {
            orbs[fired++].Fire(boss.transform.position,boss.ward.player.transform.position + Vector3.up);
            if (boss.PhaseTwo) untilBeat += boss.tuning.barrageDuration / (count - 1);
            else untilBeat += boss.tuning.beatInterval;
        }

        public void Cancel()
        {
            count = fired = 0;
            foreach (var orb in orbs) orb.End();
        }
    }
}
