using UnityEngine;

namespace MemoryPaint
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Memory Paint/Scene Audio")]
    public sealed class SceneAudio : MonoBehaviour
    {
        [Tooltip("首次进入游戏时使用。曲目会跨场景连续播放。")]
        [SerializeField] private AudioClip musicClip;
        [SerializeField, Range(0f, 1f)] private float musicVolume = .59f;
        [SerializeField] private TimeStateController timeline;
        [SerializeField] private LayoutSwitchController layout;
        [SerializeField] private GameModeController gameMode;
        [SerializeField] private RubbingController rubbing;
        [SerializeField] private PagePlacementController placement;
        [Header("系统音效")]
        [SerializeField] private AudioClip toPast;
        [SerializeField] private AudioClip toPresent;
        [SerializeField] private AudioClip layoutShift;
        [SerializeField] private AudioClip bookOpen;
        [SerializeField] private AudioClip pauseOpen;
        [SerializeField] private AudioClip rubbingComplete;
        [SerializeField] private AudioClip placementComplete;
        [SerializeField] private AudioClip relayTimeout;
        [SerializeField, Range(0f, 1f)] private float effectsVolume = .62f;

        private static AudioSource musicOutput;
        private static AudioSource effectsOutput;
        private bool lastLayoutA;

        private void OnEnable()
        {
            if (timeline != null) timeline.StateChanged += TimeChanged;
            if (layout != null)
            {
                lastLayoutA = layout.IsA;
                layout.LayoutChanged += LayoutChanged;
            }
            if (gameMode != null) gameMode.ModeChanged += ModeChanged;
            if (rubbing != null) rubbing.Completed += RubbingCompleted;
            if (placement != null) placement.PlacementSucceeded += PlacementCompleted;
        }

        private void OnDisable()
        {
            if (timeline != null) timeline.StateChanged -= TimeChanged;
            if (layout != null) layout.LayoutChanged -= LayoutChanged;
            if (gameMode != null) gameMode.ModeChanged -= ModeChanged;
            if (rubbing != null) rubbing.Completed -= RubbingCompleted;
            if (placement != null) placement.PlacementSucceeded -= PlacementCompleted;
        }

        private void Start()
        {
            if (musicOutput != null || musicClip == null) return;
            var output = new GameObject("全程背景音乐");
            DontDestroyOnLoad(output);
            musicOutput = output.AddComponent<AudioSource>();
            musicOutput.playOnAwake = false;
            musicOutput.spatialBlend = 0f;
            musicOutput.loop = true;
            musicOutput.clip = musicClip;
            musicOutput.volume = musicVolume;
            musicOutput.Play();
        }

        private void TimeChanged(TimeState state) => Play(state == TimeState.Past ? toPast : toPresent);
        private void LayoutChanged(bool isA)
        {
            if (isA != lastLayoutA) Play(layoutShift);
            lastLayoutA = isA;
        }
        private void ModeChanged(GameMode mode)
        {
            if (mode == GameMode.Book) Play(bookOpen);
            else if (mode == GameMode.Paused) Play(pauseOpen);
        }
        private void RubbingCompleted(PageDefinition page) => Play(rubbingComplete);
        private void PlacementCompleted(PageDefinition page) => Play(placementComplete);
        public void PlayRelayTimeout() => Play(relayTimeout);
        private void Play(AudioClip clip) => PlayEffect(clip, effectsVolume);

        public static void PlayEffect(AudioClip clip, float volume)
        {
            if (clip == null || volume <= 0 || !Application.isPlaying) return;
            if (effectsOutput == null)
            {
                var output = new GameObject("音效播放");
                DontDestroyOnLoad(output);
                effectsOutput = output.AddComponent<AudioSource>();
                effectsOutput.playOnAwake = false;
                effectsOutput.spatialBlend = 0;
            }
            effectsOutput.PlayOneShot(clip, volume);
        }
    }
}
