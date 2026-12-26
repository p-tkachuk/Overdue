using System.Numerics;
using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>Where somebody was at a tick and at the one before, to put him there again.</summary>
    internal readonly struct Whereabouts
    {
        private readonly long tick;
        private readonly Vector3 placeBefore;
        private readonly Vector3 anglesBefore;
        private readonly Vector3 place;
        private readonly Vector3 angles;

        private Whereabouts(Entity entity, long tick)
        {
            this.tick = tick;
            placeBefore = entity.PlaceBefore;
            anglesBefore = entity.AnglesBefore;
            place = entity.Place;
            angles = entity.Angles;
        }

        /// <param name="tick">That of the level now.</param>
        public static Whereabouts Of(Entity entity, long tick) => new Whereabouts(entity, tick);

        /// <summary>He is as if he had never been elsewhere: on the same way, or at its end in a later tick.</summary>
        public void GiveBack(Entity entity, long now)
        {
            if (now == tick)
            {
                entity.PutAt(placeBefore, anglesBefore);
                entity.MoveTo(place, angles);
            }
            else
            {
                entity.PutAt(place, angles);
            }
        }
    }
}
