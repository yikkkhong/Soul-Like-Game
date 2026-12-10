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

        Material barrageGlow;

        void Awake()
        {
            int size = Mathf.Clamp(boss.tuning.barrageCount, 2, 12);
            int existing = orbs.Length;
            if (existing < size)
            {
                System.Array.Resize(ref orbs, size);
                for (int i = existing; i < size; i++)
                    orbs[i] = Instantiate(orbs[0], orbs[0].transform.parent);
            }
            barrageGlow = new Material(orbs[0].incoming);
            barrageGlow.EnableKeyword("_EMISSION");
            barrageGlow.SetColor("_EmissionColor", new Color(.16f, 1.7f, 6f));
            foreach (var orb in orbs) orb.PrepareBarrage(barrageGlow);
            orbs[0].PrepareCrimson();
        }

        void OnDestroy()
        {
            if (barrageGlow) Destroy(barrageGlow);
        }

        public void Begin()
        {
            count = boss.PhaseTwo ? Mathf.Clamp(boss.tuning.barrageCount, 2, Mathf.Min(12, orbs.Length)) : 2;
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
