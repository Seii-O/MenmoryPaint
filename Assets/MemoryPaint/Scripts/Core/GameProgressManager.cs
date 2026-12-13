using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MemoryPaint
{
    [DefaultExecutionOrder(-100)]
    public sealed class GameProgressManager : MonoBehaviour
    {
        public static GameProgressManager Instance { get; private set; }
        private static ContinueSave pendingContinue;
        [SerializeField, HideInInspector] private List<string> acquiredPageIds = new List<string>();
        [SerializeField, HideInInspector] private List<string> completedPuzzleIds = new List<string>();
        [SerializeField, HideInInspector] private List<string> discoveredClueIds = new List<string>();
        [SerializeField, HideInInspector] private List<string> unlockedAreaIds = new List<string>();

        public event Action ProgressChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (pendingContinue == null) return;
            acquiredPageIds.AddRange((pendingContinue.pages ?? Array.Empty<string>()).Distinct());
            completedPuzzleIds.AddRange((pendingContinue.puzzles ?? Array.Empty<string>()).Distinct());
            discoveredClueIds.AddRange((pendingContinue.clues ?? Array.Empty<string>()).Distinct());
            unlockedAreaIds.AddRange((pendingContinue.areas ?? Array.Empty<string>()).Distinct());
            pendingContinue = null;
        }

        private void OnEnable()
        {
            if (Application.isPlaying && Instance == null) Instance = this;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            pendingContinue = null;
            Time.timeScale = 1f;
        }

        internal static void ResetForLaunch(ContinueSave save = null)
        {
            pendingContinue = save;
            if (Instance == null) return;
            var old = Instance;
            Instance = null;
            Destroy(old.gameObject);
        }

        internal void SaveContinue(string levelScene)
        {
            var save = new ContinueSave
            {
                scene = levelScene,
                pages = acquiredPageIds.ToArray(),
                puzzles = completedPuzzleIds.ToArray(),
                clues = discoveredClueIds.ToArray(),
                areas = unlockedAreaIds.ToArray()
            };
            save.Write();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool HasPage(string id) => acquiredPageIds.Contains(id);
        public bool HasPuzzle(string id) => completedPuzzleIds.Contains(id);
        public bool HasClue(string id) => discoveredClueIds.Contains(id);
        public bool HasArea(string id) => unlockedAreaIds.Contains(id);

        public void AcquirePage(string id) => AddUnique(acquiredPageIds, id);
        public void CompletePuzzle(string id) => AddUnique(completedPuzzleIds, id);
        public void DiscoverClue(string id) => AddUnique(discoveredClueIds, id);
        public void UnlockArea(string id) => AddUnique(unlockedAreaIds, id);

        private void AddUnique(List<string> ids, string id)
        {
            if (string.IsNullOrWhiteSpace(id) || ids.Contains(id)) return;
            ids.Add(id);
            ProgressChanged?.Invoke();
        }
    }
}
