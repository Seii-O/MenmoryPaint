using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MemoryPaint
{
    public sealed class RooftopRelay : MonoBehaviour
    {
        public PuzzleState photoRead;
        public PuzzleState escapeComplete;
        public PageInventory inventory;
        public PageDefinition doorPage;
        public PageDefinition escapePage;
        public TimeStateController timeState;
        public LayoutSwitchController layout;
        public GameModeController gameMode;
        public BookController book;
        public PagePlacementController placement;
        public GameObject notes;
        public GameObject collectGate;
        public GameObject doorPlacementGate;
        public GameObject escapePlacementGate;
        public GameObject closedDoor;
        public GameObject openDoor;
        public GameObject closedDoorArt;
        public GameObject openDoorArt;
        public GameObject[] endingHighlights;
        public GameObject reflection;
        public Text objective;
        public Text clockLabel;
        [Min(1f)] public float timeLimit = 18f;
        public bool preselectEscapePage = true;
        [Min(0.1f)] public float highlightInterval = 0.65f;
        [TextArea] public string collectHint = "关闭画册。Q 切到过去，F 切到布局 A，点击「拓印 · 完整门框拓片」。";
        [TextArea] public string collectEscapeHint = "还缺逃生指示拓片。关闭画册，在过去按 F 切到布局 B，点击「拓印 · 逃生指示拓片」。";
        [TextArea] public string practiceHint = "两张拓片已齐。到过去的布局 B 叠印门框，确认后钟声开始";
        [TextArea] public string relayHint = "门向外打开了！按 Q 回到现在，跟着扶手的影子放置逃生指示";
        [TextArea] public string retryHint = "钟声结束。已返回过去的布局 B，可重新提交门框";
        [TextArea] public string endHint = "接力完成。在现在的天台边缘使用旧护栏步道。";
        [TextArea] public string closedHint = "照片对照 · R";
        public string timeFormat = "{0:0.0} 秒";
        public UnityEvent onBell = new UnityEvent();
        public UnityEvent onTimeout = new UnityEvent();
        public UnityEvent onReflection = new UnityEvent();

        private bool running;
        private float deadline;
        private bool initialized;

        private bool Ready => photoRead.IsCompleted && inventory.Has(doorPage) && inventory.Has(escapePage);

        private void Start()
        {
            inventory.PageAcquired += PageAcquired;
            initialized = true;
            if (escapeComplete.IsCompleted)
            {
                ShowRestoredEnding();
                return;
            }
            Refresh();
        }

        private void OnDestroy()
        {
            if (initialized) inventory.PageAcquired -= PageAcquired;
        }

        private void PageAcquired(PageDefinition page)
        {
            if (page == doorPage || page == escapePage) Refresh();
        }

        public void Refresh()
        {
            bool complete = escapeComplete.IsCompleted;
            notes.SetActive(photoRead.IsCompleted);
            collectGate.SetActive(photoRead.IsCompleted);
            doorPlacementGate.SetActive(!running && !complete && Ready);
            escapePlacementGate.SetActive(running && !complete);
            closedDoor.SetActive(!running && !complete);
            openDoor.SetActive(running || complete);
            if (closedDoorArt != null) closedDoorArt.SetActive(!running && !complete);
            if (openDoorArt != null) openDoorArt.SetActive(running || complete);
            clockLabel.gameObject.SetActive(running);
            objective.text = complete ? endHint : running ? relayHint
                : Ready ? practiceHint : !photoRead.IsCompleted ? closedHint
                : inventory.Has(doorPage) ? collectEscapeHint : collectHint;
        }

        public void StartRelay()
        {
            if (running || escapeComplete.IsCompleted || !Ready
                || timeState.CurrentState != TimeState.Past || layout.IsA) return;
            running = true;
            deadline = Time.time + timeLimit;
            if (preselectEscapePage) book.Preselect(escapePage);
            UpdateClock();
            Refresh();
            onBell.Invoke();
        }

        public void FinishRelay()
        {
            if (!running || Time.time >= deadline)
            {
                if (running) ResetRelay();
                return;
            }
            running = false;
            escapeComplete.Complete();
            Refresh();
            StartCoroutine(RevealEnding());
        }

        private void Update()
        {
            if (!running) return;
            if (Time.time >= deadline) ResetRelay();
            else UpdateClock();
        }

        public bool IsWindowOpen => running && Time.time < deadline;

        private void UpdateClock() =>
            clockLabel.text = string.Format(timeFormat, Mathf.Max(0f, deadline - Time.time));

        private void ResetRelay()
        {
            running = false;
            if (gameMode.IsMode(GameMode.Book)) book.Close();
            placement.Cancel();
            timeState.SetState(TimeState.Past);
            layout.SetLayout(false);
            Refresh();
            objective.text = retryHint;
            onTimeout.Invoke();
        }

        private IEnumerator RevealEnding()
        {
            foreach (var item in endingHighlights)
            {
                if (item != null) item.SetActive(true);
                yield return new WaitForSeconds(highlightInterval);
            }
            reflection.SetActive(true);
            onReflection.Invoke();
        }

        private void ShowRestoredEnding()
        {
            Refresh();
            foreach (var item in endingHighlights)
                if (item != null) item.SetActive(true);
            reflection.SetActive(true);
        }
    }
}
