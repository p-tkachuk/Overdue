using System.Collections.Generic;
using System.Numerics;
using Overdue.Models;

namespace Overdue.Levels
{
    /// <summary>
    /// Gives somebody or something of the game's table the box and the look that the table and the words say.
    /// </summary>
    internal sealed class KindLook
    {
        private readonly IModelLights lights;
        private readonly Lamp lamp;

        /// <param name="lamp">Of the world.</param>
        public KindLook(IModelLights lights, Lamp lamp)
        {
            this.lights = lights;
            this.lamp = lamp;
        }

        /// <param name="entity">One that has a kind.</param>
        public void Give(Entity entity)
        {
            EntityKind kind = entity.Kind;
            IReadOnlyDictionary<string, string> words = entity.Words;
            entity.Lowest = kind.Lowest;
            entity.Highest = kind.Highest;
            entity.Stops = kind.IsSolid ? Stops.Box : Stops.Nothing;

            Look look = entity.Look;
            look.Model = kind.Model;
            look.Scale = words.Has(MapKeys.SCALE) ? words.ReadVector(MapKeys.SCALE) * kind.Scale : kind.Scale;
            look.ScalesWhole = words.ReadNumber(MapKeys.SCALES_WHOLE) != 0;
            look.Offset = words.ReadVector(MapKeys.OFFSET);
            look.Drift = new Vector2(words.ReadNumber(MapKeys.DRIFT_X), words.ReadNumber(MapKeys.DRIFT_Y));
            look.Lighting = lights.LightingOf(words, kind.HasLamp ? lamp : null);
            if (words.Has(MapKeys.IS_SEEN_THROUGH))
            {
                look.Blend = Blend.Adds;
                look.Alpha = words.ReadNumber(MapKeys.ALPHA);
            }
        }
    }
}
