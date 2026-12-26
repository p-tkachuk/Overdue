using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Orders;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A level with the map, number 0, and the leader, number 1, whose variable is "hero". Whoever is added has a
    /// variable for his number too. It is seen from the zero point along X, at an angle of 90 degrees.
    /// </summary>
    internal sealed class AimStage
    {
        private const float NEAR = 0.01f;

        private readonly IAimOrders orders;
        private readonly AimTable dialogs = new AimTable();

        public AimStage()
        {
            orders = AimOrdersUnderTest.Create(
                Shown, Clock, Particles, Requests, dialogs, line => Logged.Add(line));
            See(Vector3.Zero, Vector3.Zero);
            Enter();
        }

        public Shown Shown { get; } = new Shown();

        public Clock Clock { get; } = new Clock();

        public AimParticles Particles { get; } = new AimParticles();

        public AimRequests Requests { get; } = new AimRequests();

        public List<string> Logged { get; } = new List<string>();

        public Story Story { get; } = new Story();

        public Level Level { get; private set; }

        public AimSpace Space { get; private set; }

        public IAimOrdersRun Run { get; private set; }

        public Entity Hero => Level.Leader;

        /// <summary>A level of its own, with nobody but the leader, in the same story.</summary>
        /// <param name="fill">Brings in more before the orders take it up.</param>
        public void Enter(Action fill = null)
        {
            Level = new Level(null) { Ticks = 100 };
            Level.Space = Space = new AimSpace(Level);
            Level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn" });
            Level.Leader = Add(
                "hero", "character_hero", Nature.Member, new Vector3(0f, -5000f, 0f), new Vector3(24f, 24f, 64f));
            fill?.Invoke();
            Run = orders.Enter(Level, Story);
        }

        public void Leave() => orders.Leave();

        /// <summary>The picture that was drawn last.</summary>
        public void See(Vector3 place, Vector3 angles, float fieldOfView = 90f) =>
            Shown.Eye = new Eye(place, angles, fieldOfView);

        /// <param name="size">The sides of his box, which is around his place.</param>
        public Entity Add(string variable, string className, Nature nature, Vector3 place, Vector3 size)
        {
            Entity made = Level.Add(
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["classname"] = className },
                new EntityKind(className, nature));
            made.Lowest = -size / 2f;
            made.Highest = size / 2f;
            made.Stops = Stops.Box;
            made.PutAt(place, Vector3.Zero);
            Story.Variables.Set(variable, made.Number);
            Level.Ticks++;
            return made;
        }

        /// <summary>One who can fly, with a box of 20 units.</summary>
        public Entity AddFlyer(string variable, Vector3 place) =>
            Add(variable, "shot", Nature.Flyer, place, new Vector3(20f));

        /// <summary>Something with a box of 20 units.</summary>
        public Entity AddCrate(string variable, Vector3 place) =>
            Add(variable, "crate", Nature.Thing, place, new Vector3(20f));

        /// <summary>Runs lines of a dialog.</summary>
        public AimStage Say(params string[] lines)
        {
            foreach (string line in lines)
            {
                dialogs.Run(new AimCall(line, Story.Variables));
            }

            return this;
        }

        /// <summary>As the program has it: everybody whom the flight drives gets his tick.</summary>
        public void Tick(int times = 1)
        {
            for (int time = 0; time < times; time++)
            {
                Level.Ticks++;
                for (int index = 0; index < Level.Entities.Count; index++)
                {
                    if (Level.Entities[index].Driver == Driver.Flight)
                    {
                        Run.Tick(Level.Entities[index]);
                    }
                }
            }
        }

        public bool IsThere(Entity entity) => Level.Find(entity.Number) == entity;

        public double Number(string variable) => Story.Variables.Number(variable);

        public Vector3 Three(string x, string y, string z) =>
            new Vector3((float)Number(x), (float)Number(y), (float)Number(z));

        public static void Near(Vector3 found, Vector3 expected, float most = NEAR) =>
            Assert.That(
                Vector3.Distance(found, expected), Is.LessThanOrEqualTo(most), $"{found} instead of {expected}");
    }
}
