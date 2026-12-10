using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MemoryPaint
{
    public sealed class PagePlacementController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private RectTransform placedItem;
        [SerializeField] private Image placedImage;
        [SerializeField] private GameObject targetGuide;
        [SerializeField] private GameModeController gameMode;
        [SerializeField] private TimeStateController timeController;
        [SerializeField] private Text feedback;
        [SerializeField, Min(1f)] private float moveSpeed = 360f;
        [SerializeField, Min(0f)] private float rotationSensitivity = 1f;
        [SerializeField] private KeyCode precisionKey = KeyCode.LeftShift;
        [SerializeField, Range(.05f, 1f)] private float precisionMultiplier = .25f;
        [SerializeField] private KeyCode confirmKey = KeyCode.E;
        [SerializeField] private KeyCode cancelKey = KeyCode.Escape;
        [SerializeField, TextArea] private string alignmentHint = "位置偏差 {0:0} / {1:0}   旋转偏差 {2:0.0}° / {3:0.0}°\nWASD 平移 · 拖动旋转 · Shift 微调 · E 确认";
        [SerializeField, TextArea] private string readyHint = "位置与角度已对准，按 E 确认";
        [SerializeField, TextArea] private string misalignedHint = "位置或角度超出容差";
        [SerializeField, TextArea] private string wrongTimeHint = "先切换到现在，再进行对照";
        private bool previewCaptured;
        private Vector2 initialPosition;
        private Sprite initialSprite;
        private Color initialTint;
        private PageDefinition page;
        private PlacementTarget target;
        private bool active;
        private int placementStartFrame;
        private float lastAngle;
        private bool rejected;
        private float Precision => Input.GetKey(precisionKey) ? precisionMultiplier : 1f;

        public bool IsActive => active;
        public bool IsTimeAllowed(PlacementTarget candidate) =>
            !candidate.requireTimeState || timeController.CurrentState == candidate.requiredTime;
        public event Action<PageDefinition> PlacementSucceeded;

        public void Configure(RectTransform item, Image image, GameObject guide, GameModeController mode, TimeStateController time, Text feedbackText)
        { placedItem = item; placedImage = image; targetGuide = guide; gameMode = mode; timeController = time; feedback = feedbackText; placedItem.gameObject.SetActive(false); targetGuide.SetActive(false); }

        public void Begin(PageDefinition selectedPage, PlacementTarget placementTarget)
        {
            if (selectedPage == null || placementTarget == null || placementTarget.targetAnchor == null) return;
            if (!IsTimeAllowed(placementTarget))
            {
                feedback.text = wrongTimeHint;
                return;
            }
            page = selectedPage; target = placementTarget; active = true;
            placementStartFrame = Time.frameCount;
            if (!previewCaptured)
            {
                initialPosition = placedItem.anchoredPosition;
                initialSprite = placedImage.sprite;
                initialTint = placedImage.color;
                previewCaptured = true;
            }
            placedItem.anchoredPosition = initialPosition;
            placedItem.rotation = placementTarget.targetAnchor.rotation * Quaternion.Euler(0, 0, placementTarget.startingAngleOffset);
            placedImage.sprite = page.placementSprite != null ? page.placementSprite : page.thumbnail;
            if (placedImage.sprite == null) placedImage.sprite = initialSprite;
            placedImage.color = placedImage.sprite != null
                ? initialTint
                : initialTint * new Color(page.fallbackColor.r, page.fallbackColor.g, page.fallbackColor.b, 1f);
            placedItem.gameObject.SetActive(true);
            targetGuide.SetActive(true);
            targetGuide.transform.SetPositionAndRotation(placementTarget.targetAnchor.position, placementTarget.targetAnchor.rotation);
            gameMode.SetMode(GameMode.Placement);
            rejected = false;
            ShowAlignment();
        }

        private void Update()
        {
            if (!active) return;
            var direction = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (direction.sqrMagnitude > 0f)
            {
                placedItem.anchoredPosition += direction.normalized * moveSpeed * Precision * Time.unscaledDeltaTime;
                rejected = false;
                ShowAlignment();
            }
            if (Input.GetKeyDown(confirmKey) && placementStartFrame != Time.frameCount) Confirm();
            else if (Input.GetKeyDown(cancelKey)) Cancel();
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (!active || e.button != PointerEventData.InputButton.Left) return;
            lastAngle = PointerAngle(e.position);
        }
        public void OnDrag(PointerEventData e)
        {
            if (!active || e.button != PointerEventData.InputButton.Left) return;
            var angle = PointerAngle(e.position);
            placedItem.Rotate(0f, 0f, Mathf.DeltaAngle(lastAngle, angle) * rotationSensitivity * Precision);
            lastAngle = angle;
            rejected = false;
            ShowAlignment();
        }
        public void OnEndDrag(PointerEventData e) { }
        private float PointerAngle(Vector2 pointer)
        {
            Vector2 center = placedItem.position;
            return Mathf.Atan2(pointer.y - center.y, pointer.x - center.x) * Mathf.Rad2Deg;
        }

        public void Confirm()
        {
            if (!active) return;
            if (!target.Check(page, placedItem, timeController.CurrentState))
            {
                rejected = true;
                ShowAlignment();
                return;
            }
            var completedPage = page; target.Succeed(); End(); PlacementSucceeded?.Invoke(completedPage);
        }

        private void ShowAlignment()
        {
            if (target.requireTimeState && timeController.CurrentState != target.requiredTime)
            {
                feedback.text = wrongTimeHint;
                return;
            }
            target.Measure(placedItem, out float distance, out float angle);
            float angleError = Mathf.Abs(angle);
            if (distance <= target.positionTolerance && angleError <= target.angleTolerance)
            {
                feedback.text = readyHint;
                return;
            }
            string reading = string.Format(alignmentHint, distance, target.positionTolerance,
                angleError, target.angleTolerance);
            feedback.text = rejected ? misalignedHint + "\n" + reading : reading;
        }

        public void Cancel() => End();
        private void End()
        {
            active = false; placedItem.gameObject.SetActive(false); targetGuide.SetActive(false); gameMode.SetMode(GameMode.Explore);
        }
    }
}
