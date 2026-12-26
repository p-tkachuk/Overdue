using System;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Timing;

namespace Overdue.Orders
{
    /// <summary>
    /// Has those fly in a level to whom a dialog has given a velocity: straight on, until something is in their way.
    /// All about it is in their records.
    /// </summary>
    internal sealed class Flights
    {
        // Units in a second along each axis.
        private const float FASTEST = 2000f;

        // Less than this along an axis is nothing, once he has met something.
        private const float HARDLY = 0.1f;

        // On a side that faces up more than this he comes to lie.
        private const float LEVEL_ENOUGH = 0.7f;

        // An entry can put another one into the place of the one that it takes away, again and again. After so many he
        // stays where he is until the next tick.
        private const int MOST_IN_A_TICK = 100;

        private const Matter WALLS = Matter.Solid | Matter.Window | Matter.PlayerFence | Matter.CharacterFence;

        private readonly Level level;
        private readonly Meetings meetings;

        public Flights(Level level, Meetings meetings)
        {
            this.level = level;
            this.meetings = meetings;
        }

        public static bool CanFly(Entity who) => who.Kind?.Nature == Nature.Flyer;

        /// <summary>He flies from the next tick on, or stops if the velocity is 0.</summary>
        public static void Begin(Entity who, Vector3 velocity)
        {
            who.Take(Driver.Flight);
            GoOnWith(who, velocity);
        }

        /// <summary>He does not fly any more. Whom somebody else drives keeps the velocity that he has.</summary>
        public static void End(Entity who)
        {
            if (who.Driver == Driver.Flight)
            {
                who.Velocity = Vector3.Zero;
            }

            who.LetGo(Driver.Flight);
        }

        /// <summary>Whoever flew in a save flies on.</summary>
        public void GoOn()
        {
            foreach (Entity who in new Others(level))
            {
                if (CanFly(who) && who.Velocity != Vector3.Zero && who.Driver == Driver.Nobody)
                {
                    who.Take(Driver.Flight);
                }
            }
        }

        /// <summary>He goes on by the way of a tick, and meets whom or what is in his way.</summary>
        public void Tick(Entity who)
        {
            var most = new Vector3(FASTEST);
            GoOnWith(who, Vector3.Clamp(who.Velocity, -most, most));
            if (who.Velocity == Vector3.Zero)
            {
                return;
            }

            // A shot begins in the gun that it comes from, which may stand in a wall: then the map lets it through.
            Vector3 from = who.Place;
            Vector3 way = who.Velocity * Clock.TICK;
            bool isInSomebody = Move(who, from, Vector3.Zero, WALLS).BeginsIn != null;
            Matter ofMap = isInSomebody ? Matter.None : WALLS;
            for (int met = 0; met < MOST_IN_A_TICK; met++)
            {
                Meeting move = Move(who, from, way, ofMap);
                who.MoveTo(move.Place, who.Angles);
                if (!move.IsStopped)
                {
                    return;
                }

                meetings.Meet(who, move.Entity);
                if (!meetings.IsThere(who))
                {
                    return;
                }

                if (meetings.IsThere(move.Entity))
                {
                    GoOnAlong(who, move.Normal);
                    return;
                }

                // Nothing is in his way any more, so he goes it once more, wherever the entry has put him.
            }
        }

        private static void GoOnWith(Entity who, Vector3 velocity)
        {
            who.Velocity = velocity;
            if (velocity == Vector3.Zero)
            {
                who.LetGo(Driver.Flight);
            }
        }

        // What goes across the side is lost. An entry may have given him another velocity than the one he came with.
        private static void GoOnAlong(Entity who, Vector3 side)
        {
            Vector3 left = who.Velocity - side * Vector3.Dot(who.Velocity, side);
            GoOnWith(who, side.Z > LEVEL_ENOUGH
                ? Vector3.Zero : new Vector3(Noticeable(left.X), Noticeable(left.Y), Noticeable(left.Z)));
        }

        private static float Noticeable(float part) => MathF.Abs(part) < HARDLY ? 0f : part;

        // What he begins in does not stop him: that is how the space has it.
        private Meeting Move(Entity who, Vector3 from, Vector3 way, Matter ofMap) => level.Space.Move(
            from, from + way, who.Lowest, who.Highest, new Obstacles(ofMap, WALLS | Matter.Somebody, who));
    }
}
