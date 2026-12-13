using UnityEngine;

namespace MemoryPaint
{
    public sealed class PhotoCompareTrigger : MonoBehaviour
    {
        public GameModeController gameMode;
        public PagePlacementController placement;
        public PageDefinition photo;
        public PlacementTarget target;
        public bool unlocked;
        public GameObject requiredView;
        [SerializeField] private KeyCode compareKey = KeyCode.R;

        private void Update()
        {
            if (unlocked && Input.GetKeyDown(compareKey) && gameMode.IsMode(GameMode.Explore)) Begin();
        }

        public void Begin()
        {
            if (unlocked && gameMode.IsMode(GameMode.Explore) && target != null && target.IsAvailable
                && (requiredView == null || requiredView.activeInHierarchy))
                placement.Begin(photo, target);
        }
    }
}
