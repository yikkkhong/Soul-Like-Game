using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Soul
{
    /// <summary>
    /// Boss2 entry gate: shows an interact prompt in front of the Resonance Veil,
    /// preloads the additive arena behind the gatehouse, collapses the veil on
    /// interact and wakes the boss once the player has stepped into the room.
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
        public string arenaSceneName = "Boss Lab";
        public string arenaRootName = "Boss2 Arena";
        public string bossRootName = "Boss2";
        [Tooltip("Lab-only objects under this child are switched off when the arena is loaded additively, so Boss Lab can still be tested on its own.")]
        public string testRigRootName = "--- LAB TEST RIG ---";
        [Tooltip("Player crossing this marker wakes the dormant boss and starts the duel.")]
        public Transform entryMarker;
        [Tooltip("Loads the additive arena during Main Map start (hidden) so opening the gate has no scene-load hitch.")]
        public bool preloadArenaOnStart = true;

        [Header("Combat Wiring")]
        [Tooltip("Routes the player's CoreBlade hits into the Boss2 WardEmitter, matching Boss Lab setup.")]
        public bool wireBladeOpponent = true;

        enum GateState { Closed, Opening, WaitingForEntry, Fighting }
        GateState state;
        Boss2 boss;
        Boss2Rig bossRig;
        BossAudioController bossAudio;
        BossHud bossHud;
        Collider membraneCollider;
        Coroutine preloadRoutine;
        bool arenaLoadStarted;
        bool arenaReady;

        void Awake()
        {
            if (string.IsNullOrEmpty(arenaRootName)) arenaRootName = "Boss2 Arena";
            if (string.IsNullOrEmpty(arenaSceneName)) arenaSceneName = "Boss Lab";
            if (string.IsNullOrEmpty(bossRootName)) bossRootName = "Boss2";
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

        void Start()
        {
            if (preloadArenaOnStart && !arenaLoadStarted)
                preloadRoutine = StartCoroutine(LoadArenaRoutine(false));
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
                if (bossRig)
                {
                    bossRig.Drift(TimeManager.GameTime);
                    bossRig.Idle(Time.time);
                }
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
            StartCoroutine(CollapseMembrane());
            StartCoroutine(OpenGateRoutine());
        }

        IEnumerator OpenGateRoutine()
        {
            if (preloadRoutine != null) yield return preloadRoutine;
            if (!arenaReady)
            {
                yield return LoadArenaRoutine(true);
            }
            else
            {
                RevealArena();
            }
            state = ResolveArena() ? GateState.WaitingForEntry : GateState.Closed;
        }

        IEnumerator LoadArenaRoutine(bool reveal)
        {
            arenaLoadStarted = true;
            Scene arena = SceneManager.GetSceneByName(arenaSceneName);
            if (!arena.IsValid() || !arena.isLoaded)
            {
                var op = SceneManager.LoadSceneAsync(arenaSceneName, LoadSceneMode.Additive);
                if (op == null)
                {
                    Debug.LogError($"{name}: could not load additive scene '{arenaSceneName}'. Add it to Build Settings.", this);
                    arenaLoadStarted = false;
                    preloadRoutine = null;
                    yield break;
                }
                yield return op;
            }
            arenaReady = true;
            DisableTestRig();
            if (reveal) RevealArena();
            else HideArena();
            preloadRoutine = null;
        }

        // Boss Lab doubles as the additive arena; its practice player, camera,
        // clock, debris and HUD must stay off while it is hosted inside Main Map.
        void DisableTestRig()
        {
            if (string.IsNullOrEmpty(testRigRootName)) return;
            Scene arena = SceneManager.GetSceneByName(arenaSceneName);
            if (!arena.IsValid() || !arena.isLoaded) return;
            foreach (GameObject root in arena.GetRootGameObjects())
            {
                Transform rig = FindDeep(root.transform, testRigRootName);
                if (rig && rig.gameObject.activeSelf) rig.gameObject.SetActive(false);
            }
        }

        void HideArena()
        {
            Scene arena = SceneManager.GetSceneByName(arenaSceneName);
            if (!arena.IsValid() || !arena.isLoaded) return;
            foreach (GameObject root in arena.GetRootGameObjects())
                if (root.name == arenaRootName && root.activeSelf)
                    root.SetActive(false);
        }

        void RevealArena()
        {
            Scene arena = SceneManager.GetSceneByName(arenaSceneName);
            if (!arena.IsValid() || !arena.isLoaded) return;
            foreach (GameObject root in arena.GetRootGameObjects())
                if (root.name == arenaRootName && !root.activeSelf)
                    root.SetActive(true);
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
            // Boss Lab wires the shockwave to its practice blade; point it at the real player.
            Boss2Shockwave shockwave = bossObject.GetComponentInChildren<Boss2Shockwave>(true);
            if (shockwave) shockwave.player = player ? player.GetComponent<CoreBlade>() : null;
            boss.enabled = false;
            bossAudio = null;
            foreach (BossAudioController audio in bossObject.GetComponentsInChildren<BossAudioController>(true))
            {
                audio.enabled = false;
                if (!bossAudio) bossAudio = audio;
            }
            bossObject.SetActive(true);
            bossRig = boss.rig ? boss.rig : bossObject.GetComponent<Boss2Rig>();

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
            if (bossAudio) bossAudio.enabled = true;
            boss.enabled = true;
            bossRig = null;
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
