using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MemoryPaint
{
    public enum PrologueItemKind { Watch, Album, Photo }

    public sealed class PrologueItemView : MonoBehaviour
    {
        [Serializable]
        private sealed class ItemDetails
        {
            public string displayName;
            [TextArea] public string description;
            public Image image;
        }

        [Serializable]
        private sealed class ItemViewedEvent : UnityEvent<PrologueItemKind> { }

        [SerializeField] private ItemDetails watch;
        [SerializeField] private ItemDetails album;
        [SerializeField] private ItemDetails photo;
        [SerializeField] private Image photoBack;
        [SerializeField] private Text nameLabel;
        [SerializeField] private Text descriptionLabel;
        [SerializeField] private GameObject flipButton;
        [SerializeField] private GameObject photoBackText;
        [SerializeField] private ItemViewedEvent onItemViewed = new ItemViewedEvent();
        [SerializeField] private UnityEvent onPhotoBackViewed = new UnityEvent();

        private PrologueItemKind currentItem;
        private bool showingBack;

        public void Show(PrologueItemKind item)
        {
            currentItem = item;
            showingBack = false;
            var details = item == PrologueItemKind.Watch ? watch
                : item == PrologueItemKind.Album ? album : photo;
            nameLabel.text = details.displayName;
            descriptionLabel.text = details.description;
            RefreshImages();
            gameObject.SetActive(true);
            onItemViewed.Invoke(item);
        }

        public void FlipPhoto()
        {
            if (!isActiveAndEnabled || currentItem != PrologueItemKind.Photo) return;
            showingBack = !showingBack;
            RefreshImages();
            if (showingBack) onPhotoBackViewed.Invoke();
        }

        public void Hide()
        {
            showingBack = false;
            photoBackText.SetActive(false);
            gameObject.SetActive(false);
        }

        private void RefreshImages()
        {
            bool viewingPhoto = currentItem == PrologueItemKind.Photo;
            watch.image.gameObject.SetActive(currentItem == PrologueItemKind.Watch);
            album.image.gameObject.SetActive(currentItem == PrologueItemKind.Album);
            photo.image.gameObject.SetActive(viewingPhoto && !showingBack);
            photoBack.gameObject.SetActive(viewingPhoto && showingBack);
            photoBackText.SetActive(viewingPhoto && showingBack);
            flipButton.SetActive(viewingPhoto);
        }
    }
}
