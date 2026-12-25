using System.Collections.Generic;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Movers;

namespace Overdue.Walks
{
    /// <summary>Takes somebody a step on, if he can stand there, and tells of the zones that he comes to.</summary>
    internal sealed class Legs
    {
        private const float TICKS_IN_SECOND = 10f;

        // He touches what is so near to his box.
        private const float NEAR = 2f;

        private readonly Level level;
        private readonly IMoversRun movers;
        private readonly Footing footing;

        // Taken by who fills it, as a touch may lead to another step before it returns.
        private List<Entity> spare = new List<Entity>();

        public Legs(Level level, IMoversRun movers, Footing footing)
        {
            this.level = level;
            this.movers = movers;
            this.footing = footing;
        }

        /// <summary>How fast somebody goes, in units a second, who makes such a step in a tick.</summary>
        /// <param name="step">Over the ground.</param>
        public static Vector3 VelocityOf(Vector2 step) => new Vector3(step * TICKS_IN_SECOND, 0f);

        /// <summary>The other way round.</summary>
        public static Vector2 StepOf(Vector3 velocity) => Yaws.Ground(velocity) / TICKS_IN_SECOND;

        /// <summary>How far somebody goes in a tick with a velocity, up and down too.</summary>
        public static float LengthOf(Vector3 velocity) => velocity.Length() / TICKS_IN_SECOND;

        /// <summary>Makes a step, if there is a foothold at its end.</summary>
        /// <param name="step">Over the ground.</param>
        /// <param name="yaw">How he faces then, or as he is refused.</param>
        public Foothold Step(Entity who, Vector2 step, float yaw, in Obstacles obstacles)
        {
            Foothold hold = footing.Find(who, step, obstacles);
            who.MoveTo(hold.IsThere ? hold.Place : who.Place, new Vector3(who.Angles.X, yaw, who.Angles.Z));
            return hold;
        }

        /// <summary>Touches the zones that he is in. Anything can have happened to him after that.</summary>
        public void Touch(Entity who)
        {
            if (who == level.Leader)
            {
                return;
            }

            List<Entity> zones = spare ?? new List<Entity>();
            spare = null;
            Vector3 place = who.Place;
            Vector3 near = Vector3.One * NEAR;
            level.Space.FindTouched(place + who.Lowest - near, place + who.Highest + near, Stops.Zone, zones);
            foreach (Entity zone in zones)
            {
                // The one before may have taken him away.
                if (who.Place == place && level.Find(who.Number) == who)
                {
                    movers.Touch(zone, who);
                }
            }

            zones.Clear();
            spare = zones;
        }
    }
}
