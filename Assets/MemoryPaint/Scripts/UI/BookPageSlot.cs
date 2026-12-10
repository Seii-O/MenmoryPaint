using UnityEngine;
using UnityEngine.UI;

namespace MemoryPaint
{
    public sealed class BookPageSlot : MonoBehaviour
    {
        public PageDefinition page;
        public Button button;
        public BookController book;
        public GameObject lockedVisual;

        public void Refresh(PageInventory inventory)
        {
            bool acquired = inventory.Has(page);
            button.interactable = acquired;
            lockedVisual.SetActive(!acquired);
        }

        public void Select() => book.Select(page);
    }
}
