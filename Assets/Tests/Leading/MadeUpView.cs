using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A leader in a level of a few solids, whom a test looks at. He is 24 units wide and 64 high, stands in the middle
    /// and faces along X.
    /// </summary>
    internal sealed class MadeUpView
    {
        private static readonly Dictionary<string, string> NO_WORDS = new Dictionary<string, string>();

        private readonly MapOfBodies map;

        public MadeUpView(params Solid[] solids)
        {
            map = new MapOfBodies(solids);
            Level = new Level(map);
            Level.Leader = AddSomebody(Vector3.Zero);
            Level.Leader.Take(Driver.Keys);
        }

        public int FramesPerSecond { get; set; } = 60;

        public Level Level { get; }

        public Entity Leader => Level.Leader;

        public Clock Clock { get; } = new Clock();

        public Holds Holds { get; } = new Holds();

        public Views Views { get; } = new Views();

        /// <summary>It lies in the middle of the picture at first.</summary>
        public Pointer Pointer { get; } = new Pointer { Place = new Vector2(320f, 240f) };

        public MadeUpSettings Settings { get; } = new MadeUpSettings();

        public LineCommands Console { get; } = new LineCommands();

        /// <summary>Whether a movement key moves him.</summary>
        public bool IsLed { get; set; }

        /// <summary>Whether the time stands still.</summary>
        public bool IsStill { get; set; }

        /// <summary>Null before the level is entered.</summary>
        public ILeaderViewRun Run { get; private set; }

        public ILens Lens { get; private set; }

        /// <summary>Where he is seen from.</summary>
        public Eye Eye => Views[Holder.Walking];

        public Entity AddSomebody(Vector3 place)
        {
            Entity entity = Level.Add(NO_WORDS);
            entity.PutAt(place, Vector3.Zero);
            entity.Lowest = new Vector3(-12f, -12f, 0f);
            entity.Highest = new Vector3(12f, 12f, 64f);
            entity.Stops = Stops.Box;
            return entity;
        }

        public Entity AddBody(Vector3 place, params Solid[] solids)
        {
            Entity entity = Level.Add(NO_WORDS);
            entity.Look.Body = map.Add(solids);
            entity.Lowest = map.Bodies[entity.Look.Body].Lowest - Vector3.One;
            entity.Highest = map.Bodies[entity.Look.Body].Highest + Vector3.One;
            entity.Stops = Stops.Body;
            entity.PutAt(place, Vector3.Zero);
            return entity;
        }

        /// <summary>Somebody who has the view looks from here.</summary>
        public void TakeView(Holder holder, Vector3 place, Vector3 angles)
        {
            Holds.Take(holder, Things.View);
            Views[holder] = new Eye(place, angles, 90f);
        }

        /// <summary>Enters the level. Without it the first frame does.</summary>
        public MadeUpView Enter()
        {
            if (Run == null)
            {
                Level.Space = LeaderUnderTest.Space().Enter(Level);
                ILeaderView view = LeaderUnderTest.Create(Clock, Holds, Views, Pointer, Settings, Console);
                Lens = view.Lens;
                Run = view.Enter(Level);
            }

            return this;
        }

        public MadeUpView Frame()
        {
            Enter();
            Clock.Advance(1f / FramesPerSecond, IsStill, isBattleStill: false);
            Level.Ticks += Clock.IsTick ? 1 : 0;
            Settings.Applied.Clear();
            Run.Frame(IsLed);
            return this;
        }

        /// <summary>One frame in which the mouse goes so far, in counts to the right and down.</summary>
        public MadeUpView Move(float right, float down)
        {
            Pointer.Step = new Vector2(right, down);
            Frame();
            Pointer.Step = Vector2.Zero;
            return this;
        }

        /// <summary>So many frames.</summary>
        public MadeUpView Go(int frames)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                Frame();
            }

            return this;
        }

        /// <summary>He is moved without a tick, as his own walk does.</summary>
        public MadeUpView Step(Vector3 place)
        {
            Leader.StepTo(place, Leader.Angles);
            return this;
        }

        /// <summary>The direction of a pitch and a yaw.</summary>
        public static Vector3 Ahead(float pitch, float yaw)
        {
            (float down, float left) = (pitch * MathF.PI / 180f, yaw * MathF.PI / 180f);
            return new Vector3(
                MathF.Cos(down) * MathF.Cos(left), MathF.Cos(down) * MathF.Sin(left), -MathF.Sin(down));
        }

        /// <summary>Where the view is that has nothing in its way.</summary>
        public static Vector3 Behind(Vector3 feet, float pitch, float yaw, float lift = 72f, float distance = 64f) =>
            feet + new Vector3(0f, 0f, lift) - Ahead(pitch, yaw) * distance;

        public void AssertPlace(Vector3 expected, float within = 0.1f) => Assert.That(
            Vector3.Distance(Eye.Place, expected), Is.LessThan(within), $"It is at {Eye.Place}, not {expected}.");

        public void AssertAngles(float pitch, float yaw, float within = 0.05f)
        {
            Assert.That(Eye.Angles.X, Is.EqualTo(pitch).Within(within), "The pitch.");
            Assert.That(MathF.IEEERemainder(Eye.Angles.Y - yaw, 360f), Is.EqualTo(0f).Within(within),
                $"The yaw is {Eye.Angles.Y}, not {yaw}.");
            Assert.That(Eye.Angles.Z, Is.Zero, "The roll.");
        }
    }
}
