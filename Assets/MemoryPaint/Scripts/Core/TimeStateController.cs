using System;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryPaint
{
    public enum TimeState { Present, Past }

    public sealed class TimeStateController : MonoBehaviour
    {
        [SerializeField] private TimeState currentState = TimeState.Present;
        [SerializeField] private GameModeController gameMode;
        [SerializeField] private Graphic sceneBackground;
        [SerializeField] private Text stateLabel;
        [SerializeField] private Color presentColor = Color.gray;
        [SerializeField] private Color pastColor = new Color(0.35f, 0.25f, 0.16f);

        [SerializeField] private KeyCode toggleKey = KeyCode.Q;
        [SerializeField] private string presentLabel = "现在";
        [SerializeField] private string pastLabel = "过去";
        [SerializeField] private GameObject[] presentObjects = new GameObject[0];
        [SerializeField] private GameObject[] pastObjects = new GameObject[0];

        public TimeState CurrentState => currentState;
        public KeyCode ToggleKey => toggleKey;
        public string LabelFor(TimeState state) => state == TimeState.Present ? presentLabel : pastLabel;
        public event Action<TimeState> StateChanged;

        public void Configure(GameModeController mode, Graphic background, Text label, Color present, Color past)
        {
            gameMode = mode; sceneBackground = background; stateLabel = label;
            presentColor = present; pastColor = past; Apply();
        }

        public void ShowPresent() => SetState(TimeState.Present);
        private void Start() => Apply();

        private void Update()
        {
            if (Input.GetKeyDown(toggleKey) && gameMode != null && gameMode.IsMode(GameMode.Explore)) Toggle();
        }

        public void Toggle() => SetState(currentState == TimeState.Present ? TimeState.Past : TimeState.Present);

        public void SetState(TimeState state)
        {
            if (currentState == state) { Apply(); return; }
            currentState = state; Apply(); StateChanged?.Invoke(currentState);
        }

        private void Apply()
        {
            if (sceneBackground != null) sceneBackground.color = currentState == TimeState.Present ? presentColor : pastColor;
            bool isPresent = currentState == TimeState.Present;
            if (stateLabel != null) stateLabel.text = LabelFor(currentState);
            foreach (var item in presentObjects)
                if (item != null) item.SetActive(isPresent);
            foreach (var item in pastObjects)
                if (item != null) item.SetActive(!isPresent);
        }
    }
}
