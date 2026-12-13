using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MemoryPaint.Editor
{
    public static class ChapterSpatialAuthor
    {
        private const string Root = "Assets/MemoryPaint";
        private static readonly Color Ink = new Color(.11f, .15f, .18f);
        private static readonly Color Paper = new Color(.91f, .87f, .75f);
        private static readonly Color Blue = new Color(.21f, .35f, .4f);
        private static readonly Color Gold = new Color(.53f, .38f, .21f);
        private static readonly Color Green = new Color(.2f, .42f, .34f);

        [MenuItem("Memory Paint/Author Spatial Chapters")]
        public static void Author()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                Edit("Level_01_Classroom", "连廊视角", BuildClassroom);
                Edit("Level_02_ClockTower", "检修路线视角", BuildTower);
                Edit("Level_03_Rooftop", "跨时间接力", BuildRooftop);
                AssetDatabase.SaveAssets();
                Debug.Log("Spatial chapters saved. All views, buttons, seams and relay settings are serialized.");
            }
            finally
            {
                var original = setup.FirstOrDefault(item => item.isActive);
                if (!string.IsNullOrEmpty(original.path))
                {
                    var originalScene = SceneManager.GetSceneByPath(original.path);
                    if (originalScene.IsValid() && originalScene.isLoaded) SceneManager.SetActiveScene(originalScene);
                }
            }
        }

        private static void Edit(string name, string marker, Action<Context> author)
        {
            string path = $"{Root}/Scenes/{name}.unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var context = new Context(scene);
            if (context.Systems.Find(marker) == null)
            {
                if (scene.isDirty) throw new InvalidOperationException($"Save your edits to {name} before authoring it.");
                context.Canvas.Find("HUD_Footer/DemoNavigation").gameObject.SetActive(false);
                var camera = scene.GetRootGameObjects().FirstOrDefault(go => go.CompareTag("MainCamera"));
                if (camera != null && camera.GetComponent<AudioListener>() == null) camera.AddComponent<AudioListener>();
                author(context);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException($"Could not save {path}");
            }
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }

        private static void BuildClassroom(Context c)
        {
            c.LimitOriginalReactions();
            var nav = c.Navigator("连廊视角");
            var classroom = c.View("教室 · 北楼三层", "黑板与讲台仍保留原来的谜题。走出教室，调查断廊。", Blue);
            var hall = c.View("三楼断廊", "窗台正对断口。墙后只露出钟楼侧门的校徽。", Blue);
            var landing = c.View("楼梯平台", "校徽下面的门朝向平台，路得向侧面转。按 Q 回到过去，看看这里原来有什么。", Gold);
            var straightOld = c.View("旧直廊", "直走到底是一扇窗。拓印可以保存这里的两个开口。", Gold);
            var elbowOld = c.View("旧转角连廊", "两个开口互成直角。拓印可以把这段转角带回现在。", Gold);
            var inside = c.View("拼接出的连廊", "亲自走到尽头，看看第二个接缝接向哪里。", Green);
            var window = c.View("封死的窗台", "这条路直通窗台。原路退回，去楼梯平台看看侧门朝向。", Ink);
            var side = c.View("钟楼侧门", "校徽就在头顶。转过拐角，终于看见了完整的侧门。", Green);
            c.OriginalContent.SetParent(classroom.transform, false);
            c.RestrictExistingTargets(classroom);
            Stretch((RectTransform)c.OriginalContent, .04f,.16f,.96f,.79f);
            Link(classroom, "调查三楼断廊", hall, nav, .65f,.04f,.96f,.14f);
            Link(hall, "回教室", classroom, nav, .04f,.05f,.25f,.16f);
            Link(hall, "去楼梯平台观察", landing, nav, .73f,.05f,.96f,.16f);
            Link(landing, "回断廊", hall, nav, .04f,.05f,.25f,.16f);
            var oldStraight = Link(hall, "走进完整的旧走廊", straightOld, nav, .16f,.42f,.45f,.56f);
            var oldElbow = Link(landing, "走进旧转角连廊", elbowOld, nav, .43f,.42f,.72f,.56f);
            Link(straightOld, "回走廊", hall, nav, .04f,.05f,.25f,.16f);
            Link(elbowOld, "回楼梯平台", landing, nav, .04f,.05f,.25f,.16f);
            var straight = Page("PAGE_SPATIAL_STRAIGHT", "旧直廊", "两端相对，沿着直线通向窗台。", "在现在的三楼断廊接通入口后进入。", Gold);
            var elbow = Page("PAGE_SPATIAL_ELBOW", "旧转角连廊", "路在尽头向侧面折过去。", "使转角通向校徽下面的侧门。", Green);
            c.Rub(straightOld, straight, .38f,.26f,.70f,.42f, null);
            c.Rub(elbowOld, elbow, .38f,.26f,.70f,.42f, null);
            c.AddTimeObjects(past: new[] { oldStraight.gameObject, oldElbow.gameObject });
            var passage = c.Passage(nav, hall, inside, window, "进入拼出的连廊");
            Link(window, "原路退回", hall, nav, .05f,.05f,.34f,.17f);
            Link(side, "退回断廊", hall, nav, .05f,.05f,.29f,.17f);
            var doorPuzzle = c.Puzzle("SPATIAL_SIDE_DOOR");
            var door = Button(side, "推门进入钟楼", .64f,.16f,.94f,.31f, Green);
            UnityEventTools.AddPersistentListener(door.onClick, doorPuzzle.Complete);
            var chapter = c.Systems.GetComponent<DemoLevelBootstrap>();
            UnityEventTools.AddStringPersistentListener(door.onClick, chapter.LoadScene, "Level_02_ClockTower");

            var entry = c.Anchor(hall, "接缝 · 脚边入口", new Vector2(-255, -82), 0, Gold);
            var straightDock = c.Anchor(hall, "接缝 · 封死窗台", new Vector2(-25, -82), 0, Blue);
            var towerDock = c.Anchor(hall, "接缝 · 校徽侧门", new Vector2(-25, 18), 90, Green);
            Caption(hall, "脚边入口", .25f,.29f,.43f,.36f);
            Caption(hall, "封死窗台", .43f,.29f,.57f,.36f);
            Caption(hall, "校徽侧门 ↰", .43f,.52f,.61f,.59f);
            var exits = new[] { Destination(straightDock, window), Destination(towerDock, side) };
            c.PassageTarget(hall, straight, passage, entry, exits, new Vector2(115, 0), 0);
            c.PassageTarget(hall, elbow, passage, entry, exits, new Vector2(115, 100), 90);
            nav.initialView = classroom;
            nav.views = new[] { classroom, hall, landing, straightOld, elbowOld, inside, window, side };
        }

        private static void BuildTower(Context c)
        {
            c.LimitOriginalReactions();
            var nav = c.Navigator("检修路线视角");
            var tower = c.View("钟楼 · 主机室", "先操作原有机构，或到维修断口练习让一张短廊接通两处。", Blue);
            c.OriginalContent.SetParent(tower.transform, false);
            c.RestrictExistingTargets(tower);
            Stretch((RectTransform)c.OriginalContent, .04f,.16f,.96f,.79f);
            var breakView = c.View("维修断口", "过去 · 布局 A 拓印。现在 · 布局 B 使用「钟楼短廊」，接向维修平台。", Blue);
            var passageInside = c.View("短廊 · 第一处落位", "这次拼接能把你带到维修平台。", Green);
            var platform = c.View("维修平台", "转动轮柄，下方的检修口会打开。", Gold);
            var hatch = c.View("下方检修口", "从这里再次使用同一张短廊，接到去天台的楼梯。", Blue);
            var secondInside = c.View("短廊 · 第二处落位", "同一段路在这里变成了去天台的通道。", Green);
            var stairs = c.View("天台楼梯", "短廊尽头的楼梯通向天台。", Green);
            Link(tower, "去维修断口", breakView, nav, .66f,.04f,.96f,.14f);
            Link(breakView, "回主机室", tower, nav, .04f,.05f,.25f,.16f);
            Link(platform, "回维修断口", breakView, nav, .04f,.05f,.29f,.16f);
            Link(hatch, "回维修平台", platform, nav, .04f,.05f,.29f,.16f);
            var shortPage = Page("PAGE_SPATIAL_SERVICE", "钟楼短廊", "同一段短廊能在不同位置接通。", "先接维修平台，再接检修口与天台楼梯。", Green);
            var layout = c.Systems.GetComponent<LayoutSwitchController>();
            var source = PanelFor(breakView.transform, "过去 · 布局 A", .16f,.44f,.48f,.68f);
            var sourceLayout = PanelFor(source.transform, "布局 A 可拓印", 0,0,1,1);
            c.Rub(sourceLayout, shortPage, 0,0,1,1, layout, true);
            layout.layoutAObjects = new[] { sourceLayout };
            Ref(layout, "label", Caption(c.Background.gameObject, "布局 A", .71f,.81f,.92f,.86f));
            c.AddTimeObjects(past: new[] { source });

            var first = c.Passage(nav, breakView, passageInside, null, "进入第一处短廊");
            var firstEntry = c.Anchor(breakView, "接缝 · 断口", new Vector2(-200,-40), 0, Gold);
            var platformDock = c.Anchor(breakView, "接缝 · 维修平台", new Vector2(30,-40), 0, Green);
            Caption(breakView, "断口 → 维修平台", .37f,.35f,.65f,.42f);
            var firstTarget = c.PassageTarget(breakView, shortPage, first, firstEntry,
                new[] { Destination(platformDock, platform) }, new Vector2(115,0), 0);
            firstTarget.requiredLayout = layout;
            firstTarget.requireLayoutA = false;
            first.allowUnconnected = false;

            var gate = c.Puzzle("SPATIAL_HATCH");
            var wheel = Button(platform, "转动轮柄，打开检修口", .34f,.45f,.66f,.59f, Gold);
            var hatchDoor = Link(platform, "下到检修口并回收短廊", hatch, nav, .63f,.12f,.94f,.25f);
            hatchDoor.gameObject.SetActive(false);
            UnityEventTools.AddPersistentListener(wheel.onClick, gate.Complete);
            UnityEventTools.AddBoolPersistentListener(gate.OnCompleted, hatchDoor.gameObject.SetActive, true);
            UnityEventTools.AddPersistentListener(hatchDoor.onClick, first.Recover);

            var second = c.Passage(nav, hatch, secondInside, null, "进入第二处短廊");
            second.allowUnconnected = false;
            var hatchEntry = c.Anchor(hatch, "接缝 · 检修口", new Vector2(-135,25), 12, Gold);
            var direction = Quaternion.Euler(0,0,12) * new Vector3(230,0);
            var stairsDock = c.Anchor(hatch, "接缝 · 天台楼梯", new Vector2(-135,25) + (Vector2)direction, 12, Green);
            Caption(hatch, "检修口 → 天台楼梯", .37f,.39f,.65f,.46f);
            c.PassageTarget(hatch, shortPage, second, hatchEntry,
                new[] { Destination(stairsDock, stairs) }, new Vector2(115,0), 0);
            var toRoof = Button(stairs, "登上天台", .60f,.16f,.94f,.30f, Green);
            UnityEventTools.AddStringPersistentListener(toRoof.onClick, c.Systems.GetComponent<DemoLevelBootstrap>().LoadScene, "Level_03_Rooftop");
            nav.initialView = tower;
            nav.views = new[] { tower, breakView, passageInside, platform, hatch, secondInside, stairs };
        }

        private static void BuildRooftop(Context c)
        {
            c.OriginalContent.gameObject.SetActive(false);
            c.Systems.GetComponent<PhotoCompareTrigger>().enabled = false;
            c.ClearBookSlots();
            var nav = c.Navigator("跨时间接力");
            var roof = c.View("最后的天台", "两处旧迹：门框，以及指向出口的扶手影子。", Blue);
            var observation = c.View("扶手尽头 · 观察位", "从步道尽头回望，照片里的扶手和安全门同时进入视野。", Green);
            var pathInside = c.View("接出的护栏步道", "沿护栏走到尽头，可以回望整个天台。", Green);
            nav.initialView = roof;
            nav.views = new[] { roof, observation, pathInside };
            Link(observation, "回到天台", roof, nav, .05f,.05f,.27f,.16f);

            var relay = nav.gameObject.AddComponent<RooftopRelay>();
            relay.photoRead = c.Puzzle("RELAY_PHOTO");
            relay.escapeComplete = c.Puzzle("RELAY_ESCAPE");
            relay.inventory = c.Inventory;
            relay.timeState = c.TimeState;
            relay.gameMode = c.Mode;
            relay.book = c.Book;
            relay.placement = c.Placement;
            var guide = c.Canvas.Find("PlacementTargetGuide");
            Ref(c.Placement, "positionIndicator", guide.GetComponent<Image>());
            Ref(c.Placement, "directionIndicator", guide.Find("AlignmentMark").GetComponent<Image>());
            relay.objective = c.Canvas.Find("HUD_Header/Objective").GetComponentInChildren<Text>();
            relay.clockLabel = Caption(roof, "", .79f,.73f,.96f,.82f, 34);
            var bell = nav.gameObject.AddComponent<AudioSource>();
            bell.clip = BellClip();
            bell.playOnAwake = false;
            bell.volume = .5f;
            UnityEventTools.AddPersistentListener(relay.onBell, bell.Play);

            var past = PanelFor(roof.transform, "过去 · 事故前", 0,0,1,1);
            var present = PanelFor(roof.transform, "现在 · 现场", 0,0,1,1);
            c.AddTimeObjects(present: new[] { present }, past: new[] { past });
            relay.collectGate = PanelFor(past.transform, "照片读完后开放的布局", 0,0,1,1);
            relay.collectGate.SetActive(false);
            var a = PanelFor(relay.collectGate.transform, "布局 A · 门框完整", 0,0,1,1);
            var b = PanelFor(relay.collectGate.transform, "布局 B · 护栏移开", 0,0,1,1);
            relay.layout = nav.gameObject.AddComponent<LayoutSwitchController>();
            relay.layout.Configure(a,b,c.Mode,Caption(roof, "布局 A", .06f,.73f,.23f,.81f));

            relay.doorPage = Page("PAGE_RELAY_DOOR", "完整门框拓片", "照片里的门轴在外侧。门扇应该朝外推开。", "在过去的布局 B 放回门框。确认后开始计时。", Gold);
            relay.escapePage = Page("PAGE_RELAY_SIGN", "逃生指示拓片", "护栏下面的方向标，沿扶手指向出口。", "门向外打开后，回到现在。对准露出的箭头位置。", Green);
            var walkway = Page("PAGE_ROOF_WALKWAY", "旧护栏步道", "带转角的护栏，从边缘接向远处观察位。", "在现在的天台边缘接出一段步道，进去看照片反光。", Blue);
            c.Rub(a, relay.doorPage, .12f,.42f,.34f,.56f, relay.layout, true);
            c.Rub(b, relay.escapePage, .09f,.33f,.37f,.45f, relay.layout);
            c.Rub(b, walkway, .67f,.24f,.93f,.38f, relay.layout);

            relay.notes = Caption(roof, "旧照片笔记：安全门向外开／扶手影子朝右上方出口", .20f,.16f,.81f,.24f).transform.parent.gameObject;
            relay.notes.SetActive(false);
            relay.closedDoor = Caption(roof, "安全门关闭 ｜ 门扇挡住指示牌", .25f,.52f,.55f,.64f).transform.parent.gameObject;
            relay.openDoor = Caption(roof, "安全门向外打开 ↗", .22f,.52f,.49f,.64f).transform.parent.gameObject;
            relay.closedDoor.GetComponent<Image>().color = Ink;
            relay.openDoor.GetComponent<Image>().color = Green;
            relay.openDoor.SetActive(false);
            relay.doorPlacementGate = PanelFor(b.transform, "门框可放置条件", 0,0,1,1);
            relay.doorPlacementGate.GetComponent<Image>().raycastTarget = false;
            relay.doorPlacementGate.SetActive(false);
            relay.escapePlacementGate = PanelFor(present.transform, "门后露出的指示锚点", 0,0,1,1);
            relay.escapePlacementGate.GetComponent<Image>().raycastTarget = false;
            relay.escapePlacementGate.SetActive(false);
            var doorAnchor = c.Anchor(relay.doorPlacementGate, "门框锚点", new Vector2(-155, 95), -12, Gold);
            var signAnchor = c.Anchor(relay.escapePlacementGate, "逃生指示锚点", new Vector2(235,102), 18, Green);
            Caption(relay.escapePlacementGate, "露出的指示牌 ↗", .62f,.65f,.84f,.72f);
            var doorTarget = c.Target(relay.doorPage, doorAnchor, relay.doorPlacementGate, TimeState.Past, null);
            doorTarget.requiredLayout = relay.layout;
            doorTarget.requireLayoutA = false;
            doorTarget.positionTolerance = 23;
            doorTarget.angleTolerance = 5;
            var signTarget = c.Target(relay.escapePage, signAnchor, relay.escapePlacementGate, TimeState.Present, null);
            signTarget.positionTolerance = 15;
            signTarget.angleTolerance = 3;
            signTarget.startingAngleOffset = -23;
            UnityEventTools.AddPersistentListener(doorTarget.onPlaced, relay.StartRelay);
            UnityEventTools.AddPersistentListener(signTarget.onPlaced, relay.FinishRelay);

            var photo = AssetDatabase.LoadAssetAtPath<PageDefinition>($"{Root}/Data/OLD_PHOTO.asset");
            var photoAnchor = c.Anchor(present, "旧照片 · 门框主锚点", new Vector2(-108,42), -9, Gold);
            var photoTarget = c.Target(photo, photoAnchor, present, TimeState.Present, relay.photoRead, bookBinding: false);
            photoTarget.positionTolerance = 25;
            photoTarget.angleTolerance = 12;
            photoTarget.secondaryOffset = new Vector2(132,53);
            photoTarget.secondaryAnchor = c.SecondaryAnchor(present, photoAnchor, photoTarget.secondaryOffset);
            photoTarget.secondaryTolerance = 13;
            c.MarkPreview(photoTarget, "照片 · 门框与扶手影子", photoTarget.secondaryOffset);
            var photoInput = nav.gameObject.AddComponent<PhotoCompareTrigger>();
            photoInput.gameMode = c.Mode;
            photoInput.placement = c.Placement;
            photoInput.photo = photo;
            photoInput.target = photoTarget;
            photoInput.unlocked = true;
            photoInput.requiredView = present;
            var photoButton = Button(present, "R 查看旧照片", .06f,.06f,.30f,.18f, Gold);
            UnityEventTools.AddPersistentListener(photoButton.onClick, photoInput.Begin);
            UnityEventTools.AddPersistentListener(relay.photoRead.OnCompleted, relay.Refresh);

            relay.endingHighlights = new[]
            {
                Caption(roof, "门向外打开", .10f,.52f,.36f,.62f, 32).transform.parent.gameObject,
                Caption(roof, "指示显露 ↗", .40f,.43f,.63f,.53f, 32).transform.parent.gameObject,
                Caption(roof, "山药抵达安全区", .65f,.34f,.94f,.44f, 32).transform.parent.gameObject
            };
            foreach (var item in relay.endingHighlights) item.SetActive(false);
            relay.reflection = Caption(roof, "照片反光里，成年山药认出了自己。山茶当年把她推向了安全出口。", .18f,.04f,.83f,.15f, 26).transform.parent.gameObject;
            relay.reflection.SetActive(false);

            var passage = c.Passage(nav, roof, pathInside, null, "走上护栏步道");
            passage.allowUnconnected = false;
            var pathEntry = c.Anchor(present, "接缝 · 天台边缘", new Vector2(-140,-187), 0, Gold);
            var obsSeam = c.Anchor(present, "接缝 · 观察位", new Vector2(90,-87), 90, Green);
            var walkwayGate = PanelFor(present.transform, "接力完成后开放的步道", 0,0,1,1);
            walkwayGate.GetComponent<Image>().raycastTarget = false;
            walkwayGate.SetActive(false);
            UnityEventTools.AddBoolPersistentListener(relay.escapeComplete.OnCompleted, walkwayGate.SetActive, true);
            var walkwayTarget = c.PassageTarget(walkwayGate, walkway, passage, pathEntry,
                new[] { Destination(obsSeam, observation) }, new Vector2(115,100), 90);
            walkwayTarget.inactiveViewHint = "先完成限时接力。缺逃生指示拓片时，关闭画册，到过去的布局 B 点击「拓印 · 逃生指示拓片」。接力成功后，在现在摆放旧护栏步道。";
            var reflectionPuzzle = c.Puzzle("ROOF_WALKWAY_REFLECTION");
            var obsAnchor = c.Anchor(observation, "观察位 · 照片锚点", new Vector2(190,65), 13, Gold);
            var observe = c.Target(photo, obsAnchor, observation, TimeState.Present, reflectionPuzzle, bookBinding: false);
            observe.secondaryOffset = new Vector2(132,53);
            observe.secondaryAnchor = c.SecondaryAnchor(observation, obsAnchor, observe.secondaryOffset);
            c.MarkPreview(observe, "观察位照片 · 对照标记", observe.secondaryOffset);
            var extraPhoto = nav.gameObject.AddComponent<PhotoCompareTrigger>();
            extraPhoto.gameMode = c.Mode;
            extraPhoto.placement = c.Placement;
            extraPhoto.photo = photo;
            extraPhoto.target = observe;
            extraPhoto.unlocked = true;
            extraPhoto.requiredView = observation;
            var extraButton = Button(observation, "R 从新位置对照照片", .63f,.09f,.95f,.21f, Gold);
            UnityEventTools.AddPersistentListener(extraButton.onClick, extraPhoto.Begin);
            var reveal = Caption(observation, "扶手指向安全出口。山茶把山药推过门槛，自己留在门的另一边。", .16f,.25f,.84f,.38f, 30).transform.parent.gameObject;
            reveal.SetActive(false);
            UnityEventTools.AddBoolPersistentListener(reflectionPuzzle.OnCompleted, reveal.SetActive, true);
        }

        private static PassageDestination Destination(RectTransform seam, GameObject view) =>
            new PassageDestination { seam = seam, view = view };

        private static GameObject PanelFor(Transform parent, string name, float x1, float y1, float x2, float y2) =>
            DemoUI.Panel(parent, name, Color.clear, new Vector2(x1,y1), new Vector2(x2,y2), Vector2.zero, Vector2.zero);

        private static Text Caption(GameObject parent, string text, float x1, float y1, float x2, float y2, int size = 24)
        {
            var frame = PanelFor(parent.transform, text, x1,y1,x2,y2);
            frame.GetComponent<Image>().raycastTarget = false;
            var label = DemoUI.CreateText(frame.transform, text, size, TextAnchor.MiddleCenter, Paper);
            label.raycastTarget = false;
            return label;
        }

        private static Button Button(GameObject parent, string text, float x1, float y1, float x2, float y2, Color color)
        {
            var button = DemoUI.CreateButton(parent.transform, text, color);
            Stretch((RectTransform)button.transform, x1,y1,x2,y2);
            return button;
        }

        private static Button Link(GameObject parent, string text, GameObject next, SpatialViewNavigator nav,
            float x1, float y1, float x2, float y2)
        {
            var button = Button(parent, text, x1,y1,x2,y2, Blue);
            UnityEventTools.AddObjectPersistentListener<GameObject>(button.onClick, nav.Enter, next);
            return button;
        }

        private static void Stretch(RectTransform rect, float x1, float y1, float x2, float y2)
        {
            rect.anchorMin = new Vector2(x1,y1);
            rect.anchorMax = new Vector2(x2,y2);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static PageDefinition Page(string id, string title, string description, string hint, Color color)
        {
            var path = $"{Root}/Data/{id}.asset";
            var page = AssetDatabase.LoadAssetAtPath<PageDefinition>(path);
            if (page != null) return page;
            page = ScriptableObject.CreateInstance<PageDefinition>();
            page.pageId = id;
            page.displayName = title;
            page.description = description;
            page.usageHint = hint;
            page.category = PageCategory.Scene;
            page.fallbackColor = color;
            AssetDatabase.CreateAsset(page, path);
            return page;
        }

        private static AudioClip BellClip()
        {
            const string path = Root + "/Data/RelayBell.wav";
            var existing = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (existing != null) return existing;
            const int rate = 22050;
            const int samples = rate * 2;
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(new[] { 'R','I','F','F' });
                writer.Write(36 + samples * 2);
                writer.Write(new[] { 'W','A','V','E','f','m','t',' ' });
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(new[] { 'd','a','t','a' });
                writer.Write(samples * 2);
                for (int i = 0; i < samples; i++)
                {
                    double t = (double)i / rate;
                    double tone = Math.Sin(2 * Math.PI * 440 * t) * Math.Exp(-3 * t)
                        + .35 * Math.Sin(2 * Math.PI * 1070 * t) * Math.Exp(-6 * t);
                    writer.Write((short)(14500 * Math.Min(1, t * 180) * tone));
                }
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static void Ref(UnityEngine.Object owner, string field, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(owner);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Append(SerializedProperty array, UnityEngine.Object item)
        {
            int index = array.arraySize;
            array.arraySize++;
            array.GetArrayElementAtIndex(index).objectReferenceValue = item;
        }

        private sealed class Context
        {
            public readonly Transform Systems;
            public readonly Transform Canvas;
            public readonly Transform Background;
            public readonly Transform OriginalContent;
            public BookController Book => Systems.GetComponent<BookController>();
            public PageInventory Inventory => Systems.GetComponent<PageInventory>();
            public TimeStateController TimeState => Systems.GetComponent<TimeStateController>();
            public GameModeController Mode => Systems.GetComponent<GameModeController>();
            public PagePlacementController Placement => Canvas.Find("PlacedPage").GetComponent<PagePlacementController>();

            public Context(Scene scene)
            {
                var roots = scene.GetRootGameObjects();
                Canvas = roots.Single(go => go.name == "UI_Root").transform;
                Systems = roots.Single(go => go.name == "LevelRoot").transform;
                Background = Canvas.Find("SceneBackground");
                OriginalContent = Background.Find("SceneContent");
            }

            public SpatialViewNavigator Navigator(string name)
            {
                var root = new GameObject(name);
                root.transform.SetParent(Systems, false);
                var nav = root.AddComponent<SpatialViewNavigator>();
                nav.gameMode = Mode;
                return nav;
            }

            public GameObject View(string name, string hint, Color color)
            {
                var view = DemoUI.Panel(Background, name, new Color(color.r,color.g,color.b,.36f),
                    new Vector2(.03f,.11f), new Vector2(.97f,.88f), Vector2.zero, Vector2.zero);
                Caption(view, name, .04f,.86f,.96f,.98f, 38);
                Caption(view, hint, .04f,.78f,.96f,.88f, 24);
                view.SetActive(Background.childCount == 2);
                return view;
            }

            public PuzzleState Puzzle(string id)
            {
                var root = new GameObject("PUZ_" + id);
                root.transform.SetParent(Systems, false);
                var puzzle = root.AddComponent<PuzzleState>();
                puzzle.Configure(id);
                var serialized = new SerializedObject(Systems.GetComponent<DemoLevelBootstrap>());
                Append(serialized.FindProperty("puzzleStates"), puzzle);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return puzzle;
            }

            public void RestrictExistingTargets(GameObject view)
            {
                foreach (var target in Canvas.GetComponentsInChildren<PlacementTarget>(true))
                    target.requiredView = view;
            }

            public void LimitOriginalReactions()
            {
                var data = new SerializedObject(Inventory);
                var pages = data.FindProperty("reactionPages");
                foreach (var item in Inventory.KnownPages) Append(pages, item);
                data.ApplyModifiedPropertiesWithoutUndo();
            }

            public void Rub(GameObject parent, PageDefinition page, float x1, float y1, float x2, float y2,
                LayoutSwitchController layout, bool useA = false)
            {
                var button = Button(parent, $"拓印 · {page.displayName}", x1,y1,x2,y2, Gold);
                var target = button.gameObject.AddComponent<RubbingTarget>();
                target.rewardPage = page;
                target.timeController = TimeState;
                target.controller = Canvas.Find("RubbingPanel").GetComponent<RubbingController>();
                target.requiredLayout = layout;
                target.requireLayoutA = useA;
                target.holdDuration = .68f;
                target.releaseWindow = .45f;
                UnityEventTools.AddPersistentListener(button.onClick, target.Begin);
                AddBookSlot(page);
            }

            public void AddTimeObjects(GameObject[] present = null, GameObject[] past = null)
            {
                var data = new SerializedObject(TimeState);
                foreach (var item in present ?? Array.Empty<GameObject>()) Append(data.FindProperty("presentObjects"), item);
                foreach (var item in past ?? Array.Empty<GameObject>()) Append(data.FindProperty("pastObjects"), item);
                data.ApplyModifiedPropertiesWithoutUndo();
            }

            public void ClearBookSlots()
            {
                var serialized = new SerializedObject(Book);
                var slots = serialized.FindProperty("slots");
                for (int i = 0; i < slots.arraySize; i++)
                    ((BookPageSlot)slots.GetArrayElementAtIndex(i).objectReferenceValue).gameObject.SetActive(false);
                slots.ClearArray();
                serialized.FindProperty("bindings").ClearArray();
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            private void AddBookSlot(PageDefinition page)
            {
                var list = Canvas.Find("BookPanel/PageList");
                var button = DemoUI.CreateButton(list, page.displayName, page.fallbackColor);
                var slot = button.gameObject.AddComponent<BookPageSlot>();
                slot.page = page;
                slot.button = button;
                slot.book = Book;
                slot.lockedVisual = DemoUI.Panel(button.transform, "Locked", Ink, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                DemoUI.CreateText(slot.lockedVisual.transform, "未获得", 18, TextAnchor.MiddleCenter, Paper);
                UnityEventTools.AddPersistentListener(button.onClick, slot.Select);
                var serialized = new SerializedObject(Book);
                Append(serialized.FindProperty("slots"), slot);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var inventoryData = new SerializedObject(Inventory);
                Append(inventoryData.FindProperty("knownPages"), page);
                inventoryData.ApplyModifiedPropertiesWithoutUndo();
            }

            public RectTransform Anchor(GameObject parent, string name, Vector2 position, float angle, Color color)
            {
                var node = DemoUI.Panel(parent.transform, name, color, new Vector2(.5f,.5f),
                    new Vector2(.5f,.5f), Vector2.zero, Vector2.zero);
                var rect = (RectTransform)node.transform;
                rect.sizeDelta = new Vector2(38, 10);
                rect.anchoredPosition = position;
                rect.localRotation = Quaternion.Euler(0,0,angle);
                node.GetComponent<Image>().raycastTarget = false;
                return rect;
            }

            public RectTransform SecondaryAnchor(GameObject parent, RectTransform main, Vector2 offset)
            {
                var adjusted = (Vector2)(main.localRotation * offset);
                return Anchor(parent, "扶手影子 · 次锚点", main.anchoredPosition + adjusted, main.localEulerAngles.z, Green);
            }

            private void Bind(PageDefinition page, PlacementTarget target)
            {
                var data = new SerializedObject(Book);
                var array = data.FindProperty("bindings");
                int index = array.arraySize;
                array.arraySize++;
                var entry = array.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("page").objectReferenceValue = page;
                entry.FindPropertyRelative("target").objectReferenceValue = target;
                data.ApplyModifiedPropertiesWithoutUndo();
            }

            public PlacementTarget Target(PageDefinition page, RectTransform anchor, GameObject view,
                TimeState time, PuzzleState state, bool bookBinding = true)
            {
                var target = anchor.gameObject.AddComponent<PlacementTarget>();
                target.requiredPageId = page.pageId;
                target.targetAnchor = anchor;
                target.puzzleState = state;
                target.requiredView = view;
                target.requireTimeState = true;
                target.requiredTime = time;
                if (bookBinding) Bind(page, target);
                return target;
            }

            public SpatialPassage Passage(SpatialViewNavigator nav, GameObject origin, GameObject inside, GameObject blocked, string text)
            {
                var root = new GameObject("通行 · " + origin.name);
                root.transform.SetParent(nav.transform, false);
                var passage = root.AddComponent<SpatialPassage>();
                passage.navigator = nav;
                passage.timeState = TimeState;
                passage.origin = origin;
                passage.inside = inside;
                passage.blockedView = blocked;
                var entrance = Button(origin, text, .33f,.05f,.68f,.17f, Green);
                entrance.gameObject.SetActive(false);
                passage.entranceHotspot = entrance.gameObject;
                UnityEventTools.AddPersistentListener(entrance.onClick, passage.Enter);
                var back = Button(inside, "回到接缝入口", .05f,.08f,.29f,.21f, Blue);
                UnityEventTools.AddPersistentListener(back.onClick, passage.Leave);
                var walk = Button(inside, "走到连廊尽头", .63f,.32f,.93f,.48f, Green);
                UnityEventTools.AddPersistentListener(walk.onClick, passage.WalkToEnd);
                var recover = Button(inside, "收回拓片并重摆", .34f,.08f,.63f,.21f, Gold);
                UnityEventTools.AddPersistentListener(recover.onClick, passage.Leave);
                UnityEventTools.AddPersistentListener(recover.onClick, passage.Recover);
                return passage;
            }

            public PassagePlacementTarget PassageTarget(GameObject view, PageDefinition page, SpatialPassage passage,
                RectTransform entry, PassageDestination[] exits, Vector2 exitOffset, float exitAngle)
            {
                var anchor = Anchor(view, "摆放参考 · " + page.displayName,
                    entry.anchoredPosition + (Vector2)(entry.localRotation * new Vector2(115,0)), entry.localEulerAngles.z, Ink);
                anchor.GetComponent<Image>().enabled = false;
                var target = anchor.gameObject.AddComponent<PassagePlacementTarget>();
                target.requiredPageId = page.pageId;
                target.targetAnchor = anchor;
                target.requiredView = view;
                target.requireTimeState = true;
                target.requiredTime = MemoryPaint.TimeState.Present;
                target.reusable = true;
                target.entrySeam = entry;
                target.exitOffset = exitOffset;
                target.exitAngle = exitAngle;
                target.positionTolerance = 48;
                target.angleTolerance = 16;
                target.passage = passage;
                target.destinations = exits;
                Bind(page, target);
                MarkPreview(target, "册页轮廓 · " + page.displayName, exitOffset, true);
                return target;
            }

            public void MarkPreview(PlacementTarget target, string name, Vector2 exitOffset, bool corridor = false)
            {
                var root = PanelFor(Canvas.Find("PlacedPage"), name, 0,0,1,1);
                root.GetComponent<Image>().raycastTarget = false;
                target.previewVisual = root;
                if (corridor)
                {
                    Stroke(root, "廊身", new Vector2(-115,0), new Vector2(exitOffset.x, 0), 22, Paper);
                    if (!Mathf.Approximately(exitOffset.y, 0))
                        Stroke(root, "转角", new Vector2(exitOffset.x,0), exitOffset, 22, Paper);
                    Stroke(root, "入口端", new Vector2(-115,-18), new Vector2(-115,18), 8, Gold);
                }
                Stroke(root, "第二处对照标记", exitOffset + Vector2.left * 17, exitOffset + Vector2.right * 17, 8, Green);
                root.SetActive(false);
            }

            private static void Stroke(GameObject parent, string name, Vector2 from, Vector2 to, float width, Color color)
            {
                Vector2 edge = to - from;
                var node = DemoUI.Panel(parent.transform, name, color, new Vector2(.5f,.5f),
                    new Vector2(.5f,.5f), Vector2.zero, Vector2.zero);
                var rect = (RectTransform)node.transform;
                rect.sizeDelta = new Vector2(edge.magnitude, width);
                rect.anchoredPosition = (from + to) * .5f;
                rect.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(edge.y,edge.x) * Mathf.Rad2Deg);
                node.GetComponent<Image>().raycastTarget = false;
            }
        }
    }
}
