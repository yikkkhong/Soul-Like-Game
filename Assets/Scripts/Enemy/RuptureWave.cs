using UnityEngine;
namespace Soul
{
    [DefaultExecutionOrder(20)]
    public sealed class RuptureWave : MonoBehaviour
    {
        public ThresholdWarden boss;
        public LineRenderer ring;
        bool propagating, crossed;
        float radius, previousDistance;
        Vector3 center;
        CoreBlade Player => boss.ward.player;
        float Distance => Vector2.Distance(new Vector2(center.x,center.z),new Vector2(Player.transform.position.x,Player.transform.position.z));

        public void Warn()
        {
            center = boss.transform.position;
            center.y = .07f;
            ring.transform.position = center;
            ring.transform.localScale = Vector3.one*.36f;
            ring.widthMultiplier = boss.tuning.waveWidth*.55f;
            ring.enabled = true;
            if (Player.impact.synth) Player.impact.synth.Play(CombatSound.Warning);
        }

        public void Release()
        {
            radius = 0f;
            previousDistance = Distance;
            crossed = false;
            propagating = true;
            ring.widthMultiplier = boss.tuning.waveWidth;
        }

        void Update()
        {
            if (TimeManager.GameplaySuspended) return;
            if (!propagating) return;
            float current = Distance;
            float next = Mathf.Min(boss.tuning.slamRadius,radius+boss.tuning.waveSpeed*Time.deltaTime);
            float padding = Player.GetComponent<CharacterController>().radius + boss.tuning.waveWidth*.5f;
            // Sweep relative to the moving player so a dash or a slow frame cannot skip the front.
            if (!crossed && previousDistance-radius >= -padding && current-next <= padding)
            {
                crossed = true;
                if (Player.vitals.Invulnerable)
                {
                    Player.vitals.RefillStamina();
                    Player.impact.Reward(CombatReward.Dodge,Player.transform.position);
                }
                else Player.vitals.TryDamage(boss.tuning.slamDamage,center);
            }
            radius = next;
            previousDistance = current;
            ring.transform.localScale = Vector3.one*Mathf.Max(.05f,radius);
            if (radius >= boss.tuning.slamRadius) Cancel();
        }

        public void Cancel() { propagating = false; ring.enabled = false; }
    }
}
