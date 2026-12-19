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
    /// interact and then walks the player into the hall automatically. Once the
    /// player is inside the veil re-forms behind them to seal the arena, the boss
    /// wakes, and the gate opens again only after the duel is won.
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
        [Tooltip("Used as a fallback walk-in target when no dedicated walk-in stop is assigned.")]
        public Transform entryMarker;
        [Tooltip("Loads the additive arena during Main Map start (hidden) so opening the gate has no scene-load hitch.")]
        public bool preloadArenaOnStart = true;

        [Header("Walk-In Cinematic")]
        [Tooltip("Where the automated walk ends. Sits just inside the hall so the veil can seal behind the player.")]
        public Transform walkInStop;
        [Tooltip("Fallback distance in front of the player when no walk-in stop is assigned.")]
        [Min(0f)] public float walkInFallbackDistance = 4.5f;
        [Min(0.1f)] public float walkInSeconds = 2.5f;
        [Tooltip("How fast the player turns to face the hall while the system drives them.")]
        [Min(0f)] public float walkInTurnDegrees = 540f;
        [Tooltip("Aims the camera at the boss during the walk-in; control returns when the walk ends.")]
        public bool lockCameraOnBoss = true;

        [Header("Seal Behind")]
        [Tooltip("Seconds for the resonance veil to re-form behind the player inside the hall.")]
        [Min(0f)] public float veilReformSeconds = 0.6f;
        [Tooltip("Delay after the boss collapses before the exit veil dissolves.")]
        [Min(0f)] public float victoryGateDelay = 1.2f;

        [Header("Combat Wiring")]
        [Tooltip("Routes the player's CoreBlade hits into the Boss2 WardEmitter, matching Boss Lab setup.")]
        public bool wireBladeOpponent = true;

        enum GateState { Closed, Opening, WalkIn, Sealing, Fighting, OpeningExit, Open }
        GateState state;
        Boss2 boss;
        Boss2Rig bossRig;
        BossAudioController bossAudio;
        BossHud bossHud;
        Collider membraneCollider;
        Vector3 membraneBaseScale;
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
                membraneBaseScale = resonanceMembrane.transform.localScale;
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
            switch (state)
            {
                case GateState.Closed:
                    bool inRange = PlayerInRange();
                    if (prompt && prompt.gameObject.activeSelf != inRange)
                        prompt.gameObject.SetActive(inRange);
                    var keyboard = Keyboard.current;
                    if (inRange && keyboard != null && keyboard[interactKey].wasPressedThisFrame)
                        BeginOpening();
                    break;
                case GateState.WalkIn:
                case GateState.Sealing:
                    // Keep the dormant boss breathing while the player is walked in.
                    if (bossRig)
                    {
                        bossRig.Drift(TimeManager.GameTime);
                        bossRig.Idle(Time.time);
                    }
                    break;
                case GateState.Fighting:
                    if (boss && boss.Current == Boss2.State.Defeated)
                    {
                        state = GateState.OpeningExit;
                        StartCoroutine(OpenExitRoutine());
                    }
                    break;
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
            if (!ResolveArena())
            {
                state = GateState.Closed;
                yield break;
            }
            yield return WalkInRoutine();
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

        Transform ResolveWalkInStop()
        {
            if (walkInStop) return walkInStop;
            return entryMarker;
        }

        Transform BossFocus()
        {
            if (bossRig && bossRig.torso) return bossRig.torso;
            if (boss) return boss.transform;
            return ResolveWalkInStop();
        }

        IEnumerator WalkInRoutine()
        {
            state = GateState.WalkIn;
            CoreMotor motor = player ? player.GetComponent<CoreMotor>() : null;
            Vector3 start = player ? player.position : Vector3.zero;
            Transform stop = ResolveWalkInStop();
            Vector3 target = stop ? stop.position : start + (player ? player.forward : Vector3.forward) * walkInFallbackDistance;
            target.y = start.y;

            Vector3 heading = target - start;
            heading.y = 0f;
            if (heading.sqrMagnitude < 0.0001f) heading = player ? player.forward : Vector3.forward;

            if (motor)
            {
                motor.ScriptedMotion = true;
                if (lockCameraOnBoss && motor.view) motor.view.SetCinematicFocus(BossFocus());
            }

            float elapsed = 0f;
            while (elapsed < walkInSeconds)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                if (player && motor)
                {
                    float t = Mathf.Clamp01(elapsed / walkInSeconds);
                    float eased = t * t * (3f - 2f * t);
                    Vector3 next = Vector3.Lerp(start, target, eased);
                    Vector3 step = next - player.position;
                    step.y = 0f;
                    motor.ScriptedMove(step / Mathf.Max(dt, 0.0001f), dt);
                    motor.ScriptedFace(heading, walkInTurnDegrees, dt);
                }
                yield return null;
            }

            if (motor)
            {
                motor.ClearScriptedMomentum();
                motor.ScriptedMotion = false;
                if (motor.view) motor.view.ClearCinematicFocus();
            }
            yield return SealBehindRoutine();
        }

        IEnumerator SealBehindRoutine()
        {
            state = GateState.Sealing;
            yield return ReformVeil();
            ActivateBoss();
        }

        IEnumerator ReformVeil()
        {
            if (!resonanceMembrane) yield break;
            resonanceMembrane.SetActive(true);
            if (membraneCollider) membraneCollider.enabled = false;
            if (veilLight) veilLight.enabled = true;

            Transform membrane = resonanceMembrane.transform;
            Vector3 flatScale = new Vector3(membraneBaseScale.x, 0.02f, membraneBaseScale.z);
            if (veilReformSeconds <= 0f)
            {
                membrane.localScale = membraneBaseScale;
            }
            else
            {
                membrane.localScale = flatScale;
                float elapsed = 0f;
                while (elapsed < veilReformSeconds && resonanceMembrane)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / veilReformSeconds);
                    membrane.localScale = Vector3.Lerp(flatScale, membraneBaseScale, t * t * (3f - 2f * t));
                    yield return null;
                }
                if (membrane) membrane.localScale = membraneBaseScale;
            }
            if (membraneCollider) membraneCollider.enabled = true;
        }

        IEnumerator OpenExitRoutine()
        {
            if (victoryGateDelay > 0f) yield return new WaitForSeconds(victoryGateDelay);
            if (membraneCollider) membraneCollider.enabled = false;
            if (veilLight) veilLight.enabled = false;
            yield return CollapseMembrane();
            state = GateState.Open;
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
            if (!boss)
            {
                state = GateState.Open;
                return;
            }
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
