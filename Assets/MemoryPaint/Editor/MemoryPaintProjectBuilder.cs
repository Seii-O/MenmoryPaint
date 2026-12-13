#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MemoryPaint.Editor
{
    public static class MemoryPaintProjectBuilder
    {
        private const string Root = "Assets/MemoryPaint";
        private const string Data = Root + "/Data";
        private const string Scenes = Root + "/Scenes";

        [MenuItem("Memory Paint/Build Complete Demo")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder(Root, "Data"); EnsureFolder(Root, "Scenes");

            var blackboard = Page("PAGE_CLASSROOM_BLACKBOARD", "黑板场景拓片", PageCategory.Scene, "保留过去黑板上的粉笔信息。", "在现在的黑板上进行时痕叠印。", new Color(.64f,.52f,.3f));
            var window = Page("PAGE_CLOCK_WINDOW", "窗框场景拓片", PageCategory.Scene, "完整观察窗与内部机关轮廓。", "对齐封闭窗户，建立局部时间窗口。", new Color(.42f,.62f,.65f));
            var key = Page("PAGE_CLOCK_KEY", "机械钥匙拓片", PageCategory.Object, "过去桌面上的机械钥匙轮廓。", "放入机械装置钥匙孔，使钥匙显形。", new Color(.72f,.58f,.25f));
            var memoryClock = Page("PAGE_MEMORY_CLOCK", "事故发生", PageCategory.Memory, "停止在 17:20 的钟表记录。", "用于记忆重组的第一段事件。", new Color(.56f,.45f,.3f));
            var memoryDoor = Page("PAGE_MEMORY_DOOR", "安全出口被打开", PageCategory.Memory, "安全门由内侧开启的痕迹。", "用于记忆重组的第二段事件。", new Color(.38f,.58f,.48f));
            var memoryTrace = Page("PAGE_MEMORY_TRACE", "一人被推向安全区域", PageCategory.Memory, "现场手印与移动痕迹。", "用于记忆重组的第三段事件。", new Color(.62f,.36f,.33f));
            var photo = Page("OLD_PHOTO", "天台旧照片", PageCategory.Memory, "山药与山茶毕业前的合影。", "在天台按 R 进行最终照片对照。", new Color(.68f,.62f,.5f));

            var classroom = Level("LEVEL_CLASSROOM", "第一关：遗失的教室", DemoLevelKind.Classroom,
                "切换到过去，拓印黑板痕迹。", new Color(.17f,.2f,.22f), new Color(.31f,.23f,.15f), new Color(.72f,.5f,.22f), blackboard);
            var tower = Level("LEVEL_CLOCK_TOWER", "第二关：错位的钟楼", DemoLevelKind.ClockTower,
                "从过去的观察窗开始，重建钟楼机关。", new Color(.12f,.19f,.21f), new Color(.29f,.23f,.14f), new Color(.3f,.68f,.66f), window, key);
            var rooftop = Level("LEVEL_ROOFTOP", "第三关：最后的天台", DemoLevelKind.Rooftop,
                "切换到过去，收集三张记忆拓片。", new Color(.16f,.17f,.24f), new Color(.3f,.2f,.2f), new Color(.72f,.45f,.48f), memoryClock, memoryDoor, memoryTrace, photo);

            BuildScene("Level_01_Classroom", classroom);
            BuildScene("Level_02_ClockTower", tower);
            BuildScene("Level_03_Rooftop", rooftop);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(Scenes + "/MainMenu.unity", true),
                new EditorBuildSettingsScene(Scenes + "/Level_01_Classroom.unity", true),
                new EditorBuildSettingsScene(Scenes + "/Level_02_ClockTower.unity", true),
                new EditorBuildSettingsScene(Scenes + "/Level_03_Rooftop.unity", true)
            };
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("Memory Paint reusable component demo and three levels were built successfully.");
        }

        private static PageDefinition Page(string id, string title, PageCategory category, string description, string hint, Color color)
        {
            var path = $"{Data}/{id}.asset"; var asset = AssetDatabase.LoadAssetAtPath<PageDefinition>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<PageDefinition>();
            AssetDatabase.CreateAsset(asset, path);
            asset.pageId = id; asset.displayName = title; asset.category = category; asset.description = description; asset.usageHint = hint; asset.fallbackColor = color; EditorUtility.SetDirty(asset); return asset;
        }

        private static LevelDefinition Level(string id, string title, DemoLevelKind kind, string opening, Color present, Color past, Color accent, params PageDefinition[] pages)
        {
            var path = $"{Data}/{id}.asset"; var asset = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<LevelDefinition>();
            AssetDatabase.CreateAsset(asset, path);
            asset.levelId = id; asset.displayName = title; asset.kind = kind; asset.openingText = opening; asset.presentColor = present; asset.pastColor = past; asset.accentColor = accent; asset.pages = pages; EditorUtility.SetDirty(asset); return asset;
        }

        private static void BuildScene(string sceneName, LevelDefinition definition)
        {
            var path = $"{Scenes}/{sceneName}.unity";
            DemoLevelBootstrap root;
            UnityEngine.SceneManagement.Scene scene;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                scene = EditorSceneManager.OpenScene(path);
                root = scene.GetRootGameObjects().Select(go => go.GetComponent<DemoLevelBootstrap>()).FirstOrDefault(item => item != null);
                if (root == null || root.GetComponent<BookController>() != null) return;
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camera = new GameObject("Main Camera", typeof(Camera)) { tag = "MainCamera" };
                var lens = camera.GetComponent<Camera>();
                lens.orthographic = true;
                lens.clearFlags = CameraClearFlags.SolidColor;
                lens.backgroundColor = Color.black;
                root = new GameObject("LevelRoot").AddComponent<DemoLevelBootstrap>();
            }
            root.level = definition;
            root.AuthorScene();
            EditorSceneManager.SaveScene(scene, path);
        }

        private static void EnsureFolder(string parent, string child)
        {
            var path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif
