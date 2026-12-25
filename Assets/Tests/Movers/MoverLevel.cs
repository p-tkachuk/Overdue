using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Movers;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>
    /// A level of a few things, as it is when somebody enters it, and its movers. What is in it has to be there before
    /// the first tick or use, when the movers take it up. Only those who walk may come later. The words of a thing are
    /// its keys and values in turn: "wait", "1".
    /// </summary>
    internal sealed class MoverLevel
    {
        public const float NEARLY = 0.01f;

        /// <summary>How high over a floor somebody stands on it.</summary>
        public const float OVER = 1f / 32f;

        private static readonly Vector3 LOWEST = new Vector3(-16f, -16f, 0f);
        private static readonly Vector3 HIGHEST = new Vector3(16f, 16f, 64f);

        private readonly MoverMap map = new MoverMap();
        private IMoversRun run;

        public MoverLevel()
        {
            Level = new Level(map);
            Level.Space = new MoverSpace(Level);
            Level.Add(map.Things[0]);
        }

        public Level Level { get; }

        public NotedMachine Machine { get; } = new NotedMachine();

        public HeardRequests Requests { get; } = new HeardRequests();

        public Choices Choices { get; } = new Choices();

        public IMoversRun Run => run ??= Enter();

        /// <summary>Takes the level up once more, as after a save.</summary>
        public void EnterAgain() => run = Enter();

        public void AddBlock(Vector3 lowest, Vector3 highest, Matter matter = Matter.Solid) =>
            map.AddBlock(lowest, highest, matter);

        /// <summary>A floor of the map, 1,000 units to every side.</summary>
        public void AddFloor(float height) =>
            AddBlock(new Vector3(-1000f, -1000f, height - 64f), new Vector3(1000f, 1000f, height));

        public Entity Add(string name, params string[] words)
        {
            var all = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["classname"] = name };
            for (int index = 0; index < words.Length; index += 2)
            {
                all[words[index]] = words[index + 1];
            }

            return Level.Add(all);
        }

        /// <summary>
        /// A body of one block, at the "origin" of its words. One that begins somewhere else has to be put there.
        /// </summary>
        public Entity AddBody(string name, Vector3 lowest, Vector3 highest, params string[] words) =>
            AddBody(map.AddBody(lowest, highest), name, words);

        /// <summary>
        /// A door of 62 by 8 by 98: with the units more of its box 64 long, 10 wide and 100 high.
        /// </summary>
        public Entity AddDoor(params string[] words) =>
            AddBody("func_door", new Vector3(100f, 200f, 0f), new Vector3(162f, 208f, 98f), words);

        /// <summary>A platform of 100 by 100 by 10, whose upper side is at the height of its place.</summary>
        public Entity AddPlatform(string name, params string[] words) => AddMadeOf(Matter.Solid, name, words);

        /// <summary>The same, made of something else.</summary>
        public Entity AddMadeOf(Matter matter, string name, params string[] words) => AddBody(
            map.AddBody(new Vector3(-50f, -50f, -10f), new Vector3(50f, 50f, 0f), matter), name, words);

        /// <summary>
        /// A zone that nobody sees: 100 units to every side of a place on the ground, and as high. Two are far enough
        /// from each other when their places are 300 units apart.
        /// </summary>
        public Entity AddZone(string name, Vector3 place, params string[] words)
        {
            Entity zone = AddBody(name, place - new Vector3(50f, 50f, 0f), place + new Vector3(50f, 50f, 100f), words);
            zone.Stops = Stops.Zone;
            zone.Look.IsHidden = true;
            return zone;
        }

        /// <param name="delay">Null for none.</param>
        public Entity AddRelay(string name, string target, string delay) => delay == null
            ? Add("trigger_relay", "targetname", name, "target", target)
            : Add("trigger_relay", "targetname", name, "target", target, "delay", delay);

        public Entity AddCorner(string name, Vector3 place, params string[] words)
        {
            Entity corner = Add("path_corner", words.Concat(new[]
            {
                "targetname", name, "origin", FormattableString.Invariant($"{place.X} {place.Y} {place.Z}"),
            }).ToArray());
            corner.PutAt(place, Vector3.Zero);
            corner.Lowest = new Vector3(-8f);
            corner.Highest = new Vector3(8f);
            corner.Stops = Stops.Zone;
            corner.Look.IsHidden = true;
            return corner;
        }

        /// <summary>A platform that is a train, at its first corner already.</summary>
        public Entity AddTrain(Entity first, params string[] words)
        {
            Entity train = AddPlatform("func_train", words.Concat(new[]
            {
                "target", first.Words["targetname"],
            }).ToArray());
            train.PutAt(first.Place - train.Lowest, Vector3.Zero);
            return train;
        }

        /// <summary>The one who leads the party, with a box of 32 by 32 by 64 over his place.</summary>
        public Entity AddLeader(Vector3 place, float yaw = 0f)
        {
            Entity leader = AddSomebody(place, Nature.Member);
            leader.PutAt(place, new Vector3(0f, yaw, 0f));
            Level.Leader = leader;
            return leader;
        }

        public Entity AddWalker(Vector3 place) => AddSomebody(place, Nature.Character);

        public Entity AddFlyer(Vector3 place) => AddSomebody(place, Nature.Flyer);

        /// <summary>Lets some ticks pass, as Play does.</summary>
        public void Pass(int ticks)
        {
            IMoversRun movers = Run;
            for (int tick = 0; tick < ticks; tick++)
            {
                Level.Ticks++;
                foreach (Entity entity in Level.Entities)
                {
                    if (entity.Driver == Driver.Mover)
                    {
                        movers.Tick(entity);
                    }
                }
            }
        }

        /// <summary>
        /// Lets some ticks pass with two frames in each, in which the leader touches the zones that he is in, as he
        /// does while he walks or stands.
        /// </summary>
        public void Stay(int ticks)
        {
            for (int tick = 0; tick < ticks; tick++)
            {
                Pass(1);
                TouchZones(Level.Leader);
                TouchZones(Level.Leader);
            }
        }

        /// <summary>One frame of somebody's walk, in which he touches the zones that he is in.</summary>
        public void TouchZones(Entity mover)
        {
            var zones = new List<Entity>();
            var around = new Vector3(2f);
            Level.Space.FindTouched(
                mover.Place + mover.Lowest - around, mover.Place + mover.Highest + around, Stops.Zone, zones);
            foreach (Entity zone in zones)
            {
                Run.Touch(zone, mover);
            }
        }

        /// <summary>Lets ticks pass until something holds, and says how many it took.</summary>
        public int PassUntil(Func<bool> holds, int most = 1000)
        {
            for (int ticks = 0; ticks <= most; ticks++)
            {
                if (holds())
                {
                    return ticks;
                }

                Pass(1);
            }

            throw new AssertionException($"It is not so after {most} ticks.");
        }

        public void Use(Entity used, Entity user = null) => Run.Use(used, user);

        public static void AssertNear(Vector3 actual, Vector3 expected, float nearly = NEARLY) =>
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(nearly), $"{actual} is not {expected}");

        /// <summary>
        /// Times may be met to a tick, and a thing that is used may lose one more before it sets out.
        /// </summary>
        public static void AssertTook(int actual, int expected) =>
            Assert.That(actual, Is.InRange(expected - 1, expected + 2), "ticks");

        private IMoversRun Enter() => MoversUnderTest.Create(Requests, Machine, Choices).Enter(Level);

        private Entity AddBody(int body, string name, string[] words)
        {
            Vector3 lowest = map.Bodies[body].Lowest;
            Vector3 highest = map.Bodies[body].Highest;
            Entity entity = Add(name, words.Concat(new[] { "model", $"*{body}" }).ToArray());
            entity.Look.Body = body;
            entity.Lowest = lowest - Vector3.One;
            entity.Highest = highest + Vector3.One;
            entity.Stops = Stops.Body;
            entity.PutAt(PlaceOf(entity), Vector3.Zero);
            return entity;
        }

        private Entity AddSomebody(Vector3 place, Nature nature)
        {
            var kind = new EntityKind("clerk", nature, lowest: LOWEST, highest: HIGHEST, isSolid: true);
            var words = new Dictionary<string, string> { ["classname"] = "clerk" };
            Entity entity = Level.Add(words, kind);
            entity.PutAt(place, Vector3.Zero);
            entity.Lowest = LOWEST;
            entity.Highest = HIGHEST;
            entity.Stops = Stops.Box;
            return entity;
        }

        private static Vector3 PlaceOf(Entity entity)
        {
            if (!entity.Words.TryGetValue("origin", out string text))
            {
                return Vector3.Zero;
            }

            float[] parts = text.Split(' ')
                .Select(part => float.Parse(part, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            return new Vector3(parts[0], parts[1], parts[2]);
        }
    }
}
