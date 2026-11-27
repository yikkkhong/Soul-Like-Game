using UnityEngine;
using UnityEngine.UI;
namespace Soul
{
    public sealed class CoreHud : MonoBehaviour
    {
        public CoreVitals vitals;
        public Image health, stamina, reticle;
        public OrbitCamera view;
        Text hitCounter;
        CoreBlade blade;
        int shown=-1;

        void Awake()
        {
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

        void LateUpdate()
        {
            int count=blade ? blade.LandedHits : 0;
            if(count!=shown)
            {
                shown=count;
                hitCounter.text=count>0 ? count+(count==1 ? " HIT" : " HITS") : "";
            }
            health.fillAmount = vitals.Health / vitals.tuning.health;
            stamina.fillAmount = vitals.Stamina / vitals.tuning.stamina;
            reticle.color = view.Locked ? new Color(1f, 0.48f, 0.18f) : Color.white;
        }
    }
}
