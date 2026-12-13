using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor.Events;
#endif

namespace MemoryPaint
{
    public sealed class DemoLevelBootstrap : MonoBehaviour
    {
        public LevelDefinition level;

        [SerializeField] private PageInventory inventory;
        [SerializeField] private PageDefinition[] startingPages = new PageDefinition[0];
        [SerializeField] private PuzzleState[] puzzleStates;

        private void Start()
        {
            foreach (var puzzle in puzzleStates)
                puzzle.ReapplyCompletion();
            foreach (var page in startingPages)
                inventory.Acquire(page);
        }

        public void LoadScene(string sceneName) => SceneManager.LoadScene(sceneName);

#if UNITY_EDITOR
        private Canvas canvas;
        private RectTransform sceneRoot;
        private GameModeController gameMode;
        private TimeStateController timeState;
        private PagePlacementController placement;
        private RubbingController rubbing;
        private Text objective;
        private Text toast;
        private readonly List<PageUseBinding> pageUses = new List<PageUseBinding>();

        public void AuthorScene()
        {
            BuildShell();
            switch (level.kind)
            {
                case DemoLevelKind.Classroom: BuildClassroom(); break;
                case DemoLevelKind.ClockTower: BuildClockTower(); break;
                case DemoLevelKind.Rooftop: BuildRooftop(); break;
            }
            BuildBook();
            puzzleStates = GetComponentsInChildren<PuzzleState>(true);
            new GameObject("GameProgressManager", typeof(GameProgressManager));
        }

        private SceneStep Step(string name, string objectiveText, string feedbackText = null)
        {
            var action = new GameObject(name).AddComponent<SceneStep>();
            action.transform.SetParent(transform, false);
            action.inventory = inventory;
            action.objective = objective;
            action.objectiveText = objectiveText;
            action.feedback = toast;
            action.feedbackText = feedbackText;
            return action;
        }

        private void BuildShell()
        {
            canvas = DemoUI.CreateCanvas();
            var background = DemoUI.Panel(canvas.transform, "SceneBackground", level.presentColor, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
            sceneRoot = (RectTransform)DemoUI.Panel(background.transform, "SceneContent", Color.clear, Vector2.zero, Vector2.one, new Vector2(70, 150), new Vector2(-70, -140)).transform;

            gameMode = gameObject.AddComponent<GameModeController>();
            inventory = gameObject.AddComponent<PageInventory>(); inventory.Configure(level.pages);

            var header = DemoUI.Panel(canvas.transform, "HUD_Header", new Color(0.04f, 0.05f, 0.06f, .94f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -125), Vector2.zero);
            var titleBox = DemoUI.Panel(header.transform, "Title", Color.clear, new Vector2(0, 0), new Vector2(.42f, 1), Vector2.zero, Vector2.zero);
            DemoUI.CreateText(titleBox.transform, level.displayName, 32, TextAnchor.MiddleLeft, Color.white);
            var timeBox = DemoUI.Panel(header.transform, "Time", new Color(level.accentColor.r, level.accentColor.g, level.accentColor.b, .3f), new Vector2(.82f, .18f), new Vector2(.98f, .82f), Vector2.zero, Vector2.zero);
            var timeLabel = DemoUI.CreateText(timeBox.transform, "现在", 24, TextAnchor.MiddleCenter, Color.white);
            objective = DemoUI.CreateText(DemoUI.Panel(header.transform, "Objective", Color.clear, new Vector2(.42f, 0), new Vector2(.82f, 1), Vector2.zero, Vector2.zero).transform, level.openingText, 20, TextAnchor.MiddleLeft, new Color(.92f,.9f,.82f));
            timeState = gameObject.AddComponent<TimeStateController>(); timeState.Configure(gameMode, background, timeLabel, level.presentColor, level.pastColor);

            var footer = DemoUI.Panel(canvas.transform, "HUD_Footer", new Color(0.04f, 0.05f, 0.06f, .94f), Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 115));
            toast = DemoUI.CreateText(footer.transform, "Q 切换过去/现在 · E 打开画册 · ESC 返回/暂停 · 点击热点", 21, TextAnchor.MiddleCenter, Color.white);
            BuildNavigation(footer.transform);
            BuildRubbingOverlay();
            BuildPlacementOverlay();
        }

