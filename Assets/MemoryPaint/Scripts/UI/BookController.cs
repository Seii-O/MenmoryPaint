using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryPaint
{
    [Serializable]
    public sealed class PageUseBinding
    {
        public PageDefinition page;
        public PlacementTarget target;
    }

    public sealed class BookController : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text detail;
        [SerializeField] private GameModeController gameMode;
        [SerializeField] private PageInventory inventory;
        [SerializeField] private PagePlacementController placement;
        [SerializeField] private List<PageUseBinding> bindings = new List<PageUseBinding>();
        [SerializeField] private BookPageSlot[] slots;
        [SerializeField, TextArea] private string initialHint = "选择一张已获得的册页";
        [SerializeField] private KeyCode bookKey = KeyCode.E;
        [SerializeField] private KeyCode closeKey = KeyCode.Escape;
        [SerializeField, TextArea] private string detailFormat = "{0}\n{1}\n\n用途：{2}\n\n{3}";
        [SerializeField, TextArea] private string noSelectionHint = "请先选择一张已获得的册页";
        [SerializeField, TextArea] private string noTargetHint = "这张册页在本关没有摆放点。可以选择其他册页。";
        [SerializeField, TextArea] private string wrongTimeHint = "先关闭画册，按 {0} 切到「{1}」。";
        [SerializeField, TextArea] private string wrongLayoutHint = "先关闭画册，按 {0} 切到「{1}」。";
        [SerializeField, TextArea] private string otherViewHint = "先关闭画册，前往「{0}」再使用这张册页。";
        [SerializeField, TextArea] private string completedHint = "这张册页在本关的摆放已完成。";
        [SerializeField, TextArea] private string useHint = "按 {0} 使用";
        private PageDefinition selected;
        [SerializeField] private bool rememberSelection = true;
        private int openedFrame = -1;

        public event Action Opened;

        public void Configure(GameObject root, BookPageSlot[] pageSlots, Text detailText, GameModeController mode, PageInventory inv, PagePlacementController placementController, IEnumerable<PageUseBinding> uses)
        {
            panel = root; slots = pageSlots; detail = detailText; gameMode = mode; inventory = inv; placement = placementController;
            bindings = new List<PageUseBinding>(uses);
            panel.SetActive(false);
        }

        private void Update()
        {
            if (gameMode.ChangedFrame == Time.frameCount) return;
            if (Input.GetKeyDown(closeKey) && gameMode.IsMode(GameMode.Book)) { Close(); return; }
            if (!Input.GetKeyDown(bookKey)) return;
            if (gameMode.IsMode(GameMode.Explore) && gameMode.ChangedFrame != Time.frameCount) Open();
            else if (gameMode.IsMode(GameMode.Book) && openedFrame != Time.frameCount) ConfirmSelection();
        }

        public void Open()
        {
            if (!gameMode.IsMode(GameMode.Explore)) return;
            detail.text = initialHint;
            openedFrame = Time.frameCount;
            gameMode.SetMode(GameMode.Book);
            panel.SetActive(true);
            foreach (var slot in slots) slot.Refresh(inventory);
            if (rememberSelection && inventory.Has(selected)) Select(selected);
            else selected = null;
            Opened?.Invoke();
        }
        public void Close() { panel.SetActive(false); gameMode.SetMode(GameMode.Explore); }

        public void Select(PageDefinition page)
        {
            if (!inventory.Has(page)) return;
            selected = page;
            RefreshSelection();
        }

        public void Preselect(PageDefinition page)
        {
            if (inventory.Has(page)) selected = page;
        }

        public void ConfirmSelection()
        {
            if (selected == null) { detail.text = noSelectionHint; return; }
            var target = RefreshSelection();
            if (target == null) return;
            panel.SetActive(false);
            placement.Begin(selected, target);
        }

        private PlacementTarget RefreshSelection()
        {
            var binding = bindings.Find(x => MatchesSelected(x) && x.target.IsAvailable && placement.IsTimeAllowed(x.target));
            var hint = binding != null ? string.Format(useHint, bookKey) : GetUnavailableHint();
            detail.text = string.Format(detailFormat, selected.displayName, selected.description, selected.usageHint, hint);
            return binding?.target;
        }

        private bool MatchesSelected(PageUseBinding binding) =>
            binding != null && binding.page == selected && binding.target != null
            && binding.target.gameObject.scene == gameObject.scene && binding.target.Accepts(selected)
            && binding.target.Anchor != null;

        private string GetUnavailableHint()
        {
            var local = bindings.Find(x => MatchesSelected(x) && x.target.IsInRequiredView && !x.target.IsCompleted)?.target;
            if (local != null)
            {
                if (!placement.IsTimeAllowed(local))
                    return string.Format(wrongTimeHint, placement.TimeController.ToggleKey, placement.TimeController.LabelFor(local.requiredTime));
                var layout = local.requiredLayout;
                if (layout != null) return string.Format(wrongLayoutHint, layout.ToggleKey, layout.LabelFor(local.requireLayoutA));
                return noTargetHint;
            }

            var elsewhere = bindings.Find(x => MatchesSelected(x) && !x.target.IsCompleted)?.target;
            if (elsewhere != null)
            {
                if (!string.IsNullOrWhiteSpace(elsewhere.inactiveViewHint)) return elsewhere.inactiveViewHint;
                return elsewhere.requiredView != null ? string.Format(otherViewHint, elsewhere.requiredView.name) : noTargetHint;
            }
            return bindings.Exists(MatchesSelected) ? completedHint : noTargetHint;
        }
    }
}
