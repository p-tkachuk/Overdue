namespace Overdue.Tools.Inspection
{
    /// <summary>What the groups are called in the inspector.</summary>
    internal static class CategoryNames
    {
        public static string Of(SceneCategory category) => category switch
        {
            SceneCategory.Prop => "Props",
            SceneCategory.Npc => "NPCs",
            SceneCategory.Enemy => "Enemies",
            SceneCategory.PickupItem => "Pickup items",
            SceneCategory.Chest => "Chests",
            SceneCategory.Door => "Doors",
            SceneCategory.MovingPart => "Moving parts",
            SceneCategory.MapPart => "Other map parts",
            SceneCategory.ExitZone => "Exit zones",
            SceneCategory.TriggerZone => "Trigger zones",
            SceneCategory.InvisibleWall => "Invisible walls",
            SceneCategory.Sound => "Sounds",
            SceneCategory.Light => "Lights",
            SceneCategory.Marker => "Markers",
            SceneCategory.AbsentAtStart => "Not there now",
            _ => category.ToString(),
        };
    }
}
