using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>What the trains of a level do: to which corner they go, or for how long they wait at one.</summary>
    internal sealed class TrainMaker
    {
        // What a save has where there is no entity.
        private const int NOBODY = 16777215;

        // For FLAGS.
        private const int IS_SET_GOING = 0x1;

        // A train is at a corner when it is not farther from it along any axis.
        private const float NEAR = 1f;

        private readonly Level level;
        private readonly Dictionary<string, Entity> corners =
            new Dictionary<string, Entity>(StringComparer.OrdinalIgnoreCase);

        /// <param name="level">All its entities are there.</param>
        public TrainMaker(Level level)
        {
            this.level = level;
            foreach (Entity entity in level.Entities)
            {
                // Of several with one name the first one counts.
                if (Classes.Of(entity) == Classes.CORNER)
                {
                    corners.TryAdd(entity.Words.Find(WordKeys.NAME), entity);
                }
            }

            corners.Remove(string.Empty);
        }

        public Motion Make(in SavedEntity saved)
        {
            Entity leftFor = EntityAt(saved, EntityPlaces.LEFT_FOR);
            if (!saved.Has(EntityPlaces.FLAGS, IS_SET_GOING))
            {
                return leftFor != null ? GoingTo(leftFor, saved, false) : new Motion { Corner = Following(saved) };
            }

            bool moves = saved.Three(EntityPlaces.VELOCITY) != Vector3.Zero;
            if (moves || (leftFor != null && !IsAt(leftFor, saved) && saved.Next != 0))
            {
                return GoingTo(leftFor, saved, true);
            }

            // It waits, or has come to the end of its way.
            return saved.Next != 0
                ? new Motion { IsOn = true, Corner = Following(saved), Due = saved.Next } : new Motion();
        }

        // Its place is not that of its body: its lowest corner is what comes to a corner of the way.
        private static bool IsAt(Entity corner, in SavedEntity saved)
        {
            Vector3 lowest = saved.Three(EntityPlaces.PLACE) + saved.Three(EntityPlaces.LOWEST);
            Vector3 apart = Vector3.Abs(lowest - corner.Place);
            return apart.X <= NEAR && apart.Y <= NEAR && apart.Z <= NEAR;
        }

        // Once it has touched the corner, that has set off what it has for trains.
        private Motion GoingTo(Entity corner, in SavedEntity saved, bool isOn) => new Motion
        {
            IsOn = isOn,
            Corner = corner,
            HasFired = corner != null && EntityAt(saved, EntityPlaces.NOT_TOUCHED) == null,
        };

        // The corner after the one that it has left for.
        private Entity Following(in SavedEntity saved) =>
            corners.TryGetValue(saved.Word(EntityPlaces.TARGET), out Entity corner) ? corner : null;

        private Entity EntityAt(in SavedEntity saved, int at)
        {
            int number = saved.Numbers.Whole(at);
            return number == NOBODY ? null : level.Find(number);
        }
    }
}
