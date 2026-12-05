using UnityEngine;
using UnityEngine.UI;

namespace Soul
{
    public sealed class FortressApproach : MonoBehaviour
    {
        public Transform corridorStart, checkpoint, beacon;
        public Transform watcher;
        public GameObject dialogue;
        public GameObject lorePage, prismPage;
        public ParticleSystem restPulse;
        public CanvasGroup restoredBanner;
        public Image restFlash;
        float restStarted;
        bool showingRest;

        public void ShowRest()
        {
            restStarted = TimeManager.GameTime;
            showingRest = true;
            restoredBanner.alpha = 1f;
            restPulse.Emit(42);
            Update();
        }

        void Update()
        {
            if (!showingRest || TimeManager.GameplaySuspended) return;
            float age = TimeManager.GameTime - restStarted;
            var tint = restFlash.color;
            tint.a = .11f * Mathf.Clamp01(1f - age/.26f);
            restFlash.color = tint;
            restoredBanner.alpha = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.65f, 1.2f, age));
            showingRest = age < 1.2f;
        }

        public BoxCollider gate;
        public GameObject bossHud;
        public Text prompt, resetCaption;
        public Button reset;
        public Image veil;
        public Transform Spawn => FortressProgress.AtGate ? checkpoint : corridorStart;
        Vector3 gateScale, gateCenter;

        void Awake()
        {
            gateScale = gate.transform.localScale;
            gateCenter = gate.transform.localPosition;
        }

        public void SetGateOpening(float openness)
        {
            // Withdraw the membrane into the lintel, then lower it behind the player.
            float lift = gateScale.y * Mathf.Clamp01(openness) * .99f;
            gate.transform.localScale = gateScale - Vector3.up * lift;
            gate.transform.localPosition = gateCenter + Vector3.up * (lift * .5f);
            gate.enabled = openness <= 0f;
        }

        public enum Interaction { None, Beacon, Gate, Watcher }

        public Interaction Nearby(Vector3 feet)
        {
            if (!FortressProgress.AbilitiesUnlocked && (feet - watcher.position).sqrMagnitude < 4.8f * 4.8f)
                return Interaction.Watcher;
            Vector3 center = feet + Vector3.up;
            if (feet.z < gate.bounds.center.z &&
                (gate.ClosestPoint(center) - center).sqrMagnitude < 2.4f * 2.4f)
                return Interaction.Gate;
            if ((feet - beacon.position).sqrMagnitude < 2.8f * 2.8f)
                return Interaction.Beacon;
            return Interaction.None;
        }

        public void ShowPrompt(Interaction nearby)
        {
            prompt.text = nearby switch
            {
                Interaction.Watcher => "[E]   SPEAK TO THE WATCHER",
                Interaction.Gate => FortressProgress.AbilitiesUnlocked ? "[E]   TRAVERSE THE FOG" : "Seek the Watcher at the first pillar.",
                Interaction.Beacon => "[E]   REST AT RESONANCE BEACON",
                _ => ""
            };
        }

        public void Fade(float alpha)
        {
            var color = veil.color;
            color.a = Mathf.Clamp01(alpha);
            veil.color = color;
            veil.enabled = color.a > 0f;
        }
    }
}
