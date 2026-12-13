using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MemoryPaint
{
    public sealed class ClockDial : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private LayoutSwitchController layout;
        [SerializeField] private PuzzleState puzzle;
        [SerializeField] private PuzzleState requiredKey;
        [SerializeField] private TimeStateController timeController;
        [SerializeField] private GameModeController gameMode;
        [SerializeField] private RectTransform dialFace;
        [SerializeField] private RectTransform hourHand;
        [SerializeField] private RectTransform minuteHand;
        [SerializeField] private Text label;
        [SerializeField, Range(0, 23)] private int initialHour = 10;
        [SerializeField, Range(0, 59)] private int initialMinute = 8;
        [SerializeField, Range(0, 23)] private int targetHour = 17;
        [SerializeField, Range(0, 59)] private int targetMinute = 20;
        [SerializeField, Min(0f)] private float grabPadding = 12f;
        [SerializeField] private string lockedLabel = "需机械钥匙";
        [SerializeField] private string adjustLabel = "拖动时针与分针";
        [SerializeField] private string completedLabel = "钟面已校准";

        private RectTransform grabbedHand;
        private int pointerId;
        private float grabOffset;
        private bool moved;
        private bool initialized;
        private int hour;
        private int minute;

        private bool CanAdjust => puzzle != null && !puzzle.IsCompleted
            && (requiredKey == null || requiredKey.IsCompleted)
            && (layout == null || !layout.IsA)
            && (timeController == null || timeController.CurrentState == TimeState.Present)
            && (gameMode == null || gameMode.IsMode(GameMode.Explore));

        public void Configure(LayoutSwitchController layoutSwitch, PuzzleState state, PuzzleState key,
            TimeStateController timeline, GameModeController mode, RectTransform face,
            RectTransform shortHand, RectTransform longHand, Text status)
        {
            layout = layoutSwitch; puzzle = state; requiredKey = key; timeController = timeline;
            gameMode = mode; dialFace = face; hourHand = shortHand; minuteHand = longHand; label = status;
            Refresh();
        }

        private void OnEnable()
        {
            if (requiredKey != null) requiredKey.Completed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (requiredKey != null) requiredKey.Completed -= Refresh;
            grabbedHand = null;
        }

        private void Start() => Refresh();

        private void Refresh()
        {
            if (puzzle == null || hourHand == null || minuteHand == null) return;
            if (!initialized)
            {
                hour = initialHour % 12;
                minute = initialMinute;
                initialized = true;
            }
            if (puzzle.IsCompleted)
            {
                hour = targetHour % 12;
                minute = targetMinute;
            }
            DrawHands();
            if (label != null)
                label.text = puzzle.IsCompleted ? completedLabel
                    : requiredKey != null && !requiredKey.IsCompleted ? lockedLabel : adjustLabel;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || grabbedHand != null || !CanAdjust
                || !TryGetAngle(data, out float angle)) return;
            float hourDistance = HandDistance(hourHand, data);
            float minuteDistance = HandDistance(minuteHand, data);
            if (float.IsPositiveInfinity(Mathf.Min(hourDistance, minuteDistance))) return;
            grabbedHand = hourDistance < minuteDistance ? hourHand : minuteHand;
            pointerId = data.pointerId;
            grabOffset = Mathf.DeltaAngle(angle, -grabbedHand.localEulerAngles.z);
            moved = false;
            if (grabbedHand.TryGetComponent(out InteractionSound sound)) sound.Play();
        }

        public void OnDrag(PointerEventData data)
        {
            if (grabbedHand == null || pointerId != data.pointerId || !CanAdjust
                || !TryGetAngle(data, out float angle)) return;
            angle += grabOffset;
            if (grabbedHand == hourHand) hour = ClockStep(angle - minute * .5f, 12);
            else minute = ClockStep(angle, 60);
            moved = true;
            DrawHands();
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (grabbedHand == null || pointerId != data.pointerId || data.button != PointerEventData.InputButton.Left) return;
            grabbedHand = null;
            if (moved && CanAdjust && hour == targetHour % 12 && minute == targetMinute)
            {
                puzzle.Complete();
                Refresh();
            }
        }

        private static int ClockStep(float angle, int steps) =>
            Mathf.RoundToInt(Mathf.Repeat(angle, 360f) * steps / 360f) % steps;

        private void DrawHands()
        {
            hourHand.localRotation = Quaternion.Euler(0f, 0f, -(hour * 30f + minute * .5f));
            minuteHand.localRotation = Quaternion.Euler(0f, 0f, -(minute * 6f));
        }

        private bool TryGetAngle(PointerEventData data, out float angle)
        {
            angle = 0f;
            if (dialFace == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dialFace, data.position, data.pressEventCamera, out Vector2 point)) return false;
            point -= dialFace.rect.center;
            if (point.sqrMagnitude < 36f) return false;
            angle = Mathf.Atan2(point.x, point.y) * Mathf.Rad2Deg;
            return true;
        }

        private float HandDistance(RectTransform hand, PointerEventData data)
        {
            if (hand == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                hand, data.position, data.pressEventCamera, out Vector2 point)) return float.PositiveInfinity;
            Rect bounds = hand.rect;
            if (point.y < bounds.yMin || point.y > bounds.yMax + grabPadding
                || Mathf.Abs(point.x - bounds.center.x) > bounds.width * .5f + grabPadding) return float.PositiveInfinity;
            return Mathf.Abs(point.x - bounds.center.x) + Mathf.Max(0f, point.y - bounds.yMax);
        }
    }
}
