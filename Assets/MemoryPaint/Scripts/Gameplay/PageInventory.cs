using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace MemoryPaint
{
    public sealed class PageInventory : MonoBehaviour
    {
        [SerializeField] private List<PageDefinition> knownPages = new List<PageDefinition>();
        [Tooltip("为空时，所有新拓片都会触发 On Page Acquired。")]
        [SerializeField] private List<PageDefinition> reactionPages = new List<PageDefinition>();
        public event Action<PageDefinition> PageAcquired;
        [SerializeField] private UnityEvent onPageAcquired = new UnityEvent();
        public UnityEvent OnPageAcquired => onPageAcquired;
        public IReadOnlyList<PageDefinition> KnownPages => knownPages;

        public void Configure(IEnumerable<PageDefinition> pages)
        {
            knownPages.Clear();
            if (pages != null) knownPages.AddRange(pages);
        }

        public bool Has(PageDefinition page) => page != null && GameProgressManager.Instance != null && GameProgressManager.Instance.HasPage(page.pageId);

        public void Acquire(PageDefinition page)
        {
            if (page == null || GameProgressManager.Instance == null) return;
            var alreadyHad = Has(page);
            GameProgressManager.Instance.AcquirePage(page.pageId);
            if (!alreadyHad)
            {
                PageAcquired?.Invoke(page);
                if (reactionPages.Count == 0 || reactionPages.Contains(page))
                    onPageAcquired.Invoke();
            }
        }
    }
}
