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
        [SerializeField] private Image layoutBadge;
        [SerializeField] private Sprite layoutABadge;
        [SerializeField] private Sprite layoutBBadge;
        [SerializeField] private bool isA = true;
        [SerializeField] private KeyCode toggleKey = KeyCode.F;
        [SerializeField] private string layoutALabel = "布局 A";
        [SerializeField] private string layoutBLabel = "布局 B";
        public GameObject[] layoutAObjects = new GameObject[0];
        public GameObject[] layoutBObjects = new GameObject[0];
        public bool IsA => isA;
        public KeyCode ToggleKey => toggleKey;
        public string LabelFor(bool useA) => useA ? layoutALabel : layoutBLabel;
        public event Action<bool> LayoutChanged;

        public void Configure(GameObject a, GameObject b, GameModeController mode, Text stateLabel)
        { layoutA = a; layoutB = b; gameMode = mode; label = stateLabel; Apply(); }

        private void Start() => Apply();
        private void Update() { if (Input.GetKeyDown(toggleKey) && gameMode.IsMode(GameMode.Explore)) Toggle(); }
        public void Toggle() => SetLayout(!isA);
        public void SetLayout(bool useA)
        {
            isA = useA;
            Apply();
            LayoutChanged?.Invoke(isA);
        }
        private void Apply()
        {
            layoutA?.SetActive(isA);
            layoutB?.SetActive(!isA);
            foreach (var item in layoutAObjects)
                if (item != null) item.SetActive(isA);
            foreach (var item in layoutBObjects)
                if (item != null) item.SetActive(!isA);
            if (label != null) label.text = LabelFor(isA);
            if (layoutBadge != null) layoutBadge.sprite = isA ? layoutABadge : layoutBBadge;
        }
    }
}
