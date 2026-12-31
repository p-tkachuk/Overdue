using System.Numerics;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Scenes
{
    /// <summary>Where somebody is seen in a frame: on the way from the last tick to the next one.</summary>
    internal static class Drawn
    {
        /// <param name="share">How far the time is from the last tick to the next, 0 to 1.</param>
        public static Vector3 PlaceOf(Entity entity, float share) =>
            Between.Places(entity.PlaceBefore, entity.PlaceNext, share);

        /// <summary>How the model of somebody stands there.</summary>
        public static Stance StanceOf(Entity entity, float share) => new Stance(
            PlaceOf(entity, share), Between.Angles(entity.AnglesBefore, entity.AnglesNext, share),
            Between.Places(entity.ScaleBefore, entity.Look.Scale, share), entity.Look.Offset,
            entity.Look.ScalesWhole);

        /// <summary>How the model of somebody would stand elsewhere, as large as it is.</summary>
        public static Stance StanceOf(Entity entity, Vector3 place, Vector3 angles) =>
            new Stance(place, angles, entity.Look.Scale, entity.Look.Offset, entity.Look.ScalesWhole);
    }
}
