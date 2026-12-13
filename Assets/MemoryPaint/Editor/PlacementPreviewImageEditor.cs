using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MemoryPaint.Editor
{
    [CustomEditor(typeof(PlacementPreviewImage))]
    public sealed class PlacementPreviewImageEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var preview = (PlacementPreviewImage)target;
            if (Application.isPlaying)
            {
                using (new EditorGUI.DisabledScope(true))
                    EditorGUILayout.ObjectField("当前预览", preview.sprite, typeof(Sprite), false);
                return;
            }

            EditorGUILayout.HelpBox("这是共用的运行时预览层。选择下方对应的场景美术，在其 Image 和 Rect Transform 上编辑图片、位置和尺寸。", MessageType.Info);
            var scene = preview.gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded) return;

            var artwork = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PlacementTarget>(true))
                .Where(placement => placement.sceneArtwork != null)
                .Select(placement => placement.sceneArtwork)
                .Distinct()
                .OrderBy(image => image.name);

            foreach (var image in artwork)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(image.name))
                    {
                        Selection.activeGameObject = image.gameObject;
                        EditorGUIUtility.PingObject(image.gameObject);
                        GUIUtility.ExitGUI();
                    }
                    using (new EditorGUI.DisabledScope(true))
                        EditorGUILayout.ObjectField(image.sprite, typeof(Sprite), false, GUILayout.Width(105));
                }
            }
        }
    }
}
