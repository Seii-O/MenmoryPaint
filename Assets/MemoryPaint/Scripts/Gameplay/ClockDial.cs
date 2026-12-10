using UnityEngine;
using UnityEngine.UI;

namespace MemoryPaint
{
    public sealed class ClockDial : MonoBehaviour
    {
        public LayoutSwitchController layout;
        public PuzzleState puzzle;
        public Text label;
        public Text feedback;
        [TextArea] public string blockedText = "当前布局看不清钟面，按 F 切换布局";
        public string[] times = { "12:00", "15:40", "17:20" };
        public string answer = "17:20";
        private int index;

        private void Start()
        {
            if (puzzle.IsCompleted)
                label.text = answer;
        }

        public void Advance()
        {
            if (puzzle.IsCompleted || times.Length == 0) return;
            if (layout.IsA)
            {
                feedback.text = blockedText;
                return;
            }
            index = (index + 1) % times.Length;
            label.text = times[index];
            if (times[index] == answer) puzzle.Complete();
        }
    }
}
