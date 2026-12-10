using UnityEngine;

namespace MemoryPaint
{
    public sealed class RubbingTarget : MonoBehaviour
    {
        public PageDefinition rewardPage;
        [Tooltip("按顺序填写拓印面板中的点位编号，从 0 开始。")]
        public int[] traceOrder = { 0, 1, 2, 3, 4 };
        [Min(.1f)] public float holdDuration = .75f;
        [Min(.1f)] public float releaseWindow = .4f;
        public TimeState requiredTime = TimeState.Past;
        public RubbingController controller;
        public TimeStateController timeController;

        public void Begin()
        {
            if (timeController != null && timeController.CurrentState != requiredTime) return;
            controller?.Begin(this);
        }
    }
}
