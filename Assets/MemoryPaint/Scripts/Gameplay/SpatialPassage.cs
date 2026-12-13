using System.Collections.Generic;
using UnityEngine;

namespace MemoryPaint
{
    public sealed class SpatialPassage : MonoBehaviour
    {
        public SpatialViewNavigator navigator;
        public TimeStateController timeState;
        public TimeState passageTime = TimeState.Present;
        public GameObject origin;
        public GameObject inside;
        public GameObject blockedView;
        public GameObject entranceHotspot;
        public GameObject clearExitVisual;
        public GameObject blockedExitVisual;
        public bool allowUnconnected = true;
        [Tooltip("同一入口可以保留多张已落位的拓片。")]
        public bool keepMultipleInstallations;
        [Tooltip("多张拓片都已接通时，公共入口优先通向此视角。")]
        public GameObject preferredExit;
        private readonly List<(GameObject Art, GameObject Exit)> installations = new();
        private GameObject connectedExit;

        private void OnEnable()
        {
            timeState.StateChanged += OnTimeChanged;
            navigator.ViewChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            timeState.StateChanged -= OnTimeChanged;
            navigator.ViewChanged -= Refresh;
        }

        public void Connect(GameObject destination, GameObject art = null)
        {
            if (!keepMultipleInstallations) ClearInstallations();
            int previous = installations.FindIndex(item => item.Art == art);
            if (previous >= 0) installations.RemoveAt(previous);
            installations.Add((art, destination));
            Refresh();
        }

        public void Recover()
        {
            if (!navigator.gameMode.IsMode(GameMode.Explore)) return;
            ClearInstallations();
            Refresh();
        }

        public void Enter()
        {
            if (installations.Count > 0 && timeState.CurrentState == passageTime) navigator.Enter(inside);
        }

        public void Leave() => navigator.Enter(origin);
        public void WalkToEnd() => navigator.Enter(connectedExit != null ? connectedExit : blockedView);

        private void OnTimeChanged(TimeState state)
        {
            if (state != passageTime && navigator.CurrentView == inside) navigator.Enter(origin);
            Refresh();
        }

        private void Refresh()
        {
            connectedExit = null;
            bool anyVisible = false;
            foreach (var item in installations)
            {
                if (item.Exit != null && (preferredExit == null || connectedExit != preferredExit))
                    connectedExit = item.Exit;
                bool visible = (allowUnconnected || item.Exit != null) && timeState.CurrentState == passageTime;
                if (item.Art != null) item.Art.SetActive(visible);
                anyVisible |= visible;
            }
            entranceHotspot.SetActive(anyVisible);
            if (clearExitVisual != null) clearExitVisual.SetActive(connectedExit != null);
            if (blockedExitVisual != null) blockedExitVisual.SetActive(connectedExit == null);
        }

        private void ClearInstallations()
        {
            foreach (var item in installations)
                if (item.Art != null) item.Art.SetActive(false);
            installations.Clear();
        }
    }
}