        private void BuildNavigation(Transform footer)
        {
            var nav = DemoUI.Panel(footer, "DemoNavigation", Color.clear, new Vector2(.01f, .08f), new Vector2(.34f, .92f), Vector2.zero, Vector2.zero);
            var labels = new[] { "教室", "钟楼", "天台" };
            var scenes = new[] { "Level_01_Classroom", "Level_02_ClockTower", "Level_03_Rooftop" };
            for (var i = 0; i < scenes.Length; i++)
            {
                var b = DemoUI.CreateButton(nav.transform, labels[i], new Color(.18f,.2f,.23f));
                var rt = (RectTransform)b.transform; rt.anchorMin = new Vector2(i / 3f, 0); rt.anchorMax = new Vector2((i + 1) / 3f, 1); rt.offsetMin = new Vector2(4, 0); rt.offsetMax = new Vector2(-4, 0);
                UnityEventTools.AddStringPersistentListener(b.onClick, LoadScene, scenes[i]);
            }
        }

        private void BuildRubbingOverlay()
        {
            var root = DemoUI.Panel(canvas.transform, "RubbingPanel", new Color(.05f,.04f,.03f,.97f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var title = DemoUI.CreateText(DemoUI.Panel(root.transform, "RubbingTitle", Color.clear, new Vector2(.2f,.72f), new Vector2(.8f,.9f), Vector2.zero, Vector2.zero).transform, "拓印", 34, TextAnchor.MiddleCenter, Color.white);
            var track = DemoUI.Panel(root.transform, "CoverageTrack", new Color(.16f,.14f,.1f), new Vector2(.25f,.25f), new Vector2(.75f,.28f), Vector2.zero, Vector2.zero);
            var fillGo = DemoUI.Panel(track.transform, "CoverageFill", level.accentColor, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fill = fillGo.GetComponent<Image>(); fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 0;
            var hint = DemoUI.CreateText(DemoUI.Panel(root.transform, "RubbingHint", Color.clear, new Vector2(.15f,.1f), new Vector2(.85f,.23f), Vector2.zero, Vector2.zero).transform, "按住亮点，变绿时松开", 23, TextAnchor.MiddleCenter, new Color(.88f,.82f,.68f));
            var positions = new[] { new Vector2(.24f,.49f), new Vector2(.36f,.62f),
                new Vector2(.48f,.44f), new Vector2(.60f,.58f), new Vector2(.74f,.47f),
                new Vector2(.79f,.66f) };
            var points = new Image[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                var point = DemoUI.Panel(root.transform, $"TracePoint_{i}", level.accentColor,
                    positions[i], positions[i], new Vector2(-29,-29), new Vector2(29,29));
                points[i] = point.GetComponent<Image>();
            }
            rubbing = root.AddComponent<RubbingController>();
            rubbing.Configure(root, fill, title, gameMode, inventory, points, hint);
        }

        private void BuildPlacementOverlay()
        {
            var guide = DemoUI.Panel(canvas.transform, "PlacementTargetGuide", new Color(level.accentColor.r,level.accentColor.g,level.accentColor.b,.18f), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(-145,-95), new Vector2(145,95));
            var outline = guide.AddComponent<Outline>(); outline.effectColor = level.accentColor; outline.effectDistance = new Vector2(4,4);
            DemoUI.CreateText(guide.transform, "目标锚点", 21, TextAnchor.MiddleCenter, new Color(1,1,1,.55f));
            var item = DemoUI.Panel(canvas.transform, "PlacedPage", new Color(1,1,1,.72f), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(-145,-95), new Vector2(145,95));
            AddAlignmentMark(guide.transform, new Color(.52f,.9f,.72f));
            AddAlignmentMark(item.transform, new Color(.98f,.89f,.64f));
            placement = item.AddComponent<PagePlacementController>(); placement.Configure((RectTransform)item.transform, item.GetComponent<Image>(), guide, gameMode, timeState, toast);
        }

        private static void AddAlignmentMark(Transform parent, Color color)
        {
            var anchor = new Vector2(.15f, .82f);
            var mark = DemoUI.Panel(parent, "AlignmentMark", color, anchor, anchor,
                new Vector2(-13,-4.5f), new Vector2(13,4.5f));
            mark.GetComponent<Image>().raycastTarget = false;
        }

        private void BuildBook()
        {
            var root = DemoUI.Panel(canvas.transform, "BookPanel", new Color(.08f,.065f,.045f,.98f), new Vector2(.12f,.12f), new Vector2(.88f,.88f), Vector2.zero, Vector2.zero);
            DemoUI.CreateText(DemoUI.Panel(root.transform, "BookTitle", new Color(level.accentColor.r,level.accentColor.g,level.accentColor.b,.2f), new Vector2(0,.86f), new Vector2(1,1), Vector2.zero, Vector2.zero).transform, "偷时本 · 画册", 33, TextAnchor.MiddleCenter, Color.white);
            var list = DemoUI.Panel(root.transform, "PageList", Color.clear, new Vector2(.04f,.08f), new Vector2(.46f,.83f), Vector2.zero, Vector2.zero);
            var layout = list.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            var detail = DemoUI.CreateText(DemoUI.Panel(root.transform, "PageDetail", new Color(1,1,1,.06f), new Vector2(.5f,.08f), new Vector2(.96f,.83f), Vector2.zero, Vector2.zero).transform, "选择一张已获得的册页", 22, TextAnchor.UpperLeft, new Color(.94f,.9f,.8f));
            var book = gameObject.AddComponent<BookController>();
            var slots = new List<BookPageSlot>();
            foreach (var page in level.pages)
            {
                var button = DemoUI.CreateButton(list.transform, page.displayName, page.fallbackColor);
                var slot = button.gameObject.AddComponent<BookPageSlot>();
                slot.page = page;
                slot.button = button;
                slot.book = book;
                slot.lockedVisual = DemoUI.Panel(button.transform, "Locked", new Color(.1f,.09f,.08f,.95f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                DemoUI.CreateText(slot.lockedVisual.transform, "未获得", 18, TextAnchor.MiddleCenter, Color.white);
                UnityEventTools.AddPersistentListener(button.onClick, slot.Select);
                slots.Add(slot);
            }
            var close = DemoUI.CreateButton(root.transform, "关闭", new Color(.28f,.2f,.14f));
            var closeRect = (RectTransform)close.transform;
            closeRect.anchorMin = new Vector2(.86f,.88f);
            closeRect.anchorMax = new Vector2(.98f,.98f);
            closeRect.offsetMin = closeRect.offsetMax = Vector2.zero;
            UnityEventTools.AddPersistentListener(close.onClick, book.Close);

            var open = DemoUI.CreateButton(canvas.transform, "画册  E", new Color(.28f,.2f,.14f));
            open.transform.SetSiblingIndex(root.transform.GetSiblingIndex());
            var openRect = (RectTransform)open.transform;
            openRect.anchorMin = new Vector2(.86f,.022f);
            openRect.anchorMax = new Vector2(.98f,.08f);
            openRect.offsetMin = openRect.offsetMax = Vector2.zero;
            UnityEventTools.AddPersistentListener(open.onClick, book.Open);
            book.Configure(root, slots.ToArray(), detail, gameMode, inventory, placement, pageUses);
        }

        private Button AddHotspot(string label, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = DemoUI.Panel(sceneRoot, "HOT_" + label, new Color(level.accentColor.r,level.accentColor.g,level.accentColor.b,.28f), anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            DemoUI.CreateText(go.transform, label, 25, TextAnchor.MiddleCenter, Color.white);
            return button;
        }

        private RubbingTarget BindRubbing(Button button, PageDefinition page, float hold = .75f, float window = .4f, params int[] route)
        {
            var target = button.gameObject.AddComponent<RubbingTarget>();
            target.rewardPage = page;
            target.holdDuration = hold;
            target.releaseWindow = window;
            if (route.Length > 0) target.traceOrder = route;
            target.controller = rubbing;
            target.timeController = timeState;
            UnityEventTools.AddPersistentListener(button.onClick, target.Begin); return target;
        }

        private PuzzleState Puzzle(string id)
        {
            var state = new GameObject("PUZ_" + id, typeof(PuzzleState)).GetComponent<PuzzleState>(); state.transform.SetParent(transform); state.Configure(id); return state;
        }

        private PlacementTarget Target(PageDefinition page, PuzzleState puzzle, Vector2 position, float angle = 0)
        {
            var anchor = new GameObject("Anchor_" + page.pageId, typeof(RectTransform)); anchor.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)anchor.transform; rt.anchorMin = rt.anchorMax = new Vector2(.5f,.5f); rt.sizeDelta = new Vector2(10,10); rt.anchoredPosition = position; rt.localEulerAngles = new Vector3(0,0,angle);
            var target = anchor.AddComponent<PlacementTarget>(); target.requiredPageId = page.pageId; target.targetAnchor = rt; target.puzzleState = puzzle;
            target.requireTimeState = true;
            pageUses.Add(new PageUseBinding { page = page, target = target }); return target;
        }

        private void BuildClassroom()
        {
            var page = level.pages[0];
            var blackboard = AddHotspot("黑板粉笔痕迹\n（过去可拓印）", new Vector2(.2f,.42f), new Vector2(.8f,.92f)); BindRubbing(blackboard, page);
            var overlayPuzzle = Puzzle("CLASSROOM_OVERLAY");
            Target(page, overlayPuzzle, new Vector2(210, 80), -6);
            var drawerPuzzle = Puzzle("CLASSROOM_DRAWER");
            var drawer = AddHotspot("讲台密码锁", new Vector2(.38f,.08f), new Vector2(.62f,.3f));
            drawer.interactable = false;
            var overlay = Step("黑板叠印完成", "隐藏文字显现：17:20。调查讲台密码锁。", "叠印成功，密码 1720");
            overlay.unlockControl = drawer;
            UnityEventTools.AddPersistentListener(overlayPuzzle.OnCompleted, overlay.Apply);
            var password = CreatePassword(drawerPuzzle);
            UnityEventTools.AddPersistentListener(drawer.onClick, password.Open);
            var completion = Step("抽屉开启", "已读钟楼纸条。调查三楼断廊，从侧门进入钟楼。", "已记录线索 CL-03");
            completion.clueIds = new[] { "CL-03" };
            completion.areaId = "CLOCK_TOWER";
            UnityEventTools.AddPersistentListener(drawerPuzzle.OnCompleted, completion.Apply);
            var acquired = Step("获得黑板拓片", "已获得黑板场景拓片。按 E 打开画册并使用。");
            UnityEventTools.AddPersistentListener(inventory.OnPageAcquired, timeState.ShowPresent);
            UnityEventTools.AddPersistentListener(inventory.OnPageAcquired, acquired.Apply);
        }

        private PasswordPuzzle CreatePassword(PuzzleState puzzle)
        {
            var root = DemoUI.Panel(canvas.transform, "PasswordPanel", new Color(.04f,.04f,.04f,.98f), new Vector2(.3f,.25f), new Vector2(.7f,.75f), Vector2.zero, Vector2.zero);
            DemoUI.CreateText(DemoUI.Panel(root.transform, "Title", Color.clear, new Vector2(.1f,.72f), new Vector2(.9f,.93f), Vector2.zero, Vector2.zero).transform, "讲台抽屉密码", 32, TextAnchor.MiddleCenter, Color.white);
            var inputGo = DemoUI.Panel(root.transform, "Input", Color.white, new Vector2(.18f,.48f), new Vector2(.82f,.65f), Vector2.zero, Vector2.zero);
            var input = inputGo.AddComponent<InputField>(); var inputText = DemoUI.CreateText(inputGo.transform, "", 30, TextAnchor.MiddleCenter, Color.black); input.textComponent = inputText; input.characterLimit = 4; input.contentType = InputField.ContentType.IntegerNumber;
            var feedback = DemoUI.CreateText(DemoUI.Panel(root.transform, "Feedback", Color.clear, new Vector2(.1f,.3f), new Vector2(.9f,.45f), Vector2.zero, Vector2.zero).transform, "输入四位密码", 21, TextAnchor.MiddleCenter, new Color(.9f,.8f,.6f));
            var submit = DemoUI.CreateButton(root.transform, "提交", level.accentColor); var rt = (RectTransform)submit.transform; rt.anchorMin = new Vector2(.32f,.08f); rt.anchorMax = new Vector2(.68f,.22f); rt.offsetMin = rt.offsetMax = Vector2.zero;
            var controller = root.AddComponent<PasswordPuzzle>(); controller.Configure(root, input, feedback, gameMode, puzzle, "1720"); UnityEventTools.AddPersistentListener(submit.onClick, controller.Submit); return controller;
        }

        private void BuildClockTower()
        {
            var windowPage = level.pages[0]; var keyPage = level.pages[1];
            var windowPuzzle = Puzzle("CLOCK_WINDOW"); var keyPuzzle = Puzzle("CLOCK_KEY"); var dialPuzzle = Puzzle("CLOCK_DIAL");
            var window = AddHotspot("封闭观察窗\n（过去可拓印）", new Vector2(.08f,.3f), new Vector2(.38f,.86f)); BindRubbing(window, windowPage, .8f, .36f, 0, 1, 3, 5, 4);
            Target(windowPage, windowPuzzle, new Vector2(-280, 40), 4);
            var key = AddHotspot("机械钥匙\n（过去可拓印）", new Vector2(.44f,.18f), new Vector2(.66f,.45f)); key.interactable = false; BindRubbing(key, keyPage, .85f, .32f, 5, 4, 3, 2, 1, 0);
            var windowStep = Step("时间窗口开启", "局部时间窗口已建立。切到过去，拓印机械钥匙。");
            windowStep.unlockControl = key;
            UnityEventTools.AddPersistentListener(windowPuzzle.OnCompleted, windowStep.Apply);
            Target(keyPage, keyPuzzle, new Vector2(260, -90), -10);

            var layoutA = DemoUI.Panel(sceneRoot, "Layout_A", new Color(.1f,.15f,.17f,.55f), new Vector2(.68f,.2f), new Vector2(.95f,.82f), Vector2.zero, Vector2.zero);
            DemoUI.CreateText(layoutA.transform, "布局 A\n齿轮被墙体遮挡", 22, TextAnchor.MiddleCenter, Color.white);
            var layoutB = DemoUI.Panel(sceneRoot, "Layout_B", new Color(.18f,.12f,.08f,.65f), new Vector2(.68f,.2f), new Vector2(.95f,.82f), Vector2.zero, Vector2.zero);
            var layoutLabel = DemoUI.CreateText(DemoUI.Panel(sceneRoot, "LayoutLabel", Color.clear, new Vector2(.72f,.82f), new Vector2(.92f,.95f), Vector2.zero, Vector2.zero).transform, "布局 A", 20, TextAnchor.MiddleCenter, Color.white);
            var layout = gameObject.AddComponent<LayoutSwitchController>(); layout.Configure(layoutA, layoutB, gameMode, layoutLabel);

            var dial = DemoUI.Panel(layoutB.transform, "拖动校准钟面", new Color(.76f, .68f, .54f),
                Vector2.one * .5f, Vector2.one * .5f, new Vector2(-110, -110), new Vector2(110, 110));
            RectTransform MakeHand(string name, Color color, float width, float length)
            {
                var hand = (RectTransform)DemoUI.Panel(dial.transform, name, color, Vector2.one * .5f,
                    Vector2.one * .5f, Vector2.zero, Vector2.zero).transform;
                hand.pivot = new Vector2(.5f, 0f);
                hand.anchoredPosition = Vector2.zero;
                hand.sizeDelta = new Vector2(width, length);
                hand.GetComponent<Image>().raycastTarget = false;
                return hand;
            }
            var hourHand = MakeHand("时针", new Color(.35f, .19f, .09f), 17f, 62f);
            var minuteHand = MakeHand("分针", new Color(.12f, .24f, .29f), 11f, 91f);
            var caption = DemoUI.Panel(dial.transform, "钟面提示", Color.clear, new Vector2(0, 0),
                new Vector2(1, 0), new Vector2(0, -42f), Vector2.zero);
            caption.GetComponent<Image>().raycastTarget = false;
            var status = DemoUI.CreateText(caption.transform, "需机械钥匙", 21, TextAnchor.MiddleCenter, Color.white);
            status.raycastTarget = false;
            var keyStep = Step("机械装置解锁", "按 F 切到布局 B，拖动时针与分针，将钟面校准至 17:20。");
            UnityEventTools.AddPersistentListener(keyPuzzle.OnCompleted, keyStep.Apply);
            dial.AddComponent<ClockDial>().Configure(layout, dialPuzzle, keyPuzzle, timeState, gameMode,
                (RectTransform)dial.transform, hourHand, minuteHand, status);
            var completion = Step("钟面校准完成", "钟面已校准。前往维修断口，接通通向天台的楼梯。", "已记录 CL-04、CL-05");
            completion.clueIds = new[] { "CL-04", "CL-05" };
            completion.areaId = "ROOFTOP";
            UnityEventTools.AddPersistentListener(dialPuzzle.OnCompleted, completion.Apply);
            var acquired = Step("获得钟楼拓片", "已获得拓片。按 E 打开画册并使用。");
            UnityEventTools.AddPersistentListener(inventory.OnPageAcquired, timeState.ShowPresent);
            UnityEventTools.AddPersistentListener(inventory.OnPageAcquired, acquired.Apply);
        }

        private void BuildRooftop()
        {
            var clock = level.pages[0]; var door = level.pages[1]; var trace = level.pages[2]; var photo = level.pages[3];
            var memoryPuzzleState = Puzzle("ROOFTOP_MEMORY"); var photoPuzzle = Puzzle("ROOFTOP_PHOTO");
            BindRubbing(AddHotspot("停止的时钟", new Vector2(.08f,.58f), new Vector2(.28f,.88f)), clock, .78f, .35f, 1, 0, 2, 4, 5);
            BindRubbing(AddHotspot("打开的安全门", new Vector2(.4f,.46f), new Vector2(.62f,.9f)), door, .82f, .33f, 4, 5, 3, 1, 0);
            BindRubbing(AddHotspot("现场手印", new Vector2(.72f,.24f), new Vector2(.92f,.52f)), trace, .85f, .3f, 2, 0, 1, 3, 5, 4);
            startingPages = new[] { photo };

            var memoryButton = AddHotspot("记忆重组", new Vector2(.37f,.08f), new Vector2(.63f,.27f));
            memoryButton.interactable = false;
            var memory = CreateMemoryPuzzle(memoryPuzzleState, new[] { clock, door, trace });
            UnityEventTools.AddPersistentListener(memoryButton.onClick, memory.Open);
            var pagesReady = Step("记忆拓片收集完成", "三张记忆拓片已收集。点击“记忆重组”，按正确顺序排列。");
            pagesReady.requiredPages = new[] { clock, door, trace };
            pagesReady.unlockControl = memoryButton;
            UnityEventTools.AddPersistentListener(inventory.OnPageAcquired, pagesReady.Apply);

            var photoTarget = Target(photo, photoPuzzle, new Vector2(80, 35), 3); pageUses.RemoveAll(x => x.page == photo);
            var photoTrigger = gameObject.AddComponent<PhotoCompareTrigger>(); photoTrigger.gameMode = gameMode; photoTrigger.placement = placement; photoTrigger.photo = photo; photoTrigger.target = photoTarget; photoTrigger.unlocked = false;
            var photoButton = AddHotspot("旧照片对照（R）", new Vector2(.72f,.67f), new Vector2(.94f,.9f)); photoButton.interactable = false;
            UnityEventTools.AddPersistentListener(photoButton.onClick, photoTrigger.Begin);
            var memoryStep = Step("记忆重组完成", "事故真相已还原：山茶救下了山药。按 R 进行旧照片最终对照。");
            memoryStep.unlockControl = photoButton;
            memoryStep.unlockPhoto = photoTrigger;
            UnityEventTools.AddPersistentListener(memoryPuzzleState.OnCompleted, memoryStep.Apply);
            var ending = Step("照片对照完成", "反光中出现成年山药：此前留下线索的人正是她自己。第三关完成。", "有些错过无法重来，但记忆可以重新抵达。");
            ending.clueIds = new[] { "CL-06", "CL-07" };
            ending.completionId = "DEMO_COMPLETE";
            UnityEventTools.AddPersistentListener(photoPuzzle.OnCompleted, ending.Apply);
        }

        private MemoryPuzzleController CreateMemoryPuzzle(PuzzleState puzzle, PageDefinition[] pages)
        {
            var root = DemoUI.Panel(canvas.transform, "MemoryPanel", new Color(.05f,.04f,.065f,.98f), new Vector2(.12f,.1f), new Vector2(.88f,.9f), Vector2.zero, Vector2.zero);
            DemoUI.CreateText(DemoUI.Panel(root.transform, "Title", Color.clear, new Vector2(.08f,.84f), new Vector2(.92f,.98f), Vector2.zero, Vector2.zero).transform, "记忆重组", 34, TextAnchor.MiddleCenter, Color.white);
            var feedback = DemoUI.CreateText(DemoUI.Panel(root.transform, "Feedback", Color.clear, new Vector2(.12f,.03f), new Vector2(.88f,.15f), Vector2.zero, Vector2.zero).transform, "选择册页，再点击槽位", 20, TextAnchor.MiddleCenter, new Color(.9f,.8f,.65f));
            var controller = root.AddComponent<MemoryPuzzleController>(); var slotLabels = new Text[3];
            for (var i = 0; i < 3; i++)
            {
                var choice = DemoUI.CreateButton(root.transform, pages[i].displayName, pages[i].fallbackColor); var crt = (RectTransform)choice.transform; crt.anchorMin = new Vector2(.06f,.62f - i*.16f); crt.anchorMax = new Vector2(.42f,.74f - i*.16f); crt.offsetMin = crt.offsetMax = Vector2.zero; UnityEventTools.AddObjectPersistentListener<PageDefinition>(choice.onClick, controller.Select, pages[i]);
                var slot = DemoUI.CreateButton(root.transform, $"{i+1}. 空白", new Color(.2f,.2f,.25f)); var srt = (RectTransform)slot.transform; srt.anchorMin = new Vector2(.58f,.62f - i*.16f); srt.anchorMax = new Vector2(.94f,.74f - i*.16f); srt.offsetMin = srt.offsetMax = Vector2.zero; slotLabels[i] = slot.GetComponentInChildren<Text>(); UnityEventTools.AddIntPersistentListener(slot.onClick, controller.Place, i);
            }
            var submit = DemoUI.CreateButton(root.transform, "E 提交顺序", level.accentColor); var rt = (RectTransform)submit.transform; rt.anchorMin = new Vector2(.36f,.16f); rt.anchorMax = new Vector2(.64f,.26f); rt.offsetMin = rt.offsetMax = Vector2.zero; UnityEventTools.AddPersistentListener(submit.onClick, controller.Submit);
            controller.Configure(root, slotLabels, pages, gameMode, puzzle, feedback); return controller;
        }
#endif
    }
}
