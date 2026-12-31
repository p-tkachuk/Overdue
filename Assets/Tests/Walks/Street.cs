using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Walks;

namespace Overdue.Tests
{
    /// <summary>
    /// A level with a floor at height 0, in which somebody walks. He is 32 units wide and 64 high. All that a test puts
    /// in has to be there before the first tick. The words of a thing are its keys and values in turn: "wait", "1".
    /// </summary>
    internal sealed class Street
    {
        /// <summary>How high over a floor somebody stands on it.</summary>
        public const float OVER = 1f / 32f;

        public const float HALF_WIDTH = 16f;

        private static readonly string[] NOT_BY_CHANCE = { "norandom", "1" };

        private readonly StreetMap map = new StreetMap();
        private readonly int seed;
        private IWalksRun run;

        /// <param name="hasFloor">Whether there is a floor that has no end.</param>
        public Street(bool hasFloor = true, int seed = 1)
        {
            this.seed = seed;
            map.Build(hasFloor ? new[] { MadeUpSolids.Floor(0f) } : Array.Empty<Solid>());
            Level = new Level(map);
        }

        public Level Level { get; }

        public Holds Holds { get; } = new Holds();

        public StreetMovers Movers { get; } = new StreetMovers();

        public StreetRequests Requests { get; } = new StreetRequests();

        /// <summary>The space of the level since it was last taken up.</summary>
        public CountedSpace Space { get; private set; }

        public IWalksRun Run => run ?? Enter();

        /// <summary>Takes the level up, or takes it up once more, as after a save.</summary>
        public IWalksRun Enter()
        {
            Space = new CountedSpace(WalksUnderTest.Space().Enter(Level));
            Level.Space = Space;
            return run = WalksUnderTest.Create(new Dice(seed), Requests, Holds).Enter(Level, Movers);
        }

        public void Build(Vector3 lowest, Vector3 highest, Matter matter = Matter.Solid) =>
            map.Build(MadeUpSolids.Block(lowest, highest, matter));

        public void Build(Solid solid) => map.Build(solid);

        public Entity AddCorner(string name, Vector3 place, params string[] words)
        {
            Entity corner = Add("path_corner", null, words.Concat(new[]
            {
                "targetname", name, "origin", FormattableString.Invariant($"{place.X} {place.Y} {place.Z}"),
            }).ToArray());
            corner.PutAt(place, Vector3.Zero);
            corner.Lowest = new Vector3(-8f);
            corner.Highest = new Vector3(8f);
            corner.Stops = Stops.Zone;
            return corner;
        }

        /// <summary>Corners at some places on the floor, "c0", "c1" and so on, the last leading to the first.</summary>
        public void AddRound(params Vector3[] places)
        {
            for (int index = 0; index < places.Length; index++)
            {
                AddCorner("c" + index, places[index], "target", "c" + (index + 1) % places.Length);
            }
        }

        /// <summary>One who stands at a place and walks from there to a corner, not to one by chance.</summary>
        public Entity AddWalker(string target, Vector3 place, float speed = 8f, params string[] words) =>
            AddSomebody(target, place, speed, Nature.Character, words.Concat(NOT_BY_CHANCE).ToArray());

        public Entity AddSomebody(
            string target, Vector3 place, float speed = 8f, Nature nature = Nature.Character, params string[] words)
        {
            var lowest = new Vector3(-HALF_WIDTH, -HALF_WIDTH, 0f);
            var highest = new Vector3(HALF_WIDTH, HALF_WIDTH, 64f);
            var kind = new EntityKind("clerk", nature, lowest: lowest, highest: highest, isSolid: true, speed: speed);
            string[] own = target == null ? words : words.Concat(new[] { "target", target }).ToArray();
            Entity entity = Add("clerk", kind, own);
            entity.PutAt(place + new Vector3(0f, 0f, OVER), Vector3.Zero);
            entity.Lowest = lowest;
            entity.Highest = highest;
            entity.Stops = Stops.Box;
            return entity;
        }

        /// <summary>The one who leads, in nobody's way unless he is put there.</summary>
        public Entity AddLeader(Vector3 place)
        {
            Entity leader = AddSomebody(null, place, nature: Nature.Member);
            Level.Leader = leader;
            leader.Take(Driver.Keys);
            return leader;
        }

