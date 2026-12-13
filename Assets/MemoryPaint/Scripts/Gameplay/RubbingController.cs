using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MemoryPaint
{
    public sealed class RubbingController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Image progressFill;
        [SerializeField] private Text title;
        [SerializeField] private GameModeController gameMode;
        [SerializeField] private PageInventory inventory;
        [SerializeField] private KeyCode closeKey = KeyCode.Escape;
        [SerializeField] private Image[] tracePoints;
        [SerializeField] private Text feedback;
        [SerializeField] private Image rubbingPreview;
        [SerializeField] private AudioClip traceAcceptedSound;
        [SerializeField] private AudioClip traceRetrySound;
        [SerializeField, Range(0f, 1f)] private float traceFeedbackVolume = .42f;
        [SerializeField] private Sprite releasePointSprite;
        [SerializeField] private Sprite restingPointSprite;
        [SerializeField] private Color pendingColor = new Color(.32f, .26f, .22f);
        [SerializeField] private Color nextColor = new Color(.98f, .72f, .35f);
        [SerializeField] private Color releaseColor = new Color(.53f, .91f, .66f);
        [SerializeField] private Color completedColor = new Color(.36f, .62f, .48f);
        [SerializeField, TextArea] private string titleFormat = "拓印：{0}";
        [SerializeField, TextArea] private string nextHint = "痕迹 {0}/{1}：按住亮点，变绿时松开";
        [SerializeField, TextArea] private string holdingHint = "保持按住，等待亮点变绿";
        [SerializeField, TextArea] private string releaseHint = "现在松开！";
        [SerializeField, TextArea] private string retryHint = "时机不对或移出了亮点，请重试当前点";
        [SerializeField, TextArea] private string invalidRouteHint = "拓印路线未配置，按 {0} 返回";

        private RubbingTarget target;
        private int pointIndex;
        private bool holding;
        private bool routeValid;
        private float holdStart;
        private Camera pointerCamera;
        private Image ActivePoint => tracePoints[target.traceOrder[pointIndex]];

        public event Action<PageDefinition> Completed;

        public void Configure(GameObject root, Image fill, Text label, GameModeController mode,
            PageInventory pageInventory, Image[] points, Text feedbackText)
        {
            panel = root;
            progressFill = fill;
            title = label;
            gameMode = mode;
            inventory = pageInventory;
            tracePoints = points;
            feedback = feedbackText;
            panel.SetActive(false);
        }

        public void Begin(RubbingTarget value)
        {
            if (value == null || value.rewardPage == null || value.gameObject.scene != gameObject.scene
                || !value.rewardPage.IsFromScene(gameObject.scene.name) || inventory.Has(value.rewardPage)
                || !gameMode.IsMode(GameMode.Explore)) return;

            target = value;
            pointIndex = 0;
            holding = false;
            routeValid = HasValidRoute();
            panel.SetActive(true);
            if (rubbingPreview != null)
            {
                rubbingPreview.sprite = value.sceneArtwork != null
                    ? value.sceneArtwork.sprite
                    : value.rewardPage.placementSprite ?? value.rewardPage.thumbnail;
                rubbingPreview.enabled = rubbingPreview.sprite != null;
            }
            gameMode.SetMode(GameMode.Rubbing);
            title.text = string.Format(titleFormat, value.rewardPage.displayName);
            foreach (var point in tracePoints)
            {
                if (point == null) continue;
                point.gameObject.SetActive(false);
                point.color = pendingColor;
            }
            SetFill(0f);
            if (!routeValid)
            {
                feedback.text = string.Format(invalidRouteHint, closeKey == KeyCode.Escape ? "ESC" : closeKey.ToString());
                return;
            }
            foreach (int index in target.traceOrder) tracePoints[index].gameObject.SetActive(true);
            ShowNextPoint();
        }

        private bool HasValidRoute()
        {
            if (target.traceOrder.Length == 0 || target.holdDuration <= 0f || target.releaseWindow <= 0f)
                return false;
            var seen = new HashSet<int>();
            foreach (int index in target.traceOrder)
            {
                if (index < 0 || index >= tracePoints.Length || tracePoints[index] == null || !seen.Add(index))
                    return false;
            }
            return true;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (target == null || !routeValid || e.button != PointerEventData.InputButton.Left) return;
            pointerCamera = e.pressEventCamera;
            if (!IsOverPoint(e.position)) return;
            if (ActivePoint.TryGetComponent(out InteractionSound sound)) sound.Play();
            holding = true;
            holdStart = Time.unscaledTime;
            feedback.text = holdingHint;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!holding || !gameMode.IsMode(GameMode.Rubbing) || e.button != PointerEventData.InputButton.Left) return;
            holding = false;
            float elapsed = Time.unscaledTime - holdStart;
            if (!IsOverPoint(e.position) || elapsed < target.holdDuration
                || elapsed > target.holdDuration + target.releaseWindow)
            {
                RetryPoint();
                return;
            }
            ActivePoint.color = completedColor;
            pointIndex++;
            if (pointIndex < target.traceOrder.Length)
            {
                SceneAudio.PlayEffect(traceAcceptedSound, traceFeedbackVolume);
                ShowNextPoint();
                return;
            }
            var page = target.rewardPage;
            Close();
            inventory.Acquire(page);
            Completed?.Invoke(page);
        }

        private void Update()
        {
            if (target == null) return;
            if (!gameMode.IsMode(GameMode.Rubbing))
            {
                if (holding) RetryPoint();
                return;
            }
            if (gameMode.ChangedFrame == Time.frameCount) return;
            if (Input.GetKeyDown(closeKey))
            {
                Close();
                return;
            }
            if (!holding) return;

            float elapsed = Time.unscaledTime - holdStart;
            if (!IsOverPoint(Input.mousePosition) || elapsed > target.holdDuration + target.releaseWindow)
            {
                RetryPoint();
                return;
            }
            bool canRelease = elapsed >= target.holdDuration;
            ActivePoint.color = canRelease ? releaseColor : nextColor;
            var stateSprite = canRelease && releasePointSprite != null ? releasePointSprite : restingPointSprite;
            if (stateSprite != null) ActivePoint.sprite = stateSprite;
            feedback.text = canRelease ? releaseHint : holdingHint;
            SetFill(canRelease ? 1f - (elapsed - target.holdDuration) / target.releaseWindow
                               : elapsed / target.holdDuration);
        }

        private bool IsOverPoint(Vector2 position) =>
            RectTransformUtility.RectangleContainsScreenPoint(ActivePoint.rectTransform, position, pointerCamera);

        private void ShowNextPoint()
        {
            ActivePoint.color = nextColor;
            if (restingPointSprite != null) ActivePoint.sprite = restingPointSprite;
            SetFill(0f);
            feedback.text = string.Format(nextHint, pointIndex + 1, target.traceOrder.Length);
        }

        private void RetryPoint()
        {
            holding = false;
            SceneAudio.PlayEffect(traceRetrySound, traceFeedbackVolume);
            ActivePoint.color = nextColor;
            if (restingPointSprite != null) ActivePoint.sprite = restingPointSprite;
            feedback.text = retryHint;
            SetFill(0f);
        }

        private void SetFill(float ratio)
        {
            var rect = progressFill.rectTransform;
            rect.anchorMax = new Vector2(Mathf.Lerp(rect.anchorMin.x, 1f, Mathf.Clamp01(ratio)), rect.anchorMax.y);
        }

        public void Close()
        {
            holding = false;
            target = null;
            panel.SetActive(false);
            gameMode.SetMode(GameMode.Explore);
        }
    }
}
