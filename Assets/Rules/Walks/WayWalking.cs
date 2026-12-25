using System.Numerics;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>
    /// Takes somebody on along a way through a net: straight from place to place, on the ground, and through everything
    /// but doors that will open for him.
    /// </summary>
    internal sealed class WayWalking
    {
        // Who is no farther from the next place than this share of his step is put there.
        private const float NEAR = 0.6f;

        private readonly Footing footing;
        private readonly Legs legs;
        private readonly Doors doors;

        public WayWalking(Footing footing, Legs legs, Doors doors)
        {
            this.footing = footing;
            this.legs = legs;
            this.doors = doors;
        }

        /// <summary>His step in this tick. Anything can have happened to him after that.</summary>
        /// <param name="usesDoors">Whether a door that opens for him and is shut holds him up.</param>
        public void Go(Entity who, Way way, bool isRunning, bool usesDoors)
        {
            float longest = Pace.Of(who, isRunning).Longest;
            Vector3 before = who.Place;
            Vector3 to = Skip(who, way, longest);
            Entity door = null;
            if (!way.IsOver && Over(who.Place, to) > longest * NEAR)
            {
                door = Step(who, to, longest, usesDoors);
            }

            who.Walk.Refused = 0;
            who.Velocity = Legs.VelocityOf(Yaws.Ground(who.Place) - Yaws.Ground(before));
            way.LeftAt = who.Place;
            if (door != null)
            {
                doors.TryUse(who, door);
            }
            else
            {
                legs.Touch(who);
            }
        }

        // Puts him to the next place when it is near, and so on. Where the cells are small he comes by several of them
        // in a tick, but no farther than he can go.
        private static Vector3 Skip(Entity who, Way way, float longest)
        {
            float gone = 0f;
            while (!way.IsOver)
            {
                // The places are on the floor, and there his feet come.
                Vector3 to = way.Next - Vector3.UnitZ * who.Lowest.Z;
                float far = Over(who.Place, to);
                if (far > longest * NEAR || gone + far > longest)
                {
                    return to;
                }

                // Where he has gone a little too far he does not turn round for it.
                Vector2 direction = Yaws.Between(who.Place, to);
                bool isAhead = Vector2.Dot(direction, Yaws.DirectionOf(who.Angles.Y)) > 0f;
                who.MoveTo(to, isAhead || gone > 0f ? Facing(who, direction) : who.Angles);
                gone += far;
                way.Reach();
            }

            return who.Place;
        }

        // Goes on along the line, on the ground if there is any. Gives the door that holds him up; null for none.
        private Entity Step(Entity who, Vector3 to, float longest, bool usesDoors)
        {
            Vector3 place = who.Place + Vector3.Normalize(to - who.Place) * longest;
            Vector3 angles = Facing(who, Yaws.Between(who.Place, to));
            Foothold hold = footing.FindAt(who, place, Barriers.ForWay(who));
            if (usesDoors && hold.Door != null && Barriers.IsDoorForAll(hold.Door) && !Barriers.IsOpenDoor(hold.Door))
            {
                who.MoveTo(who.Place, angles);
                return hold.Door;
            }

            who.MoveTo(hold.IsThere ? hold.Place : place, angles);
            return null;
        }

        private static Vector3 Facing(Entity who, Vector2 direction) => direction == Vector2.Zero
            ? who.Angles
            : new Vector3(who.Angles.X, Yaws.Of(direction), who.Angles.Z);

        private static float Over(Vector3 from, Vector3 to) =>
            Vector2.Distance(Yaws.Ground(from), Yaws.Ground(to));
    }
}
