using UnityEngine;

namespace MemoryPaint
{
    public enum PageCategory { Scene, Object, Memory, Passage }

    [CreateAssetMenu(menuName = "Memory Paint/Page Definition", fileName = "PAGE_New")]
    public sealed class PageDefinition : ScriptableObject
    {
        public string pageId;
        public string displayName;
        [TextArea] public string description;
        [TextArea] public string usageHint;
        public PageCategory category;
        public string sourceSceneId;
        public string relatedPuzzleId;
        public Sprite thumbnail;
        [Tooltip("用于拓印面板和摆放预览。单个摆放目标可在 Preview Sprite 中设置专用图片。")]
        public Sprite placementSprite;
        public Color fallbackColor = new Color(0.82f, 0.75f, 0.58f, 1f);

        public bool IsFromScene(string sceneName) =>
            string.IsNullOrEmpty(sourceSceneId) || sourceSceneId == sceneName;
    }
}
