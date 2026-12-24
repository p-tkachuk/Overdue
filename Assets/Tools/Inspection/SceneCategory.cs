namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// The groups of a map's things that the inspector can show, hide and highlight, one switch each, in the order
    /// the switches are listed.
    /// </summary>
    public enum SceneCategory
    {
        /// <summary>Placed models that are scenery or furnishings.</summary>
        Prop,
        Npc,
        Enemy,
        PickupItem,
        Chest,
        Door,

        /// <summary>Other parts of the map that move or can be pressed.</summary>
        MovingPart,

        /// <summary>Other parts of the map that are drawn but do not move.</summary>
        MapPart,

        /// <summary>Invisible zones that lead to another map.</summary>
        ExitZone,

        /// <summary>The other invisible zones.</summary>
        TriggerZone,

        /// <summary>Invisible solids that only stop movement.</summary>
        InvisibleWall,
        Sound,
        Light,

        /// <summary>Everything else that is only a point.</summary>
        Marker,

        /// <summary>What the map holds but does not show as it is entered.</summary>
        AbsentAtStart,
    }
}
