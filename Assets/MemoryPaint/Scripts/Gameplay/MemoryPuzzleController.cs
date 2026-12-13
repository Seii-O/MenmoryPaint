using System;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryPaint
{
    public sealed class MemoryPuzzleController : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text[] slots;
        [SerializeField] private PageDefinition[] correctOrder;
        private PageDefinition[] current;
        private string[] emptyLabels;
        private PageDefinition selected;
        [SerializeField] private GameModeController gameMode;
        [SerializeField] private PuzzleState puzzle;
        [SerializeField] private Text feedback;
        [SerializeField] private KeyCode submitKey = KeyCode.E;
        [SerializeField] private KeyCode closeKey = KeyCode.Escape;
        [SerializeField, TextArea] private string openingHint = "先点击左侧一张册页，再点击右侧槽位";
        [SerializeField, TextArea] private string selectedHint = "已选择：{0}。点击右侧槽位放入";
        [SerializeField, TextArea] private string placedHint = "已放入第 {0} 格。可继续选页或提交";
        [SerializeField, TextArea] private string incompleteHint = "请填满所有槽位后再提交";
        [SerializeField, TextArea] private string incorrectHint = "顺序不对，可以继续调整已放入的册页";
        [SerializeField, TextArea] private string invalidSetupHint = "记忆谜题配置不完整，请检查槽位与正确顺序";
        [SerializeField] private string filledSlotFormat = "{0}. {1}";
        public event Action Solved;

        public void Configure(GameObject root, Text[] slotLabels, PageDefinition[] answer, GameModeController mode, PuzzleState state, Text feedbackText)
        { panel = root; slots = slotLabels; correctOrder = answer; gameMode = mode; puzzle = state; feedback = feedbackText; panel.SetActive(false); }

        public void Open()
        {
            if (!gameMode.IsMode(GameMode.Explore)) return;
            if (emptyLabels == null)
                emptyLabels = Array.ConvertAll(slots, slot => slot == null ? string.Empty : slot.text);
            current = new PageDefinition[slots.Length];
            selected = null;
            feedback.text = openingHint;
            Refresh();
            gameMode.SetMode(GameMode.Memory);
            panel.SetActive(true);
        }

        private void Update()
        {
            if (!gameMode.IsMode(GameMode.Memory) || gameMode.ChangedFrame == Time.frameCount) return;
            if (Input.GetKeyDown(submitKey)) Submit();
            else if (Input.GetKeyDown(closeKey) && gameMode.IsMode(GameMode.Memory)) Close();
        }

        public void Select(PageDefinition page)
        {
            if (!gameMode.IsMode(GameMode.Memory) || page == null) return;
            selected = page;
            feedback.text = string.Format(selectedHint, page.displayName);
        }

        public void Place(int index)
        {
            if (current == null || index < 0 || index >= current.Length) return;
            if (selected == null)
            {
                feedback.text = openingHint;
                return;
            }

            int previousIndex = Array.IndexOf(current, selected);
            if (previousIndex >= 0 && previousIndex != index)
                current[previousIndex] = current[index];
            current[index] = selected;
            selected = null;
            Refresh();
            feedback.text = string.Format(placedHint, index + 1);
        }

        public void Submit()
        {
            if (current == null || !gameMode.IsMode(GameMode.Memory)) return;
            if (current.Length == 0 || current.Length != correctOrder.Length || Array.Exists(correctOrder, page => page == null))
            {
                feedback.text = invalidSetupHint;
                return;
            }
            if (Array.Exists(current, page => page == null))
            {
                feedback.text = incompleteHint;
                return;
            }
            for (int i = 0; i < current.Length; i++)
            {
                if (current[i] == correctOrder[i]) continue;
                feedback.text = incorrectHint;
                return;
            }
            puzzle.Complete();
            Close();
            Solved?.Invoke();
        }
        public void Close() { panel.SetActive(false); gameMode.SetMode(GameMode.Explore); }
        private void Refresh()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                slots[i].text = current[i] == null
                    ? emptyLabels[i]
                    : string.Format(filledSlotFormat, i + 1, current[i].displayName);
            }
        }
    }
}
