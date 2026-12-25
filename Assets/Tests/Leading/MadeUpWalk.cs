using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A leader in a level of a few solids, whom a test walks about. He is 24 units wide and 64 high.
    /// </summary>
    internal sealed class MadeUpWalk
    {
        public const string FORWARD = "forward";
        public const string BACK = "back";
        public const string LEFT = "moveleft";
        public const string RIGHT = "moveright";
        public const string SLOWLY = "speed";

        /// <summary>From the middle of his box to its sides.</summary>
        public const float HALF_WIDTH = 12f;

        private static readonly Dictionary<string, string> NO_WORDS = new Dictionary<string, string>();

        private readonly MapOfBodies map;

        public MadeUpWalk(params Solid[] solids)
        {
            map = new MapOfBodies(solids);
            Level = new Level(map);
            Level.Leader = AddSomebody(new Vector3(0f, 0f, 0.05f));
            Level.Leader.Lowest = new Vector3(-HALF_WIDTH, -HALF_WIDTH, 0f);
            Level.Leader.Highest = new Vector3(HALF_WIDTH, HALF_WIDTH, 64f);
        }

        public int FramesPerSecond { get; set; } = 60;

        public Level Level { get; }

        public Entity Leader => Level.Leader;

        public Clock Clock { get; } = new Clock();

        public Holds Holds { get; } = new Holds();

        public MadeUpKeys Keys { get; } = new MadeUpKeys();

        public MadeUpSettings Settings { get; } = new MadeUpSettings();

        public NumberCommands Console { get; } = new NumberCommands();

        public MadeUpMovers Movers { get; } = new MadeUpMovers();

        /// <summary>Which way the player looks.</summary>
        public float Yaw { get; set; }

        /// <summary>Whether the time stands still.</summary>
        public bool IsStill { get; set; }

        /// <summary>What happens in each tick before the leader's frame; null for nothing.</summary>
        public Action Tick { get; set; }

        /// <summary>Null before the first frame.</summary>
        public ILeaderWalkRun Run { get; private set; }

        /// <summary>His speed along the ground.</summary>
        public float Speed => new Vector2(Leader.Velocity.X, Leader.Velocity.Y).Length();

        public Entity AddSomebody(Vector3 place)
        {
            Entity entity = Level.Add(NO_WORDS);
            entity.PutAt(place, Vector3.Zero);
            entity.Lowest = new Vector3(-16f, -16f, 0f);
            entity.Highest = new Vector3(16f, 16f, 64f);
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

        public Entity AddZone(Vector3 lowest, Vector3 highest)
        {
            Entity entity = Level.Add(NO_WORDS);
            entity.Lowest = lowest;
            entity.Highest = highest;
            entity.Stops = Stops.Zone;
            return entity;
        }

        /// <summary>Puts him somewhere, at rest.</summary>
        public MadeUpWalk At(float x, float y, float z = 0.05f)
        {
            Leader.PutAt(new Vector3(x, y, z), Leader.Angles);
            Leader.Velocity = Vector3.Zero;
            return this;
        }

        public MadeUpWalk Hold(params string[] buttons)
        {
            Keys.Hold(buttons);
            return this;
        }

        public void Begin()
        {
            if (Run == null)
            {
                Level.Space = LeaderUnderTest.Space().Enter(Level);
                Run = LeaderUnderTest.Create(Clock, Holds, Keys, Settings, Console, () => Level).Enter(Level, Movers);
            }
        }

        public MadeUpWalk Frame()
        {
            Begin();
            Clock.Advance(1f / FramesPerSecond, IsStill, isBattleStill: false);
            if (Clock.IsTick)
            {
                Level.Ticks++;
                Tick?.Invoke();
            }

            Movers.Touched.Clear();
            Run.Frame(Yaw);
            return this;
        }

        public MadeUpWalk Go(float seconds)
        {
            int frames = (int)MathF.Round(seconds * FramesPerSecond);
            for (int frame = 0; frame < frames; frame++)
            {
                Frame();
            }

            return this;
        }

        /// <summary>Goes on until something is so.</summary>
        /// <returns>The seconds that took.</returns>
        public float GoUntil(Func<bool> isSo, float atMost = 5f)
        {
            float seconds = 0f;
            while (!isSo())
            {
                Assert.That(seconds, Is.LessThan(atMost), $"He is at {Leader.Place} with {Leader.Velocity}.");
                Frame();
                seconds += 1f / FramesPerSecond;
            }

            return seconds;
        }

        // What his box meets when it is moved up or down from where he is.
        private Meeting Move(float up)
        {
            const Matter WALLS = Matter.Solid | Matter.Window | Matter.PlayerFence;
            var obstacles = new Obstacles(WALLS, WALLS | Matter.Somebody, Leader);
            Vector3 place = Leader.Place;
            return Level.Space.Move(
                place, place + new Vector3(0f, 0f, up), Leader.Lowest, Leader.Highest, obstacles);
        }

        /// <summary>Whether his box is in nothing that stops him.</summary>
        public bool IsFree => !Move(0f).BeginsInside;

        /// <summary>Whether something is right under him on which he can stand.</summary>
        public bool IsOnGround => Move(-0.25f).Normal.Z > 0.7f;

        /// <summary>The entity that he stands on; null for the map and for nothing.</summary>
        public Entity Ground => Move(-0.25f).Entity;

        /// <summary>How far he gets over the ground in a second, on the average.</summary>
        public float Pace(float seconds = 1f)
        {
            Vector3 before = Leader.Place;
            Go(seconds);
            Vector3 way = Leader.Place - before;
            return new Vector2(way.X, way.Y).Length() / seconds;
        }
    }
}
