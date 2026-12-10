using System;
using UnityEngine;
using UnityEngine.Events;

namespace MemoryPaint
{
    public sealed class PuzzleState : MonoBehaviour
    {
        [SerializeField] private string puzzleId;
        [SerializeField] private GameObject incompleteVisual;
        [SerializeField] private GameObject completedVisual;
        [SerializeField] private UnityEvent onCompleted = new UnityEvent();
        private bool completed;

        public string PuzzleId => puzzleId;
        public bool IsCompleted => completed;
        public event Action Completed;

        public void Configure(string id) { puzzleId = id; Restore(); }

        public UnityEvent OnCompleted => onCompleted;

        private void Awake() => Restore();

        public void ReapplyCompletion()
        {
            if (completed) onCompleted.Invoke();
        }

        private void Restore()
        {
            completed = GameProgressManager.Instance != null && GameProgressManager.Instance.HasPuzzle(puzzleId);
            RefreshVisual();
        }

        public void Complete()
        {
            if (completed) return;
            completed = true;
            GameProgressManager.Instance?.CompletePuzzle(puzzleId);
            RefreshVisual();
            onCompleted.Invoke();
            Completed?.Invoke();
        }

        private void RefreshVisual()
        {
            if (incompleteVisual != null) incompleteVisual.SetActive(!completed);
            if (completedVisual != null) completedVisual.SetActive(completed);
        }
    }
}
