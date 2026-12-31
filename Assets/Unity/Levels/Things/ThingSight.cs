using System.Numerics;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Unity.Space;
using Bounds = UnityEngine.Bounds;

namespace Overdue.Unity.Levels
{
    /// <summary>Tells which things can be seen from the eye, whichever way it looks.</summary>
    internal sealed class ThingSight
    {
        // The box that is asked for is so many units wider on every side, as in the game. With more, what lies just under
        // a floor, such as pipes that stick out of it, is seen from above, where the game leaves it out.
        private static readonly Vector3 WIDER = new Vector3(1f);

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
                // The view goes with the leader, but that of a scene can be far from him. He would be seen from there
                // through the walls around him, which are not drawn from outside.
                if (thing == level.Leader && thing.Driver != Driver.Scene)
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

        /// <summary>The same for all that is drawn of a thing, which can reach far out of its box.</summary>
        /// <param name="drawn">In Unity.</param>
        public bool CanSee(in Bounds drawn)
        {
            Vector3 one = MapSpace.ToMapPosition(drawn.min);
            Vector3 other = MapSpace.ToMapPosition(drawn.max);
            return sight.CanSee(Vector3.Min(one, other), Vector3.Max(one, other));
        }
    }
}
