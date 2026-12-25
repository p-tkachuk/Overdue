using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Animations
{
    /// <summary>Finds out who stands on the ground in a level, and on what.</summary>
    internal sealed class Ground
    {
        // How far below him it may be.
        private const float DEPTH = 4f;

        // How much a side looks up at least that he can stand on.
        private const float STEEPEST = 0.7f;

        private const Matter SOLIDS =
            Matter.Solid | Matter.Window | Matter.PlayerFence | Matter.CharacterFence;

        private readonly Level level;

        public Ground(Level level)
        {
            this.level = level;
        }

        /// <summary>
        /// Where he stands now. It is only looked for when he has moved, or in another tick, as what is below him may
        /// have moved.
        /// </summary>
        /// <param name="last">What was found for him before; null at first.</param>
        public Footing Find(Entity entity, in Footing? last)
        {
            if (last is Footing known && known.Tick == level.Ticks && known.Place == entity.Place)
            {
                return known;
            }

            Meeting meeting = level.Space.Move(
                entity.Place, entity.Place - new Vector3(0f, 0f, DEPTH), entity.Lowest, entity.Highest,
                new Obstacles(SOLIDS, SOLIDS | Matter.Somebody, entity));
            bool isOnSide = meeting.IsStopped && meeting.Normal.Z >= STEEPEST;
            Entity carrier = isOnSide && IsBody(meeting.Entity) ? meeting.Entity
                : IsBody(meeting.BeginsIn) ? meeting.BeginsIn
                : null;
            return new Footing(level.Ticks, entity.Place, isOnSide || meeting.BeginsInside, carrier);
        }

        private static bool IsBody(Entity entity) => entity != null && entity.Stops == Stops.Body;
    }

    /// <summary>Whether somebody stood on the ground when it was looked for.</summary>
    internal readonly struct Footing
    {
        public Footing(long tick, Vector3 place, bool isOnGround, Entity carrier)
        {
            Tick = tick;
            Place = place;
            IsOnGround = isOnGround;
            Carrier = carrier;
        }

        /// <summary>When and where it was looked for.</summary>
        public long Tick { get; }

        public Vector3 Place { get; }

        public bool IsOnGround { get; }

        /// <summary>Whose body he stands on or in, such as a lift's; null for none.</summary>
        public Entity Carrier { get; }
    }
}
