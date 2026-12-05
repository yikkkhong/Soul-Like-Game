using UnityEngine;
using UnityEngine.UI;
namespace Soul
{
    public sealed class PlayerHitReaction : MonoBehaviour
    {
        public CoreBlade blade;
        public Image screenEdges;
        CharacterController body;
        float time = -100f, pushed;
        Vector3 away;
        ResonanceSettings T => blade.impact.settings;
        void Awake() => body = GetComponent<CharacterController>();
        void OnEnable() => blade.vitals.Damaged += React;
        void OnDisable() => blade.vitals.Damaged -= React;

        void React(Vector3 source)
        {
            away = Vector3.ProjectOnPlane(transform.position-source,Vector3.up).normalized;
            if (away.sqrMagnitude < .01f) away = -transform.forward;
            time = TimeManager.GameTime;
            pushed = 0;
            if (blade.impact.synth) blade.impact.synth.Play(CombatSound.ShieldCrack);
            var framing = blade.motor.view.framing;
            if (framing) framing.Impulse(framing.tuning.playerHitLift);
            screenEdges.enabled = true;
            screenEdges.color = new Color(1,.04f,.055f,T.edgeOpacity);
        }

        void LateUpdate()
        {
            if (TimeManager.GameplaySuspended) return;
            if (!screenEdges.enabled) return;
            float age = TimeManager.GameTime-time;
            float t = Mathf.Clamp01(age/T.knockbackTime);
            float distance = T.knockbackDistance*(1f-(1f-t)*(1f-t));
            body.Move(away*(distance-pushed));
            pushed = distance;
            float fade = Mathf.Clamp01(1f-age/T.edgeDuration);
            screenEdges.color = new Color(1,.04f,.055f,T.edgeOpacity*fade);
            screenEdges.enabled = fade>0;
        }
    }
}
