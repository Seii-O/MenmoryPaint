using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MemoryPaint.Editor
{
    public static class MainMenuWiring
    {
        [MenuItem("Memory Paint/Wire Open Main Menu")]
        public static void Wire()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != "MainMenu" || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var canvas = scene.GetRootGameObjects().Single(item => item.GetComponent<Canvas>() != null);
            var artwork = canvas.transform.Find("mainmenu");
            var pauseArtwork = canvas.transform.Find("PauseMenu") ?? canvas.transform.Find("GameObject");
            var buttons = artwork.GetComponentsInChildren<Button>(true);
            var start = FindButton(buttons, 391822216);
            var resume = FindButton(buttons, 257863863);
            var quit = FindButton(buttons, -1230154323);
            var menu = artwork.GetComponent<MainMenuController>();
            if (menu == null) menu = artwork.gameObject.AddComponent<MainMenuController>();

            Bind(start, "开始游戏", menu.StartNew);
            Bind(resume, "继续游戏", menu.Continue);
            Bind(quit, "退出游戏", menu.Quit);
            foreach (var item in buttons)
                if (item != start && item != resume && item != quit) item.enabled = false;
            var serialized = new SerializedObject(menu);
            serialized.FindProperty("continueButton").objectReferenceValue = resume;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            artwork.gameObject.SetActive(true);
            if (pauseArtwork != null)
            {
                pauseArtwork.name = "PauseMenu";
                pauseArtwork.gameObject.SetActive(false);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Button FindButton(Button[] buttons, long spriteId) =>
            buttons.Single(button => button.image != null && button.image.sprite != null
                && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(button.image.sprite, out string _, out long id)
                && id == spriteId);

        private static void Bind(Button button, string label, UnityAction action)
        {
            button.name = label;
            button.enabled = true;
            button.interactable = true;
            while (button.onClick.GetPersistentEventCount() > 0)
                UnityEventTools.RemovePersistentListener(button.onClick, 0);
            UnityEventTools.AddPersistentListener(button.onClick, action);
        }
    }
}
