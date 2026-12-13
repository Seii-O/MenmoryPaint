using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MemoryPaint
{
    public class PlacementTarget : MonoBehaviour
    {
        public string requiredPageId;
        [Tooltip("未配置 Scene Artwork 的旧目标使用此锚点。")]
        public RectTransform targetAnchor;
        [Min(0.1f)] public float positionTolerance = 14f;
        [Min(0.1f)] public float angleTolerance = 3f;
        [Range(-180f, 180f)] public float startingAngleOffset = 24f;
        public bool requireTimeState;
        public TimeState requiredTime = TimeState.Present;
        public PuzzleState puzzleState;
        public GameObject requiredView;
        [TextArea] public string inactiveViewHint;
        public LayoutSwitchController requiredLayout;
        public bool requireLayoutA;
        public bool reusable;
        [Header("场景美术")]
        [Tooltip("在场景中编辑此 Image 的 Source Image 和 Rect Transform。它决定这一处拓片的图片、目标位置、旋转和尺寸。")]
        public Image sceneArtwork;
        [Tooltip("可为当前目标指定透明描边。留空时使用通用角标。")]
        public Sprite alignmentSprite;
        [Header("兼容旧关卡")]
        public Sprite previewSprite;
        [Tooltip("以画布单位设置该目标的摆放尺寸。零值沿用场景中的默认尺寸。")]
        public Vector2 placementSize;
        public GameObject previewVisual;
        public RectTransform secondaryAnchor;
        public Vector2 secondaryOffset;
        [Min(0.1f)] public float secondaryTolerance = 16f;
        public UnityEvent onPlaced = new UnityEvent();

        public RectTransform Anchor => sceneArtwork != null ? sceneArtwork.rectTransform : targetAnchor;

        internal static void MatchArtworkSize(RectTransform destination, RectTransform source)
        {
            destination.pivot = source.pivot;
            destination.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, source.rect.width);
            destination.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, source.rect.height);
            Vector3 worldScale = source.lossyScale;
            Vector3 parentScale = destination.parent.lossyScale;
            destination.localScale = new Vector3(
                worldScale.x / parentScale.x, worldScale.y / parentScale.y, worldScale.z / parentScale.z);
        }

        public bool IsInRequiredView => requiredView == null || requiredView.activeInHierarchy;
        public bool IsInRequiredLayout => requiredLayout == null || requiredLayout.IsA == requireLayoutA;
        public bool IsCompleted => !reusable && puzzleState != null && puzzleState.IsCompleted;
        public bool IsAvailable => isActiveAndEnabled && IsInRequiredView && IsInRequiredLayout && !IsCompleted;

        public bool Accepts(PageDefinition page) =>
            page != null && page.pageId == requiredPageId && page.IsFromScene(gameObject.scene.name);

        public virtual string PlacementFeedback(RectTransform placed) => null;

        public virtual bool Check(PageDefinition page, RectTransform placed, TimeState currentTime)
        {
            if (!IsAvailable || !Accepts(page) || Anchor == null) return false;
            if (requireTimeState && currentTime != requiredTime) return false;
            Measure(placed, out float distance, out float signedAngle);
            return distance <= positionTolerance && Mathf.Abs(signedAngle) <= angleTolerance && SecondaryAligned(placed);
        }

        public bool SecondaryAligned(RectTransform placed)
        {
            if (secondaryAnchor == null) return true;
            var difference = placed.TransformPoint(secondaryOffset) - secondaryAnchor.position;
            var parent = secondaryAnchor.parent;
            if (parent != null) difference = parent.InverseTransformVector(difference);
            return ((Vector2)difference).sqrMagnitude <= secondaryTolerance * secondaryTolerance;
        }

        public void Measure(RectTransform placed, out float distance, out float signedAngle)
        {
            var anchor = Anchor;
            var parent = targetAnchor != null ? targetAnchor.parent : anchor.parent;
            Vector3 difference = placed.position - anchor.position;
            if (parent != null) difference = parent.InverseTransformVector(difference);
            distance = ((Vector2)difference).magnitude;
            signedAngle = Mathf.DeltaAngle(placed.eulerAngles.z, anchor.eulerAngles.z);
        }

        public virtual void Succeed(RectTransform placed)
        {
            puzzleState?.Complete();
            onPlaced.Invoke();
        }
    }
}
