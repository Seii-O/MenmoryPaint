using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace MemoryPaint
{
    public sealed class PrologueDirector : MonoBehaviour
    {
        public const string WatchViewedId = "P00_WatchViewed";
        public const string AlbumViewedId = "P00_AlbumViewed";
        public const string PhotoViewedId = "P00_PhotoViewed";
        public const string PhotoBackViewedId = "P00_PhotoBackViewed";
        public const string IntroViewedId = "P00_IntroStoryCompleted";

        private enum Screen { Intro, Opening, Package, Item, SchoolExit }

        [SerializeField] private GameModeController gameMode;
        [SerializeField] private PrologueIntroController intro;
        [SerializeField] private GameObject openingPanel;
        [SerializeField] private GameObject packagePanel;
        [SerializeField] private PrologueItemView itemView;
        [SerializeField] private GameObject goToSchoolButton;
        [SerializeField] private GameObject schoolExitPanel;
        [SerializeField] private KeyCode closeKey = KeyCode.Escape;
        [SerializeField] private string schoolScene = "Level_01_Classroom";
        [SerializeField] private UnityEvent onGoToSchool = new UnityEvent();

        private Screen screen;
        public bool WatchViewed => HasFlag(WatchViewedId);
        public bool AlbumViewed => HasFlag(AlbumViewedId);
        public bool PhotoViewed => HasFlag(PhotoViewedId);
        public bool PhotoBackViewed => HasFlag(PhotoBackViewedId);

        private void Start()
        {
            if (HasFlag(IntroViewedId) || intro == null) Show(Screen.Opening);
            else BeginIntro();
        }

        private void Update()
        {
            if (!Input.GetKeyDown(closeKey)) return;
            if (screen == Screen.Item) CloseItem();
            else if (screen == Screen.Package) ClosePackage();
        }

        private void BeginIntro()
        {
            Show(Screen.Intro);
            intro.Begin();
        }

        public void ReplayIntro()
        {
            if (screen == Screen.Package && intro != null) BeginIntro();
        }

        public void CompleteIntro()
        {
            if (screen != Screen.Intro) return;
            GameProgressManager.Instance?.CompletePuzzle(IntroViewedId);
            Show(Screen.Opening);
        }

        public void OpenPackage()
        {
            if (screen == Screen.Opening) Show(Screen.Package);
        }

        public void ClosePackage()
        {
            if (screen == Screen.Package) Show(Screen.Opening);
        }

        public void ViewWatch() => View(PrologueItemKind.Watch);
        public void ViewAlbum() => View(PrologueItemKind.Album);
        public void ViewPhoto() => View(PrologueItemKind.Photo);

        private void View(PrologueItemKind item)
        {
            if (screen != Screen.Package) return;
            Show(Screen.Item);
            itemView.Show(item);
        }

        public void CloseItem()
        {
            if (screen == Screen.Item) Show(Screen.Package);
        }

        public void RecordViewed(PrologueItemKind item)
        {
            string flag = item switch
            {
                PrologueItemKind.Watch => WatchViewedId,
                PrologueItemKind.Album => AlbumViewedId,
                PrologueItemKind.Photo => PhotoViewedId,
                _ => null
            };
            GameProgressManager.Instance?.CompletePuzzle(flag);
        }

        public void RecordPhotoBackViewed() => GameProgressManager.Instance?.CompletePuzzle(PhotoBackViewedId);

        public void GoToSchool()
        {
            if (screen != Screen.Package || !PhotoBackViewed) return;
            Show(Screen.SchoolExit);
            onGoToSchool.Invoke();
        }

        public void LoadSchoolScene()
        {
            if (screen != Screen.SchoolExit) return;
            if (!Application.CanStreamedLevelBeLoaded(schoolScene))
            {
                Debug.LogError($"无法载入学校场景「{schoolScene}」。请检查 Build Settings。", this);
                Show(Screen.Package);
                return;
            }
            SceneManager.LoadScene(schoolScene);
        }

        private void Show(Screen next)
        {
            screen = next;
            if (next != Screen.Item) itemView.Hide();
            openingPanel.SetActive(next == Screen.Opening);
            packagePanel.SetActive(next == Screen.Package);
            goToSchoolButton.SetActive(next == Screen.Package && PhotoBackViewed);
            schoolExitPanel.SetActive(next == Screen.SchoolExit);
            gameMode.SetMode(next == Screen.Intro || next == Screen.Package || next == Screen.Item
                ? GameMode.Modal : GameMode.Explore);
        }

        private static bool HasFlag(string flag)
        {
            var progress = GameProgressManager.Instance;
            return progress != null && progress.HasPuzzle(flag);
        }
    }
}
