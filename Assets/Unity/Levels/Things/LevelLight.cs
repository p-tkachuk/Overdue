using System;
using Overdue.Levels;
using Overdue.Models;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>The light that falls on the things of a level.</summary>
    internal sealed class LevelLight
    {
        private readonly Level level;
        private readonly IModelLights lights;

        public LevelLight(Level level, IModelLights lights)
        {
            this.level = level;
            this.lights = lights;
        }

        /// <summary>The light on one who stands like this, as the lamps of the map are now.</summary>
        public ModelLight On(in Stance stance, in Lighting lighting) =>
            lights.On(level.Map.LightAt(stance.Place, level.Lights), stance, lighting);

        /// <summary>What it makes of each place of a model, by its normals.</summary>
        public void Shade(
            in ModelLight light, PassLight part, ReadOnlySpan<MapVector> normals, Span<MapVector> colors) =>
            lights.Shade(light, part, normals, colors);
    }
}
