using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Soul
{
    /// <summary>
    /// Any boss that should feed the shared boss HUD implements this.
    /// </summary>
    public interface IBossHudTarget
    {
        float Health { get; }
        float MaxHealth { get; }
        string DisplayName { get; }
        event System.Action<float> Damaged;
    }

    /// <summary>
    /// Shared boss health bar and accumulated damage readout.
    /// Boss-specific presentation belongs in a subclass (see WardenHud).
    /// </summary>
    public class BossHud : MonoBehaviour
    {
        public MonoBehaviour boss;
        public Image health;
        [FormerlySerializedAs("goldRim")] public Image damageTrail;
        [FormerlySerializedAs("status")] public Text damageNumber;
        public Text encounterTitle;

        protected IBossHudTarget Target { get; private set; }
        float trailing = 1f, total, lastHit;
        bool resolved;

        protected virtual void Awake() => ResolveTarget();

        protected virtual void OnEnable()
        {
            ResolveTarget();
            if (Target == null) return;
            Target.Damaged += RecordHit;
            ApplyTitle();
            OnHudEnabled();
        }

        protected virtual void OnDisable()
        {
            if (Target != null) Target.Damaged -= RecordHit;
        }

        protected void ResolveTarget()
        {
            if (resolved || boss == null) return;
            resolved = true;
            Target = boss as IBossHudTarget;
            if (Target == null)
                Debug.LogError($"{name}: {boss.GetType().Name} does not implement {nameof(IBossHudTarget)}.", this);
        }

        void ApplyTitle()
        {
            if (encounterTitle && Target != null && !string.IsNullOrEmpty(Target.DisplayName))
                encounterTitle.text = Target.DisplayName;
        }

        public virtual void PrepareGlyphs()
        {
            ResolveTarget();
            string title = Target != null ? Target.DisplayName : encounterTitle ? encounterTitle.text : "";
            if (encounterTitle && encounterTitle.font && encounterTitle.font.dynamic && !string.IsNullOrEmpty(title))
                encounterTitle.font.RequestCharactersInTexture(title, encounterTitle.fontSize, encounterTitle.fontStyle);
            if (damageNumber && damageNumber.font && damageNumber.font.dynamic)
                damageNumber.font.RequestCharactersInTexture("0123456789", damageNumber.fontSize, damageNumber.fontStyle);
        }

        void RecordHit(float damage)
        {
            float now = TimeManager.GameTime;
            total = (now - lastHit >= 1.5f ? 0f : total) + damage;
            lastHit = now;
            if (damageNumber) damageNumber.text = Mathf.RoundToInt(total).ToString();
        }

        // Drive actual rectangle width, independent of sprite borders or Image fill thresholds.
        protected static void SetWidth(RectTransform rect, float fraction)
        {
            Vector2 anchor = rect.anchorMax;
            if (anchor.x == fraction) return;
            anchor.x = fraction;
            rect.anchorMax = anchor;
        }

        protected virtual void LateUpdate()
        {
            if (TimeManager.GameplaySuspended) return;
            ResolveTarget();
            if (Target == null || !health || !damageTrail) return;
            float max = Target.MaxHealth;
            float hp = max > 0f ? Mathf.Clamp01(Target.Health / max) : 0f;
            OnHudTick(hp);
            float age = TimeManager.GameTime - lastHit;
            if (hp == 0f || SnapTrail || hp >= trailing) trailing = hp;
            else if (age >= .35f) trailing = Mathf.MoveTowards(trailing, hp, Time.unscaledDeltaTime * .65f);
            SetWidth(health.rectTransform, hp);
            SetWidth(damageTrail.rectTransform, trailing);
            if (total > 0f && age >= 1.5f)
            {
                total = 0f;
                if (damageNumber) damageNumber.text = "";
            }
        }

        protected virtual bool SnapTrail => false;
        protected virtual void OnHudEnabled() { }
        protected virtual void OnHudTick(float healthFraction) { }
    }
}
