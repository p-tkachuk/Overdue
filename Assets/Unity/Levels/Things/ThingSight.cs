using System.Numerics;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Unity.Levels
{
    /// <summary>Tells which things can be seen from the eye, whichever way it looks.</summary>
    internal sealed class ThingSight
    {
        // The box that is asked for is so many units wider on every side.
        private static readonly Vector3 WIDER = new Vector3(4f);

        private readonly Level level;
        private readonly ISight sight;

        /// <param name="sight">Looks from the eye before anybody asks here.</param>
        public ThingSight(Level level, ISight sight)
        {
            this.level = level;
            this.sight = sight;
        }

        /// <param name="share">How far the time is from the last tick to the next.</param>
        public bool CanSee(Entity thing, float share)
        {
            // Two that are seen with each other would go on for ever.
            for (int others = level.Entities.Count; others >= 0; others--)
            {
                if (thing == level.Leader)
                {
                    return true;
                }

                if (thing.Look.SeenWith == null)
                {
                    break;
                }

                thing = thing.Look.SeenWith;
            }

            Vector3 place = OnTheWay.PlaceOf(thing, share);
            return sight.CanSee(place + thing.Lowest - WIDER, place + thing.Highest + WIDER);
        }
    }
}
