using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Leading
{
    /// <summary>Who is so near to the place that is shown that he would fill the picture.</summary>
    internal sealed class Nearby
    {
        // From that place to each side of the cube in which somebody is too near.
        private const float REACH = 17f;

        private readonly Level level;
        private readonly List<Entity> entities = new List<Entity>();

        public Nearby(Level level)
        {
            this.level = level;
        }

        /// <summary>Those found last. It is always the same list.</summary>
        public IReadOnlyList<Entity> Entities => entities;

        public void Clear() => entities.Clear();

        /// <summary>Finds those around a place, without who is seen through already.</summary>
        public void Find(Vector3 place)
        {
            var reach = new Vector3(REACH);
            level.Space.FindTouched(place - reach, place + reach, Stops.Box, entities);
            for (int index = entities.Count - 1; index >= 0; index--)
            {
                if (entities[index].Look.Blend != Blend.Covers)
                {
                    entities.RemoveAt(index);
                }
            }
        }
    }
}
