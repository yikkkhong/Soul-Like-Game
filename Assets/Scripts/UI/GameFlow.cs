using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Soul
{
    /// <summary>
    /// Main Map flow: Esc opens the pause menu, death shows YOU DEAD and
    /// pressing R restarts, and the pause menu can return to the home screen.
    /// </summary>
    public sealed class GameFlow : MonoBehaviour
    {
        [Header("References")]
        public CoreVitals vitals;
        public CoreMotor motor;
        public TimeManager clock;
        public OrbitCamera view;

        [Header("Pause")]
        public GameObject pausePanel;
        public Button resumeButton;
        public Button homeButton;
        public Key pauseKey = Key.Escape;

        [Header("Death")]
        public GameObject deathPanel;
        public Text deathText;
        public Text restartHint;
        public Key restartKey = Key.R;
        [Min(0f)] public float deathFadeSeconds = 1.2f;
        [Min(0f)] public float restartDelaySeconds = 0.8f;

        [Header("Scenes")]
        public string homeSceneName = "HomeScreen";

        float deadFor;
        bool dead;
        bool wasPaused;

        void Awake()
        {
            if (pausePanel) pausePanel.SetActive(false);
            if (deathPanel) deathPanel.SetActive(false);
            if (resumeButton) resumeButton.onClick.AddListener(Resume);
            if (homeButton) homeButton.onClick.AddListener(GoHome);
            if (deathText) deathText.text = "YOU DEAD";
            if (restartHint) restartHint.text = "[R]  RESTART";
        }

        void Update()
        {
            bool isDead = vitals != null && vitals.Health <= 0f;
            if (isDead && !dead)
            {
                dead = true;
                deadFor = 0f;
                OnDeath();
            }

            if (dead)
            {
                deadFor += Time.unscaledDeltaTime;
                float t = deathFadeSeconds <= 0f ? 1f : Mathf.Clamp01(deadFor / deathFadeSeconds);
                if (deathText) deathText.color = new Color(0.85f, 0.08f, 0.05f, t);
                if (restartHint) restartHint.color = new Color(0.9f, 0.9f, 0.9f, t);
                var keyboard = Keyboard.current;
                if (deadFor >= restartDelaySeconds && keyboard != null && keyboard[restartKey].wasPressedThisFrame)
                    Restart();
                return;
            }

            var keys = Keyboard.current;
            if (keys != null && keys[pauseKey].wasPressedThisFrame)
            {
                if (TimeManager.Paused) Resume();
                else Pause();
            }
        }

        void OnDeath()
        {
            ClosePauseMenu();
            if (clock) clock.SetPaused(true);
            if (deathPanel) deathPanel.SetActive(true);
            if (deathText) deathText.color = new Color(0.85f, 0.08f, 0.05f, 0f);
            if (restartHint) restartHint.color = new Color(0.9f, 0.9f, 0.9f, 0f);
            if (motor) motor.enabled = false;
            UnlockCursor();
        }

        public void Pause()
        {
            if (dead) return;
            if (clock) clock.SetPaused(true);
            if (pausePanel) pausePanel.SetActive(true);
            UnlockCursor();
            if (resumeButton) resumeButton.Select();
        }

        public void Resume()
        {
            if (dead) return;
            ClosePauseMenu();
            if (clock) clock.SetPaused(false);
            LockCursor();
        }

        public void GoHome()
        {
            if (clock) clock.SetPaused(false);
            SceneManager.LoadScene(homeSceneName);
        }

        public void Restart()
        {
            if (clock) clock.SetPaused(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
        }

        void ClosePauseMenu()
        {
            if (pausePanel) pausePanel.SetActive(false);
        }

        static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
