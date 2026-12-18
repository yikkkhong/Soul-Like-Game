using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Soul
{
    /// <summary>
    /// Boss2 entry gate: shows an interact prompt in front of the Resonance Veil,
    /// collapses the veil on interact, loads the additive boss arena behind the
    /// gatehouse and wakes the boss once the player has stepped into the room.
    /// </summary>
    public sealed class Boss2GateEncounter : MonoBehaviour
    {
        [Header("Gate")]
        public Transform player;
        public Transform interactionPoint;
        [Min(0.5f)] public float interactionRadius = 2.8f;
        public Key interactKey = Key.E;
        public GameObject resonanceMembrane;
        public Light veilLight;
        [Min(0f)] public float veilCollapseSeconds = 0.35f;

        [Header("Prompt")]
        public Text prompt;
        public string promptMessage = "[E]  Enter the Hollow Duelist's Hall";

        [Header("Boss2 Arena")]
        public string arenaSceneName = "Boss2 Arena";
        public string bossRootName = "Boss2";
        public Transform entryMarker;

        [Header("Combat Wiring")]
        [Tooltip("Routes the player's CoreBlade hits into the Boss2 WardEmitter, matching Boss Lab setup.")]
        public bool wireBladeOpponent = true;

        enum GateState { Closed, Opening, WaitingForEntry, Fighting }
        GateState state;
        Boss2 boss;
        BossHud bossHud;
        Collider membraneCollider;

        void Awake()
        {
            if (resonanceMembrane)
            {
                membraneCollider = resonanceMembrane.GetComponent<Collider>();
                resonanceMembrane.SetActive(true);
            }
            if (membraneCollider) membraneCollider.enabled = true;
            if (veilLight) veilLight.enabled = true;
            if (prompt)
            {
                prompt.text = promptMessage;
                prompt.gameObject.SetActive(false);
            }
            state = GateState.Closed;
        }

        bool PlayerInRange()
        {
            if (!player || !interactionPoint) return false;
            Vector3 offset = player.position - interactionPoint.position;
            offset.y = 0f;
            return offset.magnitude <= interactionRadius;
        }

        void Update()
        {
            if (state == GateState.Closed)
            {
                bool inRange = PlayerInRange();
                if (prompt && prompt.gameObject.activeSelf != inRange)
                    prompt.gameObject.SetActive(inRange);
                var keyboard = Keyboard.current;
                if (inRange && keyboard != null && keyboard[interactKey].wasPressedThisFrame)
                    BeginOpening();
            }
            else if (state == GateState.WaitingForEntry)
            {
                if (player && entryMarker && player.position.z >= entryMarker.position.z)
                    ActivateBoss();
            }
        }

        public void BeginOpening()
        {
            if (state != GateState.Closed) return;
            state = GateState.Opening;
            if (prompt) prompt.gameObject.SetActive(false);
            if (membraneCollider) membraneCollider.enabled = false;
            if (veilLight) veilLight.enabled = false;
            StartCoroutine(OpenGateRoutine());
        }

        IEnumerator OpenGateRoutine()
        {
            StartCoroutine(CollapseMembrane());
            var op = SceneManager.LoadSceneAsync(arenaSceneName, LoadSceneMode.Additive);
            if (op == null)
            {
                Debug.LogError($"{name}: could not load additive scene '{arenaSceneName}'. Add it to Build Settings.", this);
                yield break;
            }
            yield return op;
            state = ResolveArena() ? GateState.WaitingForEntry : GateState.Closed;
        }

        IEnumerator CollapseMembrane()
        {
            if (!resonanceMembrane) yield break;
            if (veilCollapseSeconds <= 0f || !resonanceMembrane.activeSelf)
            {
                resonanceMembrane.SetActive(false);
                yield break;
            }
            Transform membrane = resonanceMembrane.transform;
            Vector3 startScale = membrane.localScale;
            Vector3 endScale = new Vector3(startScale.x, 0.02f, startScale.z);
            float elapsed = 0f;
            while (elapsed < veilCollapseSeconds && resonanceMembrane)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / veilCollapseSeconds);
                membrane.localScale = Vector3.Lerp(startScale, endScale, t * t);
                yield return null;
            }
            if (resonanceMembrane) resonanceMembrane.SetActive(false);
        }

        bool ResolveArena()
        {
            Scene arena = SceneManager.GetSceneByName(arenaSceneName);
            if (!arena.IsValid() || !arena.isLoaded) return false;

            GameObject bossObject = null;
            BossHud hud = null;
            foreach (GameObject root in arena.GetRootGameObjects())
            {
                if (!bossObject)
                {
                    Transform found = FindDeep(root.transform, bossRootName);
                    if (found) bossObject = found.gameObject;
                }
                if (!hud) hud = root.GetComponentInChildren<BossHud>(true);
            }
            if (!bossObject) return false;

            boss = bossObject.GetComponent<Boss2>();
            if (!boss) return false;
            boss.player = player;
            bossObject.SetActive(false);

            bossHud = hud;
            if (bossHud)
            {
                bossHud.boss = boss;
                bossHud.gameObject.SetActive(false);
            }
            return true;
        }

        void ActivateBoss()
        {
            if (!boss) return;
            state = GateState.Fighting;
            boss.player = player;
            if (wireBladeOpponent && player)
            {
                CoreBlade blade = player.GetComponent<CoreBlade>();
                WardEmitter emitter = boss.GetComponent<WardEmitter>();
                if (blade && emitter) blade.opponent = emitter;
            }
            boss.gameObject.SetActive(true);
            if (bossHud)
            {
                bossHud.boss = boss;
                bossHud.gameObject.SetActive(true);
            }
        }

        static Transform FindDeep(Transform root, string targetName)
        {
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), targetName);
                if (found) return found;
            }
            return null;
        }
    }
}
