using System;
using UnityEngine;

namespace MemoryPaint
{
    public enum GameMode { Explore, Rubbing, Book, Placement, Memory, Photo, Modal, Paused }

    public sealed class GameModeController : MonoBehaviour
    {
        [SerializeField] private GameMode currentMode = GameMode.Explore;
        public GameMode CurrentMode => currentMode;
        public int ChangedFrame { get; private set; } = -1;
        public event Action<GameMode> ModeChanged;

        public bool IsMode(GameMode mode) => currentMode == mode;

        public void SetMode(GameMode mode)
        {
            if (currentMode == mode) return;
            currentMode = mode;
            ChangedFrame = Time.frameCount;
            ModeChanged?.Invoke(currentMode);
        }
    }
}
