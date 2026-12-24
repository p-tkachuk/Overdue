using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>An actor while its script is played.</summary>
    internal sealed class ActorRun
    {
        /// <summary>In units a second. An actor that moves slower keeps facing as it did.</summary>
        private const float SLOWEST_TO_FACE = 0.1f;

        private readonly CurveRun roll;
        private readonly CurveRun size;
        private readonly ChoiceRun look;
        private readonly OrderRun orders;

        public ActorRun(int number, ActorPaths paths)
        {
            Place = new CurveRun(paths.Place, Vector3.Zero);
            roll = new CurveRun(paths.Roll, Vector3.Zero);
            size = new CurveRun(paths.Size, Vector3.One);
            look = new ChoiceRun(paths.Look);
            orders = new OrderRun(paths.Orders, number);
            IsUsed = paths.HasNodes;
        }

        public CurveRun Place { get; }

        /// <summary>They are 0 until something sets them, and no start sets them back.</summary>
        public Vector3 Angles { get; private set; }

        public Vector3 Scale => size.Value;

        /// <summary>The actor looked at; null for nobody.</summary>
        public int? LooksAt => look.Actor;

        public bool IsUsed { get; }

        public bool IsScaled => size.HasNodes;

        /// <summary>Goes back before the first nodes, at rest at a place.</summary>
        public void Begin(Vector3 place)
        {
            Place.Begin(place, Vector3.Zero);
            roll.Begin(Vector3.Zero, Vector3.Zero);
            size.Begin(Vector3.One, Vector3.Zero);
            BeginTheRest();
        }

        /// <summary>Goes back before the first nodes, from where an actor is now, which can be this one.</summary>
        public void BeginFrom(ActorRun before)
        {
            Place.Begin(before.Place.Value, before.Place.Rate);
            roll.Begin(before.roll.Value, before.roll.Rate);
            size.Begin(before.size.Value, before.size.Rate);
            BeginTheRest();
        }

        public void MoveTo(int tick)
        {
            Place.MoveTo(tick);
            roll.MoveTo(tick);
            size.MoveTo(tick);
            look.MoveTo(tick);
        }

        /// <summary>Turns the actor, after all have moved.</summary>
        /// <param name="lookedAt">The actor it looks at; null for nobody.</param>
        public void Face(ActorRun lookedAt)
        {
            if (Place.HasNodes)
            {
                if (lookedAt != null)
                {
                    Angles = Directions.AnglesOf(lookedAt.Place.Value - Place.Value);
                }
                else if (Place.Rate.Length() >= SLOWEST_TO_FACE)
                {
                    Angles = Directions.AnglesOf(Place.Rate);
                }
            }

            if (roll.HasNodes)
            {
                Angles = new Vector3(Angles.X, Angles.Y, roll.Value.X);
            }
        }

        /// <summary>Adds the commands reached up to a tick.</summary>
        public void GiveOrders(int tick, List<Order> reached) => orders.MoveTo(tick, reached);

        private void BeginTheRest()
        {
            look.Begin();
            orders.Begin();
        }
    }
}
