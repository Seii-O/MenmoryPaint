using UnityEngine;

namespace MemoryPaint
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Memory Paint/Scene Audio")]
    public sealed class SceneAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource presentMusic;
        [SerializeField] private AudioSource pastMusic;
        [SerializeField, Range(0f, 1f)] private float musicVolume = .5f;
        [SerializeField, Min(.05f)] private float fadeSeconds = 1.3f;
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
        [Header("天台结尾")]
        [SerializeField] private AudioClip endingMusic;
        [SerializeField, Range(0f, 1f)] private float effectsVolume = .62f;

        private static AudioSource effectsOutput;
        private bool ending;
        private bool lastLayoutA;
        private bool HasAlternatePastMusic => pastMusic != null && pastMusic.clip != null
            && (presentMusic == null || pastMusic.clip != presentMusic.clip);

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
            double start = AudioSettings.dspTime + .12;
            Schedule(presentMusic, start);
            if (HasAlternatePastMusic) Schedule(pastMusic, start);
        }

        private static void Schedule(AudioSource source, double start)
        {
            if (source == null || source.clip == null) return;
            source.volume = 0;
            source.PlayScheduled(start);
        }

        private void Update()
        {
            bool mutedForEnding = ending && presentMusic.clip != endingMusic;
            float level = gameMode != null && gameMode.IsMode(GameMode.Paused) ? musicVolume * .44f : musicVolume;
            bool past = !ending && HasAlternatePastMusic
                && timeline != null && timeline.CurrentState == TimeState.Past;
            Fade(presentMusic, past || mutedForEnding ? 0 : level);
            Fade(pastMusic, past ? level : 0);
            if (!mutedForEnding || presentMusic.volume > .001f || (pastMusic != null && pastMusic.volume > .001f)) return;
            presentMusic.Stop();
            if (pastMusic != null) pastMusic.Stop();
            presentMusic.clip = endingMusic;
            presentMusic.loop = false;
            presentMusic.Play();
        }

        private void Fade(AudioSource source, float target)
        {
            if (source != null)
            {
                float step = Mathf.Max(.01f, musicVolume) * Time.unscaledDeltaTime / Mathf.Max(.05f, fadeSeconds);
                source.volume = Mathf.MoveTowards(source.volume, target, step);
            }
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
        public void PlayEnding() => ending = presentMusic != null && endingMusic != null;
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
