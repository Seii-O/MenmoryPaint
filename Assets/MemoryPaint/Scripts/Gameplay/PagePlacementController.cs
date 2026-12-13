using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MemoryPaint
{
    public sealed class PagePlacementController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private RectTransform placedItem;
        [Tooltip("共用的操作界面。每处拓片的图片和尺寸在对应 Placement Target 的 Scene Artwork 上编辑。")]
        [SerializeField] private Image placedImage;
        [SerializeField] private GameObject targetGuide;
        [SerializeField] private GameModeController gameMode;
        [SerializeField] private TimeStateController timeController;
        [SerializeField] private Text feedback;
        [SerializeField] private AudioClip rejectedSound;
        [SerializeField, Range(0f, 1f)] private float rejectedSoundVolume = .48f;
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
        [SerializeField, TextArea] private string cancelHint = "{0} 取消摆放";
        [SerializeField, TextArea] private string passageControlsHint = "WASD 平移 · 左键拖动旋转 · Shift 微调";
        [SerializeField] private Graphic positionIndicator;
        [SerializeField] private Graphic directionIndicator;
        [SerializeField] private Color positionReadyColor = new Color(.35f,.85f,.63f,.38f);
        [SerializeField] private Color directionReadyColor = new Color(.7f,1f,.8f);
        [SerializeField] private Color directionPendingColor = new Color(.74f,.55f,.35f,.48f);
        private bool previewCaptured;
        private Vector2 initialPosition;
        private Vector2 initialPlacementSize;
        private Vector2 initialGuideSize;
        private Vector2 initialPlacementPivot;
        private Vector2 initialGuidePivot;
        private Vector3 initialPlacementScale;
        private Vector3 initialGuideScale;
        private bool initialPlacementAspect;
        private bool initialGuideAspect;
        private Image guideImage;
        private Sprite initialGuideSprite;
        private Sprite initialSprite;
        private Color initialTint;
        private PageDefinition page;
        private PlacementTarget target;
        private bool active;
        private int placementStartFrame;
        private float lastAngle;
        private bool rejected;
        private Color initialPositionIndicatorColor;
        private string previousFeedback;
        private float Precision => Input.GetKey(precisionKey) ? precisionMultiplier : 1f;

        public bool IsActive => active;
        public TimeStateController TimeController => timeController;
        public bool IsTimeAllowed(PlacementTarget candidate) =>
            !candidate.requireTimeState || timeController.CurrentState == candidate.requiredTime;
        public event Action<PageDefinition> PlacementSucceeded;

        private void OnEnable()
        {
            if (active || !(placedImage is PlacementPreviewImage)) return;
            placedItem.gameObject.SetActive(false);
            targetGuide.SetActive(false);
        }

        public void Configure(RectTransform item, Image image, GameObject guide, GameModeController mode, TimeStateController time, Text feedbackText)
        { placedItem = item; placedImage = image; targetGuide = guide; gameMode = mode; timeController = time; feedback = feedbackText; placedItem.gameObject.SetActive(false); targetGuide.SetActive(false); }

        public void Begin(PageDefinition selectedPage, PlacementTarget placementTarget)
        {
            if (active || placementTarget == null || placementTarget.gameObject.scene != gameObject.scene
                || !placementTarget.Accepts(selectedPage) || !placementTarget.IsAvailable || placementTarget.Anchor == null) return;
            if (!IsTimeAllowed(placementTarget))
            {
                feedback.text = wrongTimeHint;
                return;
            }
            page = selectedPage; target = placementTarget; active = true;
            placementStartFrame = Time.frameCount;
            var guideRect = (RectTransform)targetGuide.transform;
            if (!previewCaptured)
            {
                initialPosition = placedItem.anchoredPosition;
                initialPlacementSize = placedItem.sizeDelta;
                initialGuideSize = guideRect.sizeDelta;
                initialPlacementPivot = placedItem.pivot;
                initialGuidePivot = guideRect.pivot;
                initialPlacementScale = placedItem.localScale;
                initialGuideScale = guideRect.localScale;
                guideImage = targetGuide.GetComponent<Image>();
                initialGuideSprite = guideImage != null ? guideImage.sprite : null;
                initialGuideAspect = guideImage != null && guideImage.preserveAspect;
                initialSprite = placedImage is PlacementPreviewImage ? null : placedImage.sprite;
                initialPlacementAspect = placedImage.preserveAspect;
                initialTint = placedImage.color;
                if (positionIndicator != null) initialPositionIndicatorColor = positionIndicator.color;
                previewCaptured = true;
            }
            previousFeedback = feedback.text;
            ApplyTargetArtwork(guideRect);
            placedItem.anchoredPosition = initialPosition;
            var anchor = target.Anchor;
            placedItem.rotation = anchor.rotation * Quaternion.Euler(0, 0, target.startingAngleOffset);
            placedImage.color = placedImage.sprite != null
                ? initialTint
                : initialTint * new Color(page.fallbackColor.r, page.fallbackColor.g, page.fallbackColor.b, 1f);
            placedItem.gameObject.SetActive(true);
            if (target.previewVisual != null) target.previewVisual.SetActive(true);
            targetGuide.SetActive(true);
            guideRect.SetPositionAndRotation(anchor.position, anchor.rotation);
            gameMode.SetMode(GameMode.Placement);
            rejected = false;
            ShowAlignment();
        }

        private void ApplyTargetArtwork(RectTransform guideRect)
        {
            var artwork = target.sceneArtwork;
            if (artwork != null)
            {
                PlacementTarget.MatchArtworkSize(placedItem, artwork.rectTransform);
                PlacementTarget.MatchArtworkSize(guideRect, artwork.rectTransform);
                placedImage.sprite = artwork.sprite;
                placedImage.preserveAspect = artwork.preserveAspect;
                if (guideImage != null)
                {
                    var outline = target.alignmentSprite;
                    bool hasOutline = outline != null && outline != artwork.sprite;
                    guideImage.sprite = hasOutline ? outline : initialGuideSprite;
                    guideImage.preserveAspect = hasOutline && artwork.preserveAspect;
                }
                return;
            }

            bool customSize = target.placementSize.x > 0f && target.placementSize.y > 0f;
            placedItem.pivot = initialPlacementPivot;
            placedItem.localScale = initialPlacementScale;
            placedItem.sizeDelta = customSize ? target.placementSize : initialPlacementSize;
            guideRect.pivot = initialGuidePivot;
            guideRect.localScale = initialGuideScale;
            guideRect.sizeDelta = customSize ? target.placementSize : initialGuideSize;
            placedImage.sprite = target.previewSprite != null ? target.previewSprite
                : page.placementSprite != null ? page.placementSprite : page.thumbnail;
            if (placedImage.sprite == null) placedImage.sprite = initialSprite;
            placedImage.preserveAspect = initialPlacementAspect;
            if (guideImage != null)
            {
                guideImage.sprite = target.alignmentSprite != null ? target.alignmentSprite : initialGuideSprite;
                guideImage.preserveAspect = initialGuideAspect;
            }
        }

        private void Update()
        {
            if (!active || !gameMode.IsMode(GameMode.Placement) || gameMode.ChangedFrame == Time.frameCount) return;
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
            if (!active || !gameMode.IsMode(GameMode.Placement) || e.button != PointerEventData.InputButton.Left) return;
            lastAngle = PointerAngle(e.position);
        }
        public void OnDrag(PointerEventData e)
        {
            if (!active || !gameMode.IsMode(GameMode.Placement) || e.button != PointerEventData.InputButton.Left) return;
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
                SceneAudio.PlayEffect(rejectedSound, rejectedSoundVolume);
                rejected = true;
                ShowAlignment();
                return;
            }
            var completedPage = page;
            var completedTarget = target;
            End();
            completedTarget.Succeed(placedItem);
            PlacementSucceeded?.Invoke(completedPage);
        }

        private void ShowAlignment()
        {
            if (target.requireTimeState && timeController.CurrentState != target.requiredTime)
            {
                feedback.text = wrongTimeHint;
                return;
            }
            string custom = target.PlacementFeedback(placedItem);
            if (!string.IsNullOrEmpty(custom))
            {
                ShowPlacementHint(custom + "\n" + passageControlsHint);
                return;
            }
            target.Measure(placedItem, out float distance, out float angle);
            float angleError = Mathf.Abs(angle);
            bool positionReady = distance <= target.positionTolerance;
            bool angleReady = angleError <= target.angleTolerance;
            if (positionIndicator != null)
                positionIndicator.color = positionReady ? positionReadyColor : initialPositionIndicatorColor;
            if (directionIndicator != null)
                directionIndicator.color = positionReady && angleReady ? directionReadyColor : directionPendingColor;
            if (positionReady && angleReady)
            {
                ShowPlacementHint(target.SecondaryAligned(placedItem) ? readyHint : secondaryHint);
                return;
            }
            string reading = string.Format(alignmentHint, distance, target.positionTolerance,
                angleError, target.angleTolerance);
            ShowPlacementHint(rejected ? misalignedHint + "\n" + reading : reading);
        }

        private void ShowPlacementHint(string hint) =>
            feedback.text = hint + " · " + string.Format(cancelHint, cancelKey == KeyCode.Escape ? "ESC" : cancelKey.ToString());

        [SerializeField, TextArea] private string secondaryHint = "主轮廓已对齐，继续微调第二处标记";
        public void Cancel()
        {
            if (active) End();
        }
        private void End()
        {
            if (target.previewVisual != null) target.previewVisual.SetActive(false);
            feedback.text = previousFeedback;
            active = false;
            placedItem.gameObject.SetActive(false);
            if (placedImage is PlacementPreviewImage) placedImage.sprite = null;
            targetGuide.SetActive(false);
            gameMode.SetMode(GameMode.Explore);
        }
    }
}
