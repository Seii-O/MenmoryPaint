using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MemoryPaint
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string firstLevel = "Level_01_Classroom";
        [SerializeField] private Button continueButton;
        private bool loading;

        private void OnEnable()
        {
            continueButton.interactable = TryGetSave(out _);
        }

        public void StartNew()
        {
            if (loading || !Application.CanStreamedLevelBeLoaded(firstLevel)) return;
            loading = true;
            GameProgressManager.ResetForLaunch();
            SceneManager.LoadScene(firstLevel);
        }

        public void Continue()
        {
            if (loading || !TryGetSave(out var save)) return;
            loading = true;
            GameProgressManager.ResetForLaunch(save);
            SceneManager.LoadScene(save.scene);
        }

        public void Quit() => PauseMenuController.QuitGame();

        private bool TryGetSave(out ContinueSave save) =>
            ContinueSave.TryRead(out save) && save.scene != gameObject.scene.name;
    }
}
