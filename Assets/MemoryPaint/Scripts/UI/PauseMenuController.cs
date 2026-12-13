using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace MemoryPaint
{
    [DefaultExecutionOrder(-90)]
    public sealed class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private GameModeController gameMode;
        [SerializeField] private KeyCode pauseKey = KeyCode.Escape;
        [SerializeField] private string mainMenuScene = "MainMenu";
        private GameMode resumeMode;
        private float previousTimeScale;
        private bool paused;
        private bool leaving;

        private void Awake() => panel.SetActive(false);

        private void Update()
        {
            if (leaving || !Input.GetKeyDown(pauseKey)) return;
            if (paused) Resume();
            else if (gameMode.IsMode(GameMode.Explore) && gameMode.ChangedFrame != Time.frameCount) Open();
        }

        public void Open()
        {
            if (paused || leaving) return;
            paused = true;
            resumeMode = gameMode.CurrentMode;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            gameMode.SetMode(GameMode.Paused);
            EventSystem.current?.SetSelectedGameObject(null);
            panel.SetActive(true);
        }

        public void Resume()
        {
            if (!paused) return;
            paused = false;
            panel.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(null);
            Time.timeScale = previousTimeScale;
            gameMode.SetMode(resumeMode);
        }

        public void SaveAndReturn()
        {
            if (!paused || leaving || !Application.CanStreamedLevelBeLoaded(mainMenuScene)) return;
            var progress = GameProgressManager.Instance;
            if (progress == null) return;
            progress.SaveContinue(gameObject.scene.name);
            leaving = true;
            Resume();
            SceneManager.LoadScene(mainMenuScene);
        }

        public void Quit()
        {
            if (!paused || leaving) return;
            leaving = true;
            Resume();
            QuitGame();
        }

        private void OnDestroy()
        {
            if (paused) Time.timeScale = previousTimeScale;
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
