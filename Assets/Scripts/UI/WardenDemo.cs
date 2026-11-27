using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Soul
{
    [DefaultExecutionOrder(-100)]
    public sealed class WardenDemo : MonoBehaviour
    {
        public enum Stage { Title, Entering, Playing, Victory, Defeat, Restarting }
        public Stage Current { get; private set; }
        public ThresholdWarden boss;
        public BossAudioController music;
        public Transform sweepStart, sweepEnd, lookAt;
        public GameObject title, hud, result;
        public CanvasGroup titleGroup, resultGroup;
        public Button start, retry;
        public Text outcome;
        public Image accent;
        [Min(.1f)] public float sweepSeconds = 9f, enterSeconds = 1.1f;
        static bool skipTitle;
        InputAction restartAction;
        bool restartRequested;
        float elapsed;
        Vector3 playPosition, fromPosition;
        Quaternion playRotation, fromRotation;
        CoreBlade Player => boss.ward.player;
        OrbitCamera View => Player.motor.view;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() => skipTitle = false;

        void Awake()
        {
            playPosition = View.transform.position;
            playRotation = View.transform.rotation;
            restartAction = new InputAction("Restart encounter", InputActionType.Button, "<Keyboard>/r");
            restartAction.performed += _ => restartRequested = true;
            start.onClick.AddListener(Begin);
            retry.onClick.AddListener(Restart);
            result.SetActive(false);
            if (skipTitle)
            {
                skipTitle = false;
                Play();
                return;
            }
            Current = Stage.Title;
            Control(false);
            hud.SetActive(false);
            title.SetActive(true);
            Unlock();
            Sweep();
        }

        void Control(bool on)
        {
            Player.motor.enabled = on;
            Player.enabled = on;
            Player.shield.enabled = on;
            View.enabled = on;
            boss.enabled = on;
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

        public void Begin()
        {
            if (Current != Stage.Title) return;
            Current = Stage.Entering;
            music.StartEncounter();
            fromPosition = View.transform.position;
            fromRotation = View.transform.rotation;
            elapsed = 0;
            titleGroup.interactable = titleGroup.blocksRaycasts = false;
        }

        void Play()
        {
            Current = Stage.Playing;
            music.StartEncounter();
            title.SetActive(false);
            hud.SetActive(true);
            View.transform.SetPositionAndRotation(playPosition,playRotation);
            Control(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            switch (Current)
            {
                case Stage.Title:
                    Sweep();
                    break;
                case Stage.Entering:
                    float t = Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/enterSeconds));
                    titleGroup.alpha = 1-t;
                    View.transform.SetPositionAndRotation(Vector3.Lerp(fromPosition,playPosition,t),Quaternion.Slerp(fromRotation,playRotation,t));
                    if (t >= 1) Play();
                    break;
                case Stage.Playing:
                    if (boss.State == WardenState.Defeated) End(true);
                    else if (Player.vitals.Health <= 0) End(false);
                    break;
                case Stage.Victory:
                case Stage.Defeat:
                    resultGroup.alpha = Mathf.Clamp01(elapsed/.32f);
                    if (restartRequested) Restart();
                    break;
            }
        }

        void End(bool won)
        {
            Current = won ? Stage.Victory : Stage.Defeat;
            Control(false);
            music.EndEncounter();
            boss.cadence.Cancel();
            boss.rupture.Cancel();
            Player.edge.enabled = false;
            hud.SetActive(false);
            outcome.text = won ? "WARDEN FALLEN" : "CORE LOST";
            accent.color = won ? new Color(1,.72f,.36f) : new Color(.98f,.32f,.22f);
            elapsed = resultGroup.alpha = 0;
            result.SetActive(true);
            restartAction.Enable();
            Unlock();
        }

        void OnDestroy() => restartAction?.Dispose();

        public void Restart()
        {
            if (Current != Stage.Victory && Current != Stage.Defeat) return;
            Current = Stage.Restarting;
            skipTitle = true;
            SceneManager.LoadScene(gameObject.scene.path);
        }
    }
}
