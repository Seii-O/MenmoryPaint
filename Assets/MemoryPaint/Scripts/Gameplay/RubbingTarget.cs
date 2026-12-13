using UnityEngine;
using UnityEngine.UI;

namespace MemoryPaint
{
    public sealed class RubbingTarget : MonoBehaviour
    {
        public PageDefinition rewardPage;
        [Tooltip("可指定与摆放时使用的同一张场景美术。")]
        public Image sceneArtwork;
        [Tooltip("按顺序填写拓印面板中的点位编号，从 0 开始。")]
        public int[] traceOrder = { 0, 1, 2, 3, 4 };
        [Min(.1f)] public float holdDuration = .75f;
        [Min(.1f)] public float releaseWindow = .4f;
        public TimeState requiredTime = TimeState.Past;
        public RubbingController controller;
        public TimeStateController timeController;
        public LayoutSwitchController requiredLayout;
        public bool requireLayoutA;
        public PuzzleState requiredPuzzle;

        public void Begin()
        {
            if (timeController != null && timeController.CurrentState != requiredTime) return;
            if (requiredLayout != null && requiredLayout.IsA != requireLayoutA) return;
            if (requiredPuzzle != null && !requiredPuzzle.IsCompleted) return;
            controller?.Begin(this);
        }
    }
}
