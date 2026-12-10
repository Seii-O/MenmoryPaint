using System;
using System.Collections.Generic;
using UnityEngine;

namespace MemoryPaint
{
    [DefaultExecutionOrder(-100)]
    public sealed class GameProgressManager : MonoBehaviour
    {
        public static GameProgressManager Instance { get; private set; }
        private readonly HashSet<string> acquiredPageIds = new HashSet<string>();
        private readonly HashSet<string> completedPuzzleIds = new HashSet<string>();
        private readonly HashSet<string> discoveredClueIds = new HashSet<string>();
        private readonly HashSet<string> unlockedAreaIds = new HashSet<string>();

        public event Action ProgressChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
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

        private void AddUnique(HashSet<string> ids, string id)
        {
            if (!string.IsNullOrWhiteSpace(id) && ids.Add(id))
                ProgressChanged?.Invoke();
        }
    }
}
