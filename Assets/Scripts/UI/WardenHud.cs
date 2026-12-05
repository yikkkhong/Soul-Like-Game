using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Soul
{
    public sealed class WardenHud : MonoBehaviour
    {
        public ThresholdWarden boss;
        public Image health;
        [FormerlySerializedAs("goldRim")] public Image damageTrail;
        [FormerlySerializedAs("status")] public Text damageNumber;
        public Text encounterTitle;
        float trailing = 1f, total, lastHit;
        bool unbound;

        void OnEnable() => boss.Damaged += RecordHit;
        void OnDisable() => boss.Damaged -= RecordHit;

        void RecordHit(float damage)
        {
            float now = TimeManager.GameTime;
            total = (now-lastHit >= 1.5f ? 0f : total) + damage;
            lastHit = now;
            damageNumber.text = Mathf.RoundToInt(total).ToString();
        }

        // Drive actual rectangle width, independent of sprite borders or Image fill thresholds.
        static void SetWidth(RectTransform rect, float fraction)
        {
            Vector2 anchor = rect.anchorMax;
            if (anchor.x == fraction) return;
            anchor.x = fraction;
            rect.anchorMax = anchor;
        }

        void LateUpdate()
        {
            if (TimeManager.GameplaySuspended) return;
            float hp = Mathf.Clamp01(boss.Health/boss.MaxHealth);
            bool transforming = boss.State == WardenState.Transforming;
            if (!unbound && (transforming || boss.PhaseTwo))
            {
                unbound = true;
                encounterTitle.text = "THRESHOLD WARDEN — UNBOUND";
                health.color = new Color(.86f,.075f,.12f);
            }
            float age = TimeManager.GameTime-lastHit;
            if (hp == 0f || transforming || hp >= trailing) trailing = hp;
            else if (age >= .35f) trailing = Mathf.MoveTowards(trailing,hp,Time.unscaledDeltaTime*.65f);
            SetWidth(health.rectTransform,hp);
            SetWidth(damageTrail.rectTransform,trailing);
            if (total > 0f && age >= 1.5f)
            {
                total = 0f;
                damageNumber.text = "";
            }
        }
    }
}
