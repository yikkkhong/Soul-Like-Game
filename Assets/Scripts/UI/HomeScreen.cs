using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Soul
{
    /// <summary>
    /// Minimal Dark-Souls-style home screen: a title over black, with Start and Quit.
    /// Save data is intentionally not wired up yet.
    /// </summary>
    public sealed class HomeScreen : MonoBehaviour
    {
        [Header("Scenes")]
        [Tooltip("Scene loaded by START GAME.")]
        public string gameSceneName = "Main Map";

        [Header("UI")]
        public Button startButton;
        public Button quitButton;

        void Awake()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (startButton) startButton.onClick.AddListener(StartGame);
            if (quitButton) quitButton.onClick.AddListener(QuitGame);
            if (startButton) startButton.Select();
        }

        public void StartGame()
        {
            SceneManager.LoadScene(gameSceneName);
        }

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
