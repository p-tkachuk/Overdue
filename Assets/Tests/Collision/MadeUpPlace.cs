using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// A level of a few solids and entities, and what is asked of it. All bodies have to be there before the first
    /// question; entities may come and go.
    /// </summary>
    internal sealed class MadeUpPlace
    {
        public const float GAP = 1f / 32f;
        public const float NEARLY = 0.01f;

        private static readonly Dictionary<string, string> NO_WORDS = new Dictionary<string, string>();

        private readonly SolidMap map;
        private ISpace space;

        /// <param name="solids">What the map itself is made of.</param>
        public MadeUpPlace(params Solid[] solids)
        {
            map = new SolidMap(solids);
            Level = new Level(map);
        }

        public Level Level { get; }

        public ISpace Space => space ??= CollisionUnderTest.Create().Enter(Level);

        /// <summary>Everything that is solid stops it, and so does everybody.</summary>
        public static Obstacles All { get; } = Stopping(Matter.Solid);

        public static Obstacles Stopping(Matter matter, Entity except = null) =>
            new Obstacles(matter, matter | Matter.Somebody, except);

        /// <summary>Somebody with a box of 32 by 32 by 64 over where he stands.</summary>
        public Entity AddSomebody(Vector3 place)
        {
            Entity entity = Level.Add(NO_WORDS);
            entity.PutAt(place, Vector3.Zero);
            entity.Lowest = new Vector3(-16, -16, 0);
            entity.Highest = new Vector3(16, 16, 64);
            entity.Stops = Stops.Box;
            return entity;
        }

        /// <summary>A body of the map's with an entity that it belongs to.</summary>
        public Entity AddBody(Vector3 place, Vector3 angles, params Solid[] solids)
        {
            Entity entity = Level.Add(NO_WORDS);
            entity.Look.Body = map.Add(solids);
            entity.Lowest = map.Bodies[entity.Look.Body].Lowest;
            entity.Highest = map.Bodies[entity.Look.Body].Highest;
            entity.Stops = Stops.Body;
            entity.PutAt(place, angles);
            return entity;
        }

        /// <summary>Moves a box of 32 by 32 by 64 that stands on its place.</summary>
        public Meeting Walk(Vector3 from, Vector3 to) => Walk(from, to, All);

        public Meeting Walk(Vector3 from, Vector3 to, in Obstacles obstacles) =>
            Space.Move(from, to, new Vector3(-16, -16, 0), new Vector3(16, 16, 64), obstacles);

        public Meeting Look(Vector3 from, Vector3 to) => Look(from, to, All);

        public Meeting Look(Vector3 from, Vector3 to, in Obstacles obstacles) =>
            Space.Move(from, to, Vector3.Zero, Vector3.Zero, obstacles);

        public static void AssertNear(Vector3 actual, Vector3 expected) =>
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(NEARLY), $"{actual} is not {expected}");

        public static void AssertWentAllTheWay(in Meeting meeting, Vector3 to)
        {
            Assert.That(meeting.IsStopped, Is.False, $"stopped at {meeting.Place} by {meeting.Normal}");
            Assert.That(meeting.Share, Is.EqualTo(1f));
            Assert.That(meeting.Place, Is.EqualTo(to));
        }

        /// <summary>A map that has only bodies.</summary>
        private sealed class SolidMap : IMap
        {
            private readonly List<Body> bodies = new List<Body>();

            public SolidMap(Solid[] solids) => Add(solids);

            public string Name => "madeup";

            public IReadOnlyList<Body> Bodies => bodies;

            public IReadOnlyList<IReadOnlyDictionary<string, string>> Things => throw new NotSupportedException();

            public string ThingsText => throw new NotSupportedException();

            public IReadOnlyList<Face> Faces => throw new NotSupportedException();

            public IReadOnlyList<FogBody> Fogs => throw new NotSupportedException();

            public int Add(Solid[] solids)
            {
                IEnumerable<Vector3> lowest = solids.Select(MadeUpSolids.LowestOf).DefaultIfEmpty();
                IEnumerable<Vector3> highest = solids.Select(MadeUpSolids.HighestOf).DefaultIfEmpty();
                bodies.Add(new Body(lowest.Aggregate(Vector3.Min), highest.Aggregate(Vector3.Max), solids));
                return bodies.Count - 1;
            }

            public ILightmaps Light() => throw new NotSupportedException();

            public ISight Sight() => throw new NotSupportedException();

            public Vector3 LightAt(Vector3 place, Lights lights) => throw new NotSupportedException();
        }
    }
}
