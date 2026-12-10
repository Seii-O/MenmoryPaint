using System;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryPaint
{
    public sealed class LayoutSwitchController : MonoBehaviour
    {
        [SerializeField] private GameObject layoutA;
        [SerializeField] private GameObject layoutB;
        [SerializeField] private GameModeController gameMode;
        [SerializeField] private Text label;
        [SerializeField] private bool isA = true;
        [SerializeField] private KeyCode toggleKey = KeyCode.F;
        [SerializeField] private string layoutALabel = "布局 A";
        [SerializeField] private string layoutBLabel = "布局 B";
        public bool IsA => isA;
        public event Action<bool> LayoutChanged;

        public void Configure(GameObject a, GameObject b, GameModeController mode, Text stateLabel)
        { layoutA = a; layoutB = b; gameMode = mode; label = stateLabel; Apply(); }

        private void Start() => Apply();
        private void Update() { if (Input.GetKeyDown(toggleKey) && gameMode.IsMode(GameMode.Explore)) Toggle(); }
        public void Toggle() { isA = !isA; Apply(); LayoutChanged?.Invoke(isA); }
        private void Apply() { layoutA?.SetActive(isA); layoutB?.SetActive(!isA); if (label != null) label.text = isA ? layoutALabel : layoutBLabel; }
    }
}
