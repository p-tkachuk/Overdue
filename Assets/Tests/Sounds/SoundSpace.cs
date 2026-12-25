using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>What is in the way in a level made of blocks: some are the map's, others belong to an entity.</summary>
    internal sealed class SoundSpace : ISpace
    {
        private readonly List<Block> blocks = new List<Block>();
        private readonly Level level;

        public SoundSpace(Level level)
        {
            this.level = level;
        }

        /// <summary>How many lines and boxes have been asked for.</summary>
        public int Asked { get; private set; }

        /// <summary>Adds a block.</summary>
        /// <param name="picture">What all its sides show; null for none.</param>
        /// <param name="owner">Whose body it is; null for the map's.</param>
        public void Add(
            Vector3 lowest, Vector3 highest, Matter matter = Matter.Solid, string picture = null,
            Entity owner = null) => blocks.Add(new Block
            {
                Lowest = lowest,
                Highest = highest,
                Matter = matter,
                Picture = picture,
                Owner = owner,
            });

        /// <summary>A floor at a height, 64 units thick, from one X to another.</summary>
        public void AddFloor(
            float height, string picture, float from = -1000f, float to = 1000f, Matter matter = Matter.Solid,
            Entity owner = null) =>
            Add(new Vector3(from, -1000f, height - 64f), new Vector3(to, 1000f, height), matter, picture, owner);

        public void Clear() => blocks.Clear();

        public Meeting Move(Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, in Obstacles obstacles)
        {
            if (level.Space != this)
            {
                throw new InvalidOperationException("Another level's space is asked.");
            }

            Asked++;
            float share = 1f;
            Block met = null;
            foreach (Block block in blocks)
            {
                Matter stops = block.Owner == null ? obstacles.OfMap : obstacles.OfEntities;
                bool isAway = block.Owner != null && level.Find(block.Owner.Number) == null;
                if ((block.Matter & stops) == 0 || isAway || block.Owner != null && block.Owner == obstacles.Except)
                {
                    continue;
                }

                float at = Enters(from, to, block.Lowest - highest, block.Highest - lowest);
                if (at < share)
                {
                    share = at;
                    met = block;
                }
            }

            return new Meeting(
                share, Vector3.Lerp(from, to, share), met == null ? Vector3.Zero : Vector3.UnitZ, 0f, met?.Owner,
                met?.Matter ?? Matter.None, met?.Picture, false, null, false);
        }

        public Matter At(Vector3 point) => throw new NotSupportedException("Nobody asks for a point.");

        public void FindTouched(Vector3 lowest, Vector3 highest, Stops kind, List<Entity> found) =>
            throw new NotSupportedException("Nobody asks who is touched.");

        // After how much of the way it comes to the block; more than 1 if it does not, or begins in it.
        private static float Enters(Vector3 from, Vector3 to, Vector3 near, Vector3 far)
        {
            const float NEVER = 2f;
            float first = float.NegativeInfinity;
            float last = float.PositiveInfinity;
            for (int axis = 0; axis < 3; axis++)
            {
                float start = Along(from, axis);
                float way = Along(to, axis) - start;
                float low = Along(near, axis);
                float high = Along(far, axis);
                if (way == 0f)
                {
                    if (start <= low || start >= high)
                    {
                        return NEVER;
                    }

                    continue;
                }

                first = Math.Max(first, ((way > 0f ? low : high) - start) / way);
                last = Math.Min(last, ((way > 0f ? high : low) - start) / way);
            }

            return first >= 0f && first < last ? first : NEVER;
        }

        private static float Along(Vector3 place, int axis) => axis == 0 ? place.X : axis == 1 ? place.Y : place.Z;

        private sealed class Block
        {
            public Vector3 Lowest, Highest;
            public Matter Matter;
            public string Picture;
            public Entity Owner;
        }
    }
}
