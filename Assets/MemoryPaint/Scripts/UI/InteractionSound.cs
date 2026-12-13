using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MemoryPaint
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Memory Paint/Interaction Sound")]
    public sealed class InteractionSound : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private AudioClip clickClip;
        [SerializeField, Range(0f, 1f)] private float volume = .65f;

        public void Play() => SceneAudio.PlayEffect(clickClip, volume);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left
                && TryGetComponent(out InputField input) && input.IsInteractable()) Play();
        }
    }
}
