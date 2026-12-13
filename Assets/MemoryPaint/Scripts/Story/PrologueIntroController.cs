using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MemoryPaint
{
    public sealed class PrologueIntroController : MonoBehaviour
    {
        [Serializable]
        private sealed class StoryPage
        {
            public int order;
            public Image background;
            [TextArea] public string narration;
            public GameObject overlay;
        }

        [SerializeField] private CanvasGroup storyPanel;
        [SerializeField] private StoryPage[] pages = new StoryPage[0];
        [SerializeField] private Text narrationLabel;
        [SerializeField] private Text pageCounter;
        [SerializeField] private Button nextButton;
        [SerializeField] private Text nextButtonLabel;
        [SerializeField] private Button skipButton;
        [SerializeField] private string continueText = "继续";
        [SerializeField] private string openPackageText = "打开包裹";
        [SerializeField, Min(0f)] private float fadeInSeconds = .25f;
        [SerializeField, Min(0f)] private float fadeOutSeconds = .18f;
        [Tooltip("淡入结束后的最短停留时间。仍由玩家点击继续，不会自动翻页。")]
        [SerializeField, Min(0f)] private float minimumPageSeconds = .25f;
        [SerializeField] private bool allowSkip = true;
        [SerializeField] private UnityEvent onCompleted = new UnityEvent();

        private StoryPage[] orderedPages;
        private int pageIndex;
        private float canAdvanceAt;
        private bool running;
        private bool transitioning;

        public int CurrentPageNumber => running ? pageIndex + 1 : 0;

        public void Begin()
        {
            if (running) return;
            orderedPages = pages.Where(page => page != null && page.background != null)
                .OrderBy(page => page.order).ToArray();
            running = true;
            if (orderedPages.Length == 0)
            {
                Complete();
                return;
            }

            pageIndex = 0;
            storyPanel.alpha = 0f;
            storyPanel.gameObject.SetActive(true);
            skipButton.gameObject.SetActive(allowSkip);
            PresentPage();
            transitioning = true;
            nextButton.interactable = false;
            StartCoroutine(Reveal());
        }

        public void Next()
        {
            if (!CanAdvance()) return;
            transitioning = true;
            nextButton.interactable = false;
            StartCoroutine(ChangePage());
        }

        public void Skip()
        {
            if (running && allowSkip) Complete();
        }

        private void Update()
        {
            if (running && !transitioning && !nextButton.interactable && CanAdvance())
                nextButton.interactable = true;
        }

        private bool CanAdvance() => running && !transitioning && Time.unscaledTime >= canAdvanceAt;

        private IEnumerator ChangePage()
        {
            yield return FadeTo(0f, fadeOutSeconds);
            if (++pageIndex >= orderedPages.Length)
            {
                Complete();
                yield break;
            }

            PresentPage();
            yield return Reveal();
        }

        private IEnumerator Reveal()
        {
            yield return FadeTo(1f, fadeInSeconds);
            canAdvanceAt = Time.unscaledTime + minimumPageSeconds;
            transitioning = false;
        }

        private void PresentPage()
        {
            var page = orderedPages[pageIndex];
            foreach (var entry in orderedPages)
            {
                entry.background.gameObject.SetActive(entry == page);
                if (entry.overlay != null) entry.overlay.SetActive(entry == page);
            }
            narrationLabel.text = page.narration;
            pageCounter.text = $"{pageIndex + 1} / {orderedPages.Length}";
            nextButtonLabel.text = pageIndex == orderedPages.Length - 1 ? openPackageText : continueText;
        }

        private IEnumerator FadeTo(float alpha, float seconds)
        {
            float from = storyPanel.alpha;
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            {
                storyPanel.alpha = Mathf.Lerp(from, alpha, elapsed / seconds);
                yield return null;
            }
            storyPanel.alpha = alpha;
        }

        private void Complete()
        {
            running = false;
            transitioning = false;
            StopAllCoroutines();
            storyPanel.gameObject.SetActive(false);
            onCompleted.Invoke();
        }
    }
}
