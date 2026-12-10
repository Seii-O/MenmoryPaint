using UnityEngine;

namespace MemoryPaint
{
    public enum DemoLevelKind { Classroom, ClockTower, Rooftop }

    [CreateAssetMenu(menuName = "Memory Paint/Level Definition", fileName = "LEVEL_New")]
    public sealed class LevelDefinition : ScriptableObject
    {
        public string levelId;
        public string displayName;
        [TextArea] public string openingText;
        public DemoLevelKind kind;
        public Color presentColor = new Color(0.18f, 0.21f, 0.24f, 1f);
        public Color pastColor = new Color(0.33f, 0.25f, 0.17f, 1f);
        public Color accentColor = new Color(0.78f, 0.6f, 0.3f, 1f);
        public PageDefinition[] pages;
    }
}
