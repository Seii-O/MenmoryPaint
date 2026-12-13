using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MemoryPaint.Editor
{
    public static class SpatialChapterSmokeTest
    {
        [MenuItem("Memory Paint/Test Spatial Chapters (Play Mode)")]
        public static void Run()
        {
            if (!EditorApplication.isPlaying || GameProgressManager.Instance == null)
            {
                Debug.LogWarning("Enter Play Mode in a Memory Paint chapter before running the spatial chapter check.");
                return;
            }
            GameProgressManager.Instance.StartCoroutine(Verify());
        }

        private static IEnumerator Verify()
        {
            SceneManager.LoadScene("Level_01_Classroom");
            yield return null;
            yield return null;
            var nav = SceneComponents<SpatialViewNavigator>().Single();
            var rub = SceneComponents<RubbingTarget>().Where(item => item.rewardPage.pageId.StartsWith("PAGE_SPATIAL_")).ToArray();
            var time = SceneComponents<TimeStateController>().Single();
            var inventory = SceneComponents<PageInventory>().Single();
            VerifyBlackboardPreview();
            nav.Enter(View(nav, "三楼断廊"));
            time.SetState(TimeState.Past);
            Click("走进完整的旧走廊");
            Require(nav.CurrentView == View(nav, "旧直廊"), "Past hallway link");
            foreach (var source in rub) inventory.Acquire(source.rewardPage);
            Require(time.CurrentState == TimeState.Past, "Taking a spatial page should preserve the current time");
            Click("回走廊");
            time.SetState(TimeState.Present);
            var straight = PassageTarget("PAGE_SPATIAL_STRAIGHT");
            var straightPage = rub.Single(item => item.rewardPage.pageId == straight.requiredPageId).rewardPage;
            Submit(straight, straightPage);
            Click("进入拼出的连廊");
            Click("走到连廊尽头");
            Require(nav.CurrentView == View(nav, "封死的窗台"), "Straight route should reach blocked window");
            Click("原路退回");
            Require(straight.installedArt.gameObject.activeInHierarchy, "Returning from the window should keep the straight rubbing");
            var elbow = PassageTarget("PAGE_SPATIAL_ELBOW");
            Submit(elbow, rub.Single(item => item.rewardPage.pageId == elbow.requiredPageId).rewardPage);
            Require(straight.installedArt.gameObject.activeInHierarchy && elbow.installedArt.gameObject.activeInHierarchy,
                "Both classroom rubbings should remain installed");
            Submit(straight, straightPage);
            time.SetState(TimeState.Past);
            Require(!straight.installedArt.gameObject.activeInHierarchy && !elbow.installedArt.gameObject.activeInHierarchy,
                "Both classroom rubbings should be hidden in the past");
            time.SetState(TimeState.Present);
            Require(straight.installedArt.gameObject.activeInHierarchy && elbow.installedArt.gameObject.activeInHierarchy,
                "Both classroom rubbings should return when switching back to the present");
            Click("进入拼出的连廊");
            Click("走到连廊尽头");
            Require(nav.CurrentView == View(nav, "钟楼侧门"), "Corner route should reach side door");
            Click("推门进入钟楼");
            yield return null;
            yield return null;

            nav = SceneComponents<SpatialViewNavigator>().Single();
            var clockLayout = SceneComponents<LayoutSwitchController>().Single();
            inventory = SceneComponents<PageInventory>().Single();
            var shortPage = SceneComponents<RubbingTarget>().Single(item => item.rewardPage.pageId == "PAGE_SPATIAL_SERVICE").rewardPage;
            inventory.Acquire(shortPage);
            Click("去维修断口");
            var targets = SceneComponents<PassagePlacementTarget>();
            Require(!targets.Any(item => item.IsAvailable), "First tower socket must require layout B");
            clockLayout.Toggle();
            Submit(targets.Single(item => item.IsAvailable), shortPage);
            Click("进入第一处短廊");
            Click("走到连廊尽头");
            Click("转动轮柄，打开检修口");
            Click("下到检修口并回收短廊");
            Require(inventory.Has(shortPage), "Recovered page must stay in inventory");
            Submit(targets.Single(item => item.IsAvailable), shortPage);
            Click("进入第二处短廊");
            Click("走到连廊尽头");
            Click("登上天台");
            yield return null;
            yield return null;

            var relay = SceneComponents<RooftopRelay>().Single();
            var photo = SceneComponents<PhotoCompareTrigger>().Single(item => item.target.puzzleState == relay.photoRead);
            var photoPreview = (RectTransform)relay.placement.transform;
            photoPreview.SetPositionAndRotation(photo.target.targetAnchor.position,
                photo.target.targetAnchor.rotation * Quaternion.Euler(0,0,10));
            Require(!photo.target.Check(photo.photo, photoPreview, TimeState.Present), "Photo shadow must match the second seam");
            Submit(photo.target, photo.photo);
            Require(relay.photoRead.IsCompleted && relay.notes.activeSelf, "Photo notes");
            relay.timeState.SetState(TimeState.Past);
            relay.inventory.Acquire(relay.doorPage);
            relay.inventory.Acquire(relay.escapePage);
            relay.layout.SetLayout(false);
            var door = Target(relay.doorPage.pageId);
            var sign = Target(relay.escapePage.pageId);
            float limit = relay.timeLimit;
            relay.timeLimit = .25f;
            Submit(door, relay.doorPage);
            Require(relay.IsWindowOpen && relay.openDoor.activeSelf && !door.IsAvailable, "Clock must start on door submit");
            relay.timeState.Toggle();
            relay.placement.Begin(relay.escapePage, sign);
            yield return new WaitForSecondsRealtime(.45f);
            Require(!relay.IsWindowOpen && !relay.placement.IsActive && relay.closedDoor.activeSelf
                && relay.timeState.CurrentState == TimeState.Past && !relay.layout.IsA
                && relay.inventory.Has(relay.doorPage) && relay.inventory.Has(relay.escapePage)
                && relay.photoRead.IsCompleted && !relay.escapeComplete.IsCompleted, "Timeout must reset only the attempt");
            relay.timeLimit = limit;
            Submit(door, relay.doorPage);
            relay.timeState.Toggle();
            relay.book.Open();
            relay.book.ConfirmSelection();
            Require(relay.placement.IsActive, "The escape page should be preselected after the bell");
            photoPreview.SetPositionAndRotation(sign.Anchor.position, sign.Anchor.rotation);
            relay.placement.Confirm();
            Require(relay.escapeComplete.IsCompleted && !relay.IsWindowOpen, "Second attempt should finish");
            yield return new WaitForSecondsRealtime(relay.endingHighlights.Length * relay.highlightInterval + .25f);
            Require(relay.endingHighlights.All(item => item.activeSelf) && relay.reflection.activeSelf, "Ending should reveal all three stages");
            var walkway = SceneComponents<RubbingTarget>().Single(item => item.rewardPage.pageId == "PAGE_ROOF_WALKWAY");
            relay.inventory.Acquire(walkway.rewardPage);
            Submit(PassageTarget(walkway.rewardPage.pageId), walkway.rewardPage);
            Click("走上护栏步道");
            Click("走到连廊尽头");
            nav = SceneComponents<SpatialViewNavigator>().Single();
            Require(nav.CurrentView == View(nav, "扶手尽头 · 观察位"), "Rooftop walkway observation");
            Debug.Log("Spatial chapters verification passed: classroom routes, tower reuse, rooftop timeout and retry.");
        }

        private static T[] SceneComponents<T>() where T : Component => SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
        private static GameObject View(SpatialViewNavigator nav, string name) => nav.views.Single(view => view.name == name);
        private static PlacementTarget Target(string id) => SceneComponents<PlacementTarget>().Single(target => target.requiredPageId == id);
        private static PassagePlacementTarget PassageTarget(string id) =>
            SceneComponents<PassagePlacementTarget>().Single(target => target.requiredPageId == id);

        private static void VerifyBlackboardPreview()
        {
            var target = Target("PAGE_CLASSROOM_BLACKBOARD");
            if (target.IsCompleted) return;
            var page = SceneComponents<RubbingTarget>().Single(source => source.rewardPage.pageId == target.requiredPageId).rewardPage;
            var placer = SceneComponents<PagePlacementController>().Single();
            var preview = placer.GetComponent<PlacementPreviewImage>();
            Require(preview != null && preview.sprite == null, "Shared preview begins without a scene sprite");
            var wrongPage = SceneComponents<RubbingTarget>().First(source => source.rewardPage.category == PageCategory.Passage).rewardPage;
            placer.Begin(wrongPage, target);
            Require(!placer.IsActive, "Blackboard must reject a passage page");
            placer.Begin(page, target);
            Require(placer.IsActive, "Blackboard preview opens in the classroom");
            var guide = SceneComponents<Image>().Single(image => image.name == "PlacementTargetGuide");
            Require(preview.sprite == target.sceneArtwork.sprite
                && guide.sprite != target.sceneArtwork.sprite && !target.sceneArtwork.gameObject.activeInHierarchy,
                "Only the moving preview should show the blackboard before submission");
            Require(!placer.GetComponentsInChildren<Image>().Any(image => image.name.StartsWith("册页轮廓")),
                "Unused rubbing art must stay hidden while another page is placed");
            placer.Cancel();
            Require(preview.sprite == null, "Shared preview clears the sprite when it closes");
        }

        private static void Click(string caption)
        {
            var button = SceneComponents<Button>().Single(item => item.isActiveAndEnabled
                && item.GetComponentInChildren<Text>().text == caption);
            Require(button.interactable, caption);
            button.onClick.Invoke();
        }

        private static void Submit(PlacementTarget target, PageDefinition page)
        {
            var placer = SceneComponents<PagePlacementController>().Single();
            placer.Begin(page, target);
            Require(placer.IsActive, page.displayName);
            var item = (RectTransform)placer.transform;
            item.SetPositionAndRotation(target.Anchor.position, target.Anchor.rotation);
            Require(target.Check(page, item, SceneComponents<TimeStateController>().Single().CurrentState), target.name);
            placer.Confirm();
            Require(!placer.IsActive, target.name + " remained active");
        }

        private static void Require(bool condition, string step)
        {
            if (!condition) throw new InvalidOperationException("Spatial chapter check: " + step);
        }
    }
}
