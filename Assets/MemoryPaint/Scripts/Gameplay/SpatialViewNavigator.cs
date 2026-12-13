using System;
using UnityEngine;
using UnityEngine.Events;

namespace MemoryPaint
{
    public sealed class SpatialViewNavigator : MonoBehaviour
    {
        public GameModeController gameMode;
        public GameObject initialView;
        public GameObject[] views;
        public UnityEvent onViewChanged = new UnityEvent();
        public GameObject CurrentView { get; private set; }
        public event Action ViewChanged;

        private void Start() => Enter(initialView);

        public void Enter(GameObject view)
        {
            if (view == null || !gameMode.IsMode(GameMode.Explore) || Array.IndexOf(views, view) < 0)
                return;
            foreach (var item in views)
                if (item != null) item.SetActive(item == view);
            CurrentView = view;
            onViewChanged.Invoke();
            ViewChanged?.Invoke();
        }
    }
}
