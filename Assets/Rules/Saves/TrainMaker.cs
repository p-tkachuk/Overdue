using System.Numerics;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>What the trains of a level do: to which corner they go, or for how long they wait at one.</summary>
    internal sealed class TrainMaker
    {
        /// <summary>The wait of a train that stays at the corner that it goes to.</summary>
        public const float STAYS = -1f;

        private readonly Level level;
        private readonly TrainCorners corners;

        /// <param name="level">All its entities are there.</param>
        public TrainMaker(Level level, TrainCorners corners)
        {
            this.level = level;
            this.corners = corners;
        }

        public Motion Make(in SavedEntity saved)
        {
            Entity leftFor = EntityAt(saved, EntityPlaces.LEFT_FOR);
            if (!saved.Has(EntityPlaces.FLAGS, FlagBits.TRAIN_IS_SET_GOING))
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
                ? new Motion { IsOn = true, Corner = Following(saved), Due = saved.Next }
                : new Motion { StaysOn = true };
        }

        private static bool IsAt(Entity corner, in SavedEntity saved) =>
            TrainCorners.IsAt(corner, saved.Three(EntityPlaces.PLACE) + saved.Three(EntityPlaces.LOWEST));

        // Once it has touched the corner, that has set off what it has for trains.
        private Motion GoingTo(Entity corner, in SavedEntity saved, bool isOn) => new Motion
        {
            IsOn = isOn,
            Corner = corner,
            HasFired = corner != null && EntityAt(saved, EntityPlaces.NOT_TOUCHED) == null,
            StaysOn = isOn && WasCalledTo(corner, saved),
        };

        // Whatever comes by itself to the last corner of its way is to stay there. Only what was called has no wait.
        private static bool WasCalledTo(Entity corner, in SavedEntity saved) =>
            corner != null && corner.Words.Find(WordKeys.TARGET).Length == 0
            && saved.Numbers.Number(EntityPlaces.WAIT_AT_CORNER) == 0f;

        // The corner after the one that it has left for.
        private Entity Following(in SavedEntity saved) => corners.Named(saved.Word(EntityPlaces.TARGET));

        private Entity EntityAt(in SavedEntity saved, int at)
        {
            int number = saved.Numbers.Whole(at);
            return number == EntityBits.NOBODY ? null : level.Find(number);
        }
    }
}
