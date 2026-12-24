using UnityEngine;

namespace Overdue.Tools.Inspection
{
    /// <summary>The colour of each group.</summary>
    public static class InspectionColors
    {
        /// <summary>The colour that marks what is pointed at; no group has it.</summary>
        public static readonly Color HOVER = Color.white;

        /// <summary>The colour of a group.</summary>
        public static Color Of(SceneCategory category) => category switch
        {
            SceneCategory.Prop => new Color(0.56f, 0.70f, 1.00f),
            SceneCategory.Npc => new Color(0.15f, 0.95f, 0.30f),
            SceneCategory.Enemy => new Color(1.00f, 0.18f, 0.15f),
            SceneCategory.PickupItem => new Color(1.00f, 0.92f, 0.05f),
            SceneCategory.Chest => new Color(1.00f, 0.55f, 0.00f),
            SceneCategory.Door => new Color(0.00f, 0.90f, 1.00f),
            SceneCategory.MovingPart => new Color(0.20f, 0.40f, 1.00f),
            SceneCategory.MapPart => new Color(0.72f, 0.56f, 0.34f),
            SceneCategory.ExitZone => new Color(1.00f, 0.10f, 0.90f),
            SceneCategory.TriggerZone => new Color(0.62f, 0.30f, 1.00f),
            SceneCategory.InvisibleWall => new Color(0.66f, 0.66f, 0.70f),
            SceneCategory.Sound => new Color(0.05f, 0.66f, 0.56f),
            SceneCategory.Light => new Color(1.00f, 0.96f, 0.62f),
            SceneCategory.Marker => new Color(1.00f, 0.62f, 0.72f),
            SceneCategory.AbsentAtStart => new Color(0.66f, 0.88f, 0.10f),
            _ => Color.gray,
        };
    }
}
