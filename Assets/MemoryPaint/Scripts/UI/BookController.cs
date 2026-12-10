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
        [SerializeField, TextArea] private string detailFormat = "{0}\n{1}\n\n用途：{2}\n\n再按 E 使用";
        [SerializeField, TextArea] private string noSelectionHint = "请先选择一张已获得的册页";
        [SerializeField, TextArea] private string noTargetHint = "当前场景没有可使用该册页的目标";
        [SerializeField, TextArea] private string wrongTimeHint = "请关闭画册，再切换到目标所需的时间状态";
        private PageDefinition selected;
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
            if (Input.GetKeyDown(closeKey) && gameMode.IsMode(GameMode.Book)) { Close(); return; }
            if (!Input.GetKeyDown(bookKey)) return;
            if (gameMode.IsMode(GameMode.Explore)) Open();
            else if (gameMode.IsMode(GameMode.Book) && openedFrame != Time.frameCount) ConfirmSelection();
        }

        public void Open()
        {
            if (!gameMode.IsMode(GameMode.Explore)) return;
            selected = null;
            detail.text = initialHint;
            openedFrame = Time.frameCount;
            gameMode.SetMode(GameMode.Book);
            panel.SetActive(true);
            foreach (var slot in slots) slot.Refresh(inventory);
            Opened?.Invoke();
        }
        public void Close() { panel.SetActive(false); gameMode.SetMode(GameMode.Explore); }

        public void Select(PageDefinition page)
        {
            if (!inventory.Has(page)) return;
            selected = page;
            detail.text = string.Format(detailFormat, page.displayName, page.description, page.usageHint);
        }

        private void ConfirmSelection()
        {
            if (selected == null) { detail.text = noSelectionHint; return; }
            var binding = bindings.Find(x => x.page == selected);
            if (binding == null || binding.target == null || binding.target.puzzleState.IsCompleted) { detail.text = noTargetHint; return; }
            if (!placement.IsTimeAllowed(binding.target))
            {
                detail.text = wrongTimeHint;
                return;
            }
            panel.SetActive(false); placement.Begin(selected, binding.target);
        }
    }
}
