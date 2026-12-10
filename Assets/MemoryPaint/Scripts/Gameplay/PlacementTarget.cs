using UnityEngine;

namespace MemoryPaint
{
    public sealed class PlacementTarget : MonoBehaviour
    {
        public string requiredPageId;
        public RectTransform targetAnchor;
        [Min(0.1f)] public float positionTolerance = 14f;
        [Min(0.1f)] public float angleTolerance = 3f;
        [Range(-180f, 180f)] public float startingAngleOffset = 24f;
        public bool requireTimeState;
        public TimeState requiredTime = TimeState.Present;
        public PuzzleState puzzleState;

        public bool Check(PageDefinition page, RectTransform placed, TimeState currentTime)
        {
            if (page == null || targetAnchor == null || page.pageId != requiredPageId) return false;
            if (requireTimeState && currentTime != requiredTime) return false;
            Measure(placed, out float distance, out float signedAngle);
            return distance <= positionTolerance && Mathf.Abs(signedAngle) <= angleTolerance;
        }

        public void Measure(RectTransform placed, out float distance, out float signedAngle)
        {
            var parent = targetAnchor.parent;
            Vector3 difference = placed.position - targetAnchor.position;
            if (parent != null) difference = parent.InverseTransformVector(difference);
            distance = ((Vector2)difference).magnitude;
            signedAngle = Mathf.DeltaAngle(placed.eulerAngles.z, targetAnchor.eulerAngles.z);
        }

        public void Succeed() => puzzleState?.Complete();
    }
}
