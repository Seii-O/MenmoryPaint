using UnityEngine;
using UnityEngine.UI;

namespace MemoryPaint
{
    public sealed class PasswordPuzzle : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private InputField input;
        [SerializeField] private Text feedback;
        [SerializeField] private GameModeController gameMode;
        [SerializeField] private PuzzleState puzzle;
        [SerializeField] private TimeStateController timeState;
        [SerializeField] private string correctPassword = "1720";
        [SerializeField] private KeyCode submitKey = KeyCode.Return;
        [SerializeField] private KeyCode alternateSubmitKey = KeyCode.KeypadEnter;
        [SerializeField] private KeyCode closeKey = KeyCode.Escape;
        [SerializeField, TextArea] private string openingHint = "输入四位密码";
        [SerializeField, TextArea] private string successHint = "抽屉已打开，获得钟楼纸条";
        [SerializeField, TextArea] private string wrongHint = "密码错误";
        public void Configure(GameObject root, InputField field, Text feedbackText, GameModeController mode, PuzzleState state, string password)
        { panel = root; input = field; feedback = feedbackText; gameMode = mode; puzzle = state; correctPassword = password; panel.SetActive(false); }
        public void Open()
        {
            if (!gameMode.IsMode(GameMode.Explore) || puzzle.IsCompleted
                || (timeState != null && timeState.CurrentState != TimeState.Present)) return;
            panel.SetActive(true);
            input.text = "";
            feedback.text = openingHint;
            gameMode.SetMode(GameMode.Modal);
            input.ActivateInputField();
        }
        private void Update()
        {
            if (panel == null || !panel.activeSelf || !gameMode.IsMode(GameMode.Modal)
                || gameMode.ChangedFrame == Time.frameCount) return;
            if (Input.GetKeyDown(submitKey) || Input.GetKeyDown(alternateSubmitKey)) Submit();
            else if (Input.GetKeyDown(closeKey)) Close();
        }
        public void Submit() { if (input.text == correctPassword) { feedback.text = successHint; puzzle.Complete(); panel.SetActive(false); gameMode.SetMode(GameMode.Explore); } else feedback.text = wrongHint; }
        public void Close() { panel.SetActive(false); gameMode.SetMode(GameMode.Explore); }
    }
}
