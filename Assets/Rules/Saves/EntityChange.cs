using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// An entity as it is now beside what its blocks say of it, and those blocks to be written. Only where the two are
    /// not the same something has to be written.
    /// </summary>
    internal sealed class EntityChange
    {
        /// <param name="now">It is only read.</param>
        /// <param name="was">The same entity as it would be made of its blocks at this tick.</param>
        /// <param name="blocks">A copy of its blocks, which is changed.</param>
        public EntityChange(Entity now, Entity was, in SavedEntity saved, byte[] blocks)
        {
            Now = now;
            Was = was;
            Saved = saved;
            Class = Classes.Of(now);
            Numbers = new Draft(blocks, Block.HEAD_SIZE);
            Walk = new Draft(blocks, Block.HEAD_SIZE + EntityPlaces.SIZE + Block.HEAD_SIZE);
        }

        public Entity Now { get; }

        public Entity Was { get; }

        /// <summary>What its blocks said before anything was written.</summary>
        public SavedEntity Saved { get; }

        /// <summary>Its class in small letters.</summary>
        public string Class { get; }

        /// <summary>Its new block, by the <see cref="EntityPlaces"/>.</summary>
        public Draft Numbers { get; }

        /// <summary>
        /// The new block about how it walks, by the <see cref="WalkPlaces"/>. Only for one that has such a block.
        /// </summary>
        public Draft Walk { get; }

        /// <summary>Whether it has been put anywhere else, or was turned.</summary>
        public bool IsElsewhere => Now.Place != Was.Place || Now.Angles != Was.Angles;

        /// <summary>Writes when it does by itself what.</summary>
        /// <param name="tick">0 for never: then it is left open what it would do.</param>
        /// <param name="deed">One of the <see cref="Deeds"/>.</param>
        public void Plan(long tick, int deed)
        {
            Numbers.Number(EntityPlaces.NEXT, SavedTime.Of(tick));
            if (tick != 0)
            {
                Numbers.Whole(EntityPlaces.NEXT_DEED, deed);
            }
        }

        /// <summary>Writes that it does nothing by itself.</summary>
        public void PlanNothing() => Numbers.Number(EntityPlaces.NEXT, 0f);

        /// <summary>Writes the rest of a way that it goes in a straight line.</summary>
        /// <param name="deed">What it does at the end.</param>
        /// <returns>The direction to the end; nothing when it is there.</returns>
        public Vector3 PlanWay(Vector3 end, int deed)
        {
            Vector3 way = end - Now.Place;
            float distance = way.Length();
            Vector3 direction = distance > 0f ? way / distance : Vector3.Zero;
            Numbers.Three(EntityPlaces.DIRECTION, direction);
            Numbers.Number(EntityPlaces.DISTANCE, distance);
            Numbers.Whole(EntityPlaces.DEED_AT_END, deed);
            return direction;
        }
    }
}
