using UnityEngine;
using UnityEngine.UI;

namespace MemoryPaint
{
    public sealed class SceneStep : MonoBehaviour
    {
        public PageInventory inventory;
        public PageDefinition[] requiredPages = new PageDefinition[0];
        public Selectable unlockControl;
        public PhotoCompareTrigger unlockPhoto;
        public Text objective;
        [TextArea] public string objectiveText;
        public Text feedback;
        [TextArea] public string feedbackText;
        public string[] clueIds = new string[0];
        public string areaId;
        public string completionId;

        private bool HasRequiredPages()
        {
            foreach (var page in requiredPages)
                if (!inventory.Has(page)) return false;
            return true;
        }

        private void Start()
        {
            if (requiredPages.Length > 0 && unlockControl != null)
                unlockControl.interactable = HasRequiredPages();
        }

        public void Apply()
        {
            if (!HasRequiredPages()) return;
            if (unlockControl != null) unlockControl.interactable = true;
            if (unlockPhoto != null) unlockPhoto.unlocked = true;
            if (objective != null && !string.IsNullOrEmpty(objectiveText)) objective.text = objectiveText;
            if (feedback != null && !string.IsNullOrEmpty(feedbackText)) feedback.text = feedbackText;
            var progress = GameProgressManager.Instance;
            foreach (var clue in clueIds) progress.DiscoverClue(clue);
            progress.UnlockArea(areaId);
            progress.CompletePuzzle(completionId);
        }
    }
}
