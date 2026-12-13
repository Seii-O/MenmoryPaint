using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MemoryPaint
{
    [Serializable]
    public sealed class PassageDestination
    {
        public RectTransform seam;
        public GameObject view;
    }

    public sealed class PassagePlacementTarget : PlacementTarget
    {
        public SpatialPassage passage;
        public RectTransform installedArt;
        [Tooltip("场景美术下的接缝会随美术一起移动和缩放。")]
        public RectTransform artworkEntry;
        public RectTransform artworkExit;
        [Min(0)] public int artworkDestinationIndex;
        public RectTransform entrySeam;
        public Vector2 entryOffset = new Vector2(-115f, 0f);
        public Vector2 exitOffset = new Vector2(115f, 0f);
        public float entryAngle;
        public float exitAngle;
        public bool allowReverse = true;
        public PassageDestination[] destinations;
        [Min(1f)] public float exitPositionTolerance = 26f;
        [Min(1f)] public float exitAngleTolerance = 12f;
        [TextArea] public string approachHint = "把其中一端接到脚边的入口";
        [TextArea] public string connectedHint = "入口已接通，按 E 落位，再点连廊进去查看";
        public UnityEvent onSeamsConnected = new UnityEvent();

        private RectTransform Entrance => artworkEntry != null ? artworkEntry : entrySeam;

        private void Awake()
        {
            if (sceneArtwork != null) sceneArtwork.enabled = false;
        }

        public override bool Check(PageDefinition page, RectTransform placed, TimeState currentTime) =>
            IsAvailable && Accepts(page)
            && (!requireTimeState || currentTime == requiredTime) && FindEntry(placed, out _);

        public override string PlacementFeedback(RectTransform placed) =>
            FindEntry(placed, out _) ? connectedHint : approachHint;

        public override void Succeed(RectTransform placed)
        {
            if (!FindEntry(placed, out bool reverse)) return;
            GetEndpoint(reverse, out Vector2 near, out float nearAngle);
            GetEndpoint(!reverse, out Vector2 far, out float farAngle);
            float snappedAngle = Entrance.eulerAngles.z - nearAngle - (reverse ? 180f : 0f);
            var snappedRotation = Quaternion.Euler(0f, 0f, snappedAngle);
            Vector3 snappedEnd = Entrance.position + snappedRotation * Vector3.Scale(far - near, placed.lossyScale);

            if (installedArt != null)
            {
                if (sceneArtwork != null)
                {
                    MatchArtworkSize(installedArt, sceneArtwork.rectTransform);
                    if (installedArt.TryGetComponent(out Image installedImage))
                    {
                        installedImage.sprite = sceneArtwork.sprite;
                        installedImage.preserveAspect = sceneArtwork.preserveAspect;
                        installedImage.color = sceneArtwork.color;
                    }
                }
                Vector3 nearOffset = snappedRotation * Vector3.Scale(near, placed.lossyScale);
                installedArt.SetPositionAndRotation(Entrance.position - nearOffset, snappedRotation);
            }

            for (int i = 0; i < destinations.Length; i++)
            {
                var exit = destinations[i];
                var seam = i == artworkDestinationIndex && artworkExit != null ? artworkExit : exit.seam;
                if (!Fits(seam, snappedEnd, snappedAngle + farAngle + (reverse ? 180f : 0f),
                    exitPositionTolerance, exitAngleTolerance)) continue;
                passage.Connect(exit.view, installedArt != null ? installedArt.gameObject : null);
                onSeamsConnected.Invoke();
                return;
            }
            passage.Connect(null, installedArt != null ? installedArt.gameObject : null);
        }

        private bool FindEntry(RectTransform placed, out bool reverse)
        {
            reverse = false;
            float angle = placed.eulerAngles.z;
            GetEndpoint(false, out Vector2 start, out float startAngle);
            if (Fits(Entrance, placed.TransformPoint(start), angle + startAngle,
                positionTolerance, angleTolerance)) return true;
            if (!allowReverse) return false;
            GetEndpoint(true, out Vector2 end, out float endAngle);
            reverse = Fits(Entrance, placed.TransformPoint(end), angle + endAngle + 180f, positionTolerance, angleTolerance);
            return reverse;
        }

        private void GetEndpoint(bool exit, out Vector2 offset, out float angle)
        {
            var marker = exit ? artworkExit : artworkEntry;
            if (sceneArtwork != null && marker != null)
            {
                offset = Anchor.InverseTransformPoint(marker.position);
                angle = Mathf.DeltaAngle(Anchor.eulerAngles.z, marker.eulerAngles.z);
                return;
            }
            offset = exit ? exitOffset : entryOffset;
            angle = exit ? exitAngle : entryAngle;
        }

        private static bool Fits(RectTransform seam, Vector3 position, float angle, float distance, float degrees)
        {
            if (seam == null) return false;
            Vector3 local = seam.parent.InverseTransformVector(position - seam.position);
            return ((Vector2)local).sqrMagnitude <= distance * distance
                && Mathf.Abs(Mathf.DeltaAngle(angle, seam.eulerAngles.z)) <= degrees;
        }
    }
}
