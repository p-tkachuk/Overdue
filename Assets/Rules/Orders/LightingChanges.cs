using System.Numerics;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Orders
{
    /// <summary>Changes one thing of how somebody is lit, and keeps the rest.</summary>
    internal static class LightingChanges
    {
        /// <summary>From now on this colour lights him, and no more the map. His lamp stays.</summary>
        public static void LightByColor(this Look look, Vector3 color) =>
            look.Lighting = new Lighting(Lighting.BY_COLOR, color, look.Lighting.Lamp);

        /// <summary>Another colour, which is only seen if it is that what lights him.</summary>
        public static void GiveColor(this Look look, Vector3 color) =>
            look.Lighting = new Lighting(look.Lighting.Number, color, look.Lighting.Lamp);

        public static void GiveLamp(this Look look, Lamp lamp) =>
            look.Lighting = new Lighting(look.Lighting.Number, look.Lighting.Color, lamp);
    }
}
