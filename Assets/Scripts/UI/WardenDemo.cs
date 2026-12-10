using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Soul
{
    [DefaultExecutionOrder(-100)]
    public sealed class WardenDemo : MonoBehaviour
    {
        public enum Stage { Title, Entering, Playing, Victory, Defeat, Restarting, Exploring, Crossing }
        public Stage Current { get; private set; }
        public ThresholdWarden boss;
        public BossAudioController music;
        public FortressApproach approach;
        public Transform sweepStart, sweepEnd, lookAt;
        public GameObject title, hud, result;
        public CanvasGroup titleGroup, resultGroup;
        public Button start, retry;
        public GameObject pausePanel;
        public Button quit, resume, mainPage;
        public Transform talkPrompt;
        ResonanceFlask flask;
        CursorLockMode beforePause;
        bool cursorWasVisible;
        TimeManager Clock => Player.motor.clock;
        public Text outcome;
        public Image accent;
        [Min(.1f)] public float sweepSeconds = 9f, enterSeconds = 1.1f;
        const float CrossingSeconds = .65f;
        static bool skipTitle;
        bool crossed;
        float elapsed;
        Vector3 arenaSpawn, fromPosition, cameraDestination;
        Quaternion arenaFacing, fromRotation, cameraFacing;
        Transform combatTarget;
        CoreBlade Player => boss.ward.player;
        OrbitCamera View => Player.motor.view;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() => skipTitle = false;

        void Awake()
        {
            arenaSpawn = Player.transform.position;
            arenaFacing = Player.transform.rotation;
            combatTarget = View.practiceTarget;
            flask = Player.GetComponent<ResonanceFlask>();
            start.interactable = FortressProgress.CanContinue;
            start.onClick.AddListener(Begin);
            quit.onClick.AddListener(QuitGame);
            resume.onClick.AddListener(Resume);
            mainPage.onClick.AddListener(MainPage);
            pausePanel.SetActive(false);
            retry.onClick.AddListener(Restart);
            approach.reset.onClick.AddListener(ResetProgress);
            result.SetActive(false);
            Control(false, false);
            hud.SetActive(false);
            title.SetActive(!skipTitle);
            if (skipTitle)
            {
                skipTitle = false;
                PlaceAtCheckpoint();
                Explore();
                return;
            }
            Current = Stage.Title;
            Unlock();
            Sweep();
        }

        System.Collections.IEnumerator Start()
        {
            Player.motor.synth.PrepareWind();
            var bossHud = approach.bossHud.GetComponent<WardenHud>();
            if (bossHud) bossHud.PrepareGlyphs();
            // Let the first title frame initialize URP and the scene pools.
            yield return null;
            var camera = View.GetComponent<Camera>();
            var pose = camera.transform;
            pose.GetPositionAndRotation(out var position, out var rotation);
            var target = RenderTexture.GetTemporary(96, 64, 24, RenderTextureFormat.Default);
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            var armor = boss.mechanism.Armor;
            var orb = boss.cadence.orbs[0];
            var orbPosition = orb.skin.transform.position;
            try
            {
                var gateCenter = approach.gate.bounds.center;
                pose.SetPositionAndRotation(gateCenter - Vector3.forward * 7f, Quaternion.identity);
                RenderPipeline.SubmitRenderRequest(camera, request);
                armor.Preview(true);
                var forward = boss.mechanism.housing.forward;
                orb.Preview(boss.core.bounds.center - forward * 2f, true);
                pose.SetPositionAndRotation(boss.core.bounds.center - forward * 10f, Quaternion.LookRotation(forward));
                RenderPipeline.SubmitRenderRequest(camera, request);
            }
            finally
            {
                orb.Preview(orbPosition, false);
                armor.Preview(false);
                pose.SetPositionAndRotation(position, rotation);
                RenderTexture.ReleaseTemporary(target);
            }
        }

        void ResetProgress()
        {
            if (Current != Stage.Title) return;
            FortressProgress.Reset();
            Begin();
        }

        void Pause()
        {
            beforePause = Cursor.lockState;
            cursorWasVisible = Cursor.visible;
            Clock.SetPaused(true);
            pausePanel.SetActive(true);
            Unlock();
        }

        void Resume()
        {
            if (!TimeManager.Paused) return;
            pausePanel.SetActive(false);
            Clock.SetPaused(false);
            Cursor.lockState = beforePause;
            Cursor.visible = cursorWasVisible;
        }

        void MainPage()
        {
            Clock.SetPaused(false);
            Current = Stage.Restarting;
            skipTitle = false;
            SceneManager.LoadScene(gameObject.scene.path);
        }

        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Control(bool moving, bool combat)
        {
            Player.motor.enabled = moving;
            Player.enabled = Player.shield.enabled = moving && FortressProgress.AbilitiesUnlocked;
            View.enabled = moving;
            boss.enabled = combat;
            approach.bossHud.SetActive(combat);
        }

        static void Unlock()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Sweep()
        {
            float t = .5f - .5f*Mathf.Cos(elapsed*Mathf.PI/sweepSeconds);
            Vector3 pos = Vector3.Lerp(sweepStart.position,sweepEnd.position,t);
            View.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(lookAt.position-pos));
        }

        void PlaceAtCheckpoint()
        {
            Transform spawn = approach.Spawn;
            Player.motor.PlaceAt(spawn.position, spawn.rotation);
            View.ReleaseTarget();
            View.ArrivalPose(spawn.eulerAngles.y, out cameraDestination, out cameraFacing);
        }

        public void Begin()
        {
            if (Current != Stage.Title) return;
            Current = Stage.Entering;
            fromPosition = View.transform.position;
            fromRotation = View.transform.rotation;
            PlaceAtCheckpoint();
            elapsed = 0;
            titleGroup.interactable = titleGroup.blocksRaycasts = false;
            hud.SetActive(true);
        }

        void Explore()
        {
            Current = Stage.Exploring;
            title.SetActive(false);
            hud.SetActive(true);
            approach.Fade(0f);
            View.transform.SetPositionAndRotation(cameraDestination, cameraFacing);
            Control(true, false);
            Player.motor.synth.SetExploring(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Interact(FortressApproach.Interaction nearby)
        {
            if (nearby == FortressApproach.Interaction.None) return;
            if (nearby == FortressApproach.Interaction.Watcher)
            {
                talkPrompt.gameObject.SetActive(false);
                approach.lorePage.SetActive(true);
                approach.prismPage.SetActive(false);
                approach.dialogue.SetActive(true);
                approach.ShowPrompt(FortressApproach.Interaction.None);
                Control(false, false);
                return;
            }
            if (nearby == FortressApproach.Interaction.Gate && !FortressProgress.AbilitiesUnlocked) return;
            FortressProgress.ReachGate();
            if (nearby == FortressApproach.Interaction.Beacon)
            {
                Player.vitals.Heal(Player.vitals.tuning.health);
                Player.vitals.RefillStamina();
                flask.Refill();
                foreach (var gear in Player.courtyardGears)
                    if (gear) gear.RespawnIfDefeated();
                approach.ShowRest();
                Player.motor.synth.PlayFlaskChime();
                approach.ShowPrompt(nearby);
                return;
            }
            Current = Stage.Crossing;
            elapsed = 0f;
            crossed = false;
            Control(false, false);
            approach.ShowPrompt(FortressApproach.Interaction.None);
        }

        void CrossGate()
        {
            float t = Mathf.Clamp01(elapsed / CrossingSeconds);
            float opening = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(2f*t - 1f));
            approach.SetGateOpening(opening);
            approach.Fade(opening);
            if (!crossed && t >= .5f)
            {
                crossed = true;
                Player.motor.PlaceAt(arenaSpawn, arenaFacing);
                View.ArrivalPose(arenaFacing.eulerAngles.y, out var position, out var facing);
                View.transform.SetPositionAndRotation(position, facing);
                View.practiceTarget = combatTarget;
                Player.motor.synth.SetExploring(false);
            }
            if (t < 1f) return;
            Current = Stage.Playing;
            Control(true, true);
            music.StartEncounter();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            var keyboard = Keyboard.current;
            bool active = Current == Stage.Exploring || Current == Stage.Playing;
            if (active && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (TimeManager.Paused) Resume(); else Pause();
                return;
            }
            if (TimeManager.GameplaySuspended) return;
            if (active && !approach.dialogue.activeSelf && keyboard != null && keyboard.rKey.wasPressedThisFrame &&
                !Player.motor.ScriptedMotion && !Clock.HitStopped) flask.Drink();
            switch (Current)
            {
                case Stage.Title:
                    Sweep();
                    break;
                case Stage.Entering:
                    float t = Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/enterSeconds));
                    titleGroup.alpha = 1-t;
                    approach.Fade(Mathf.SmoothStep(0,1,Mathf.Min(t/.22f, (1-t)/.28f)));
                    View.transform.SetPositionAndRotation(Vector3.Lerp(fromPosition,cameraDestination,t),Quaternion.Slerp(fromRotation,cameraFacing,t));
                    if (t >= 1f) Explore();
                    break;
                case Stage.Exploring:
                    if (Player.vitals.Health <= 0f) { End(false); break; }
                    if (approach.dialogue.activeSelf)
                    {
                        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
                        {
                            if (approach.lorePage.activeSelf)
                            {
                                approach.lorePage.SetActive(false);
                                approach.prismPage.SetActive(true);
                                break;
                            }
                            FortressProgress.AbilitiesUnlocked = true;
                            Player.motor.synth.Play(CombatSound.Ignition);
                            approach.dialogue.SetActive(false);
                            Control(true, false);
                            Cursor.lockState = CursorLockMode.Locked;
                            Cursor.visible = false;
                        }
                        break;
                    }
                    var nearby = approach.Nearby(Player.transform.position);
                    bool talk = nearby == FortressApproach.Interaction.Watcher;
                    talkPrompt.gameObject.SetActive(talk);
                    if (talk) talkPrompt.rotation = View.transform.rotation;
                    approach.ShowPrompt(talk ? FortressApproach.Interaction.None : nearby);
                    if (!flask.Channeling && keyboard != null && keyboard.eKey.wasPressedThisFrame) Interact(nearby);
                    break;
                case Stage.Crossing:
                    CrossGate();
                    break;
                case Stage.Playing:
                    if (boss.State == WardenState.Defeated) End(true);
                    else if (Player.vitals.Health <= 0) End(false);
                    break;
                case Stage.Victory:
                case Stage.Defeat:
                    resultGroup.alpha = Mathf.Clamp01(elapsed/.32f);
                    if (Current == Stage.Defeat && elapsed >= 2.5f) Restart();
                    break;
            }
        }

        void End(bool won)
        {
            flask.CancelDrink();
            talkPrompt.gameObject.SetActive(false);
            Current = won ? Stage.Victory : Stage.Defeat;
            Control(false, false);
            Player.motor.synth.SetExploring(false);
            music.EndEncounter();
            boss.cadence.Cancel();
            boss.rupture.Cancel();
            Player.edge.enabled = false;
            hud.SetActive(false);
            outcome.text = won ? "WARDEN FALLEN" : "CORE LOST";
            accent.color = won ? new Color(1,.72f,.36f) : new Color(.98f,.32f,.22f);
            elapsed = resultGroup.alpha = 0;
            result.SetActive(true);
            Unlock();
        }

        public void Restart()
        {
            if (Current != Stage.Victory && Current != Stage.Defeat &&
                Current != Stage.Exploring && Current != Stage.Playing) return;
            Current = Stage.Restarting;
            skipTitle = true;
            SceneManager.LoadScene(gameObject.scene.path);
        }
    }
}
