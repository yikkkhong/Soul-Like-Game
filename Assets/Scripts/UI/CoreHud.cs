using UnityEngine;
using UnityEngine.UI;
namespace Soul
{
    public sealed class CoreHud : MonoBehaviour
    {
        public CoreVitals vitals;
        public Image health, stamina, reticle;
        public OrbitCamera view;
        public Text flaskCounter;
        const float TrailHoldSeconds = .35f;
        const float TrailCatchupPerSecond = .65f;
        Image damageTrail;
        float previousHealth, trailHealth, trailHoldUntil;
        bool healthInitialized;
        ResonanceFlask flask;
        int shownCharges = -1;
        Text hitCounter;
        CoreBlade blade;
        int shown=-1;

        void Awake()
        {
            PrepareFill(health);
            PrepareFill(stamina);

            var trail = new GameObject("Player health damage trail", typeof(RectTransform), typeof(Image));
            trail.transform.SetParent(health.transform.parent, false);
            trail.transform.SetSiblingIndex(health.transform.GetSiblingIndex());
            damageTrail = trail.GetComponent<Image>();
            damageTrail.color = new Color(1f, .79f, .24f);
            damageTrail.raycastTarget = false;
            PrepareFill(damageTrail);
            SetFill(damageTrail, 0f);
            flask = vitals.GetComponent<ResonanceFlask>();
            blade=vitals.GetComponent<CoreBlade>();
            var label=new GameObject("Melee hit count",typeof(RectTransform),typeof(Text));
            label.transform.SetParent(transform,false);
            hitCounter=label.GetComponent<Text>();
            var rect=hitCounter.rectTransform;
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.27f);
            rect.sizeDelta=new Vector2(180,32);
            hitCounter.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hitCounter.fontSize=18;
            hitCounter.alignment=TextAnchor.MiddleCenter;
            hitCounter.color=new Color(.76f,.97f,1f);
            hitCounter.raycastTarget=false;
        }

        static void PrepareFill(Image fill)
        {
            fill.type = Image.Type.Simple;
            fill.sprite = null;
            var rect = fill.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static void SetFill(Image fill, float fraction)
        {
            float width = Mathf.Clamp01(fraction);
            fill.enabled = width > 0f;
            if (fill.rectTransform.anchorMax.x != width)
                fill.rectTransform.anchorMax = new Vector2(width, 1f);
        }

        void OnEnable() => healthInitialized = false;

        void UpdateHealth(float fraction, float now, float deltaTime)
        {
            if (!healthInitialized || fraction > previousHealth)
            {
                trailHealth = fraction;
                healthInitialized = true;
            }
            else if (fraction < previousHealth)
            {
                trailHoldUntil = now + TrailHoldSeconds;
            }
            else
            {
                float catchupTime = Mathf.Clamp(now - trailHoldUntil, 0f, deltaTime);
                trailHealth = Mathf.MoveTowards(trailHealth, fraction, catchupTime * TrailCatchupPerSecond);
            }

            previousHealth = fraction;
            SetFill(health, fraction);
            SetFill(damageTrail, trailHealth > fraction ? trailHealth : 0f);
        }

        void LateUpdate()
        {
            if (flaskCounter && flask && shownCharges != flask.Charges)
            {
                shownCharges = flask.Charges;
                flaskCounter.text = "[R] x" + shownCharges;
            }
            int count=blade ? blade.LandedHits : 0;
            if(count!=shown)
            {
                shown=count;
                hitCounter.text=count>0 ? count+(count==1 ? " HIT" : " HITS") : "";
            }
            if (!TimeManager.GameplaySuspended)
                UpdateHealth(Mathf.Clamp01(vitals.Health / vitals.tuning.health),
                    TimeManager.GameTime, Time.unscaledDeltaTime);
            SetFill(stamina, vitals.Stamina / vitals.tuning.stamina);
            reticle.color = view.Locked ? new Color(1f, 0.48f, 0.18f) : Color.white;
        }
    }
}