        /// <summary>A dialog has the leader, so that he goes where he is sent.</summary>
        public void HaveLeader() => Holds.Take(Holder.Talk, Things.Leader);

        /// <summary>The player has him again.</summary>
        public void LetGoOfLeader() => Holds.LetGo(Holder.Talk, Things.Leader);

        /// <summary>A body of one block, which is where the block is as long as its place is nothing.</summary>
        public Entity AddBody(string name, Vector3 lowest, Vector3 highest, params string[] words)
        {
            Entity entity = Add(name, null, words);
            entity.Look.Body = map.Add(MadeUpSolids.Block(lowest, highest));
            entity.Lowest = lowest - Vector3.One;
            entity.Highest = highest + Vector3.One;
            entity.Stops = Stops.Body;
            return entity;
        }

        public Entity AddZone(Vector3 lowest, Vector3 highest, params string[] words)
        {
            Entity zone = Add("trigger_multiple", null, words);
            zone.Lowest = lowest;
            zone.Highest = highest;
            zone.Stops = Stops.Zone;
            return zone;
        }

        /// <summary>A net over the ground, from its box around a place.</summary>
        public Entity AddNet(Vector3 place, Vector3 lowest, Vector3 highest, params string[] words)
        {
            string Write(Vector3 one) => FormattableString.Invariant($"{one.X} {one.Y} {one.Z}");
            Entity net = Add("path_grid_center", null, words.Concat(new[]
            {
                "origin", Write(place), "mins", Write(lowest), "maxs", Write(highest),
            }).ToArray());
            net.PutAt(place, Vector3.Zero);
            return net;
        }

        /// <summary>The player walks the leader to a place, and a tick passes with each step.</summary>
        public Street Lead(Vector3 to, float step = 24f)
        {
            Entity leader = Level.Leader;
            to.Z += OVER;
            while (Vector3.Distance(leader.Place, to) > 0.01f)
            {
                Vector3 way = to - leader.Place;
                way = way.Length() > step ? Vector3.Normalize(way) * step : way;
                float yaw = MathF.Atan2(way.Y, way.X) * 180f / MathF.PI;
                leader.StepTo(leader.Place + way, new Vector3(0f, yaw, 0f));
                leader.Velocity = way * 10f;
                Pass();
            }

            leader.Velocity = Vector3.Zero;
            return this;
        }

        /// <summary>Lets some ticks pass, as Play does.</summary>
        public Street Pass(int ticks = 1)
        {
            IWalksRun walks = Run;
            for (int tick = 0; tick < ticks; tick++)
            {
                Level.Ticks++;
                foreach (Entity entity in Level.Entities)
                {
                    if (entity.Driver == Driver.Walk)
                    {
                        walks.Tick(entity);
                    }
                }
            }

            return this;
        }

        /// <summary>Lets ticks pass until something is so, and says how many it took.</summary>
        public int Until(Func<bool> isSo, int atMost = 200)
        {
            for (int ticks = 0; ticks <= atMost; ticks++)
            {
                if (isSo())
                {
                    return ticks;
                }

                Pass();
            }

            throw new AssertionException($"It is not so after {atMost} ticks.");
        }

        /// <summary>Where somebody was after each of so many ticks, and before the first.</summary>
        public List<Vector3> Watch(Entity who, int ticks)
        {
            Enter();
            var places = new List<Vector3> { who.Place };
            for (int tick = 0; tick < ticks; tick++)
            {
                Pass();
                places.Add(who.Place);
            }

            return places;
        }

        /// <summary>How far two places are from each other over the ground.</summary>
        public static float Between(Vector3 one, Vector3 other) =>
            new Vector2(one.X - other.X, one.Y - other.Y).Length();

        /// <summary>By how many degrees two yaws differ, whichever way round.</summary>
        public static float Apart(float one, float other) => MathF.Abs(MathF.IEEERemainder(one - other, 360f));

        private Entity Add(string name, EntityKind kind, params string[] words)
        {
            var all = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["classname"] = name };
            for (int index = 0; index < words.Length; index += 2)
            {
                all[words[index]] = words[index + 1];
            }

            return Level.Add(all, kind);
        }
    }
}
