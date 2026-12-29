using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;
using Overdue.Tools.Flying;

namespace Overdue.Tests
{
    /// <summary>Flying through a map.</summary>
    public sealed class FlightTests
    {
        [Test]
        public void ItGoesWhereItLooksAndTurnsToTheRight()
        {
            var flight = new Flight(Vector3.Zero, 90f);

            flight.Move(1f, 0f, 0f, 10f);
            Near(flight.Place, new Vector3(0f, 10f, 0f));
            flight.Move(0f, 1f, 0f, 10f);
            Near(flight.Place, new Vector3(10f, 10f, 0f));

            flight.Turn(90f, -30f);
            flight.Move(1f, 0f, 0f, 10f);
            Near(flight.Place, new Vector3(18.6603f, 10f, -5f));
            Assert.That(flight.ToEye(90f).Angles, Is.EqualTo(new Vector3(30f, 0f, 0f)));
        }

        [Test]
        public void ItStaysWithoutAWayAndNeverTipsOver()
        {
            var flight = new Flight(Vector3.One, 0f);

            flight.Move(0f, 0f, 0f, 10f);
            flight.Turn(0f, 200f);

            Assert.That(flight.Place, Is.EqualTo(Vector3.One));
            Assert.That(flight.ToEye(90f).Angles.X, Is.EqualTo(-89f));
        }

        [Test]
        public void ItBeginsWhereThePlayerDoesOrInTheMiddle()
        {
            var start = new Dictionary<string, string>
            {
                ["classname"] = "info_player_start", ["origin"] = "  8 -16   32", ["angle"] = " 90",
            };

            Flight atStart = FlightStart.Of(new EmptyMapWith(start));

            Near(atStart.Place, new Vector3(8f, -16f, 56f));
            Assert.That(atStart.ToEye(90f).Angles.Y, Is.EqualTo(90f));
            Near(FlightStart.Of(new EmptyMapWith()).Place, new Vector3(0f, 50f, 0f));
        }

        [Test]
        public void TheLeaderIsPutWhereItHasComeToIfThereIsRoom()
        {
            var level = new Level(new EmptyMapWith()) { Space = new GroundBelow() };
            level.Leader = level.Add(new Dictionary<string, string>());
            level.Leader.Highest = new Vector3(0f, 0f, 64f);
            level.Leader.PutAt(new Vector3(500f, 0f, 1f), Vector3.Zero);

            Assert.That(Landing.Land(level, new Flight(new Vector3(0f, 0f, -200f), 30f)), "He can go on where he was.");
            Near(level.Leader.Place, new Vector3(500f, 0f, 1f));
            Assert.That(Landing.Land(level, new Flight(new Vector3(10f, 20f, 14f), 30f)), "His feet are in the ground.");
            Near(level.Leader.Place, new Vector3(10f, 20f, -10f));
            Assert.That(level.Leader.Angles.Y, Is.EqualTo(30f));

            level.Leader.PutAt(new Vector3(0f, 0f, -200f), Vector3.Zero);
            Assert.That(Landing.Land(level, new Flight(new Vector3(0f, 0f, -200f), 0f)), Is.False);
        }

        [Test]
        public void WhereTheLeaderHasComeInItBeginsIfTheMapHasAStart()
        {
            var start = new Dictionary<string, string> { ["classname"] = "info_player_start", ["origin"] = "8 -16 32" };
            Level Entered(params Dictionary<string, string>[] things)
            {
                var level = new Level(new EmptyMapWith(things));
                level.Leader = level.Add(new Dictionary<string, string>());
                level.Leader.PutAt(new Vector3(100f, 0f, 10f), new Vector3(0f, 45f, 0f));
                return level;
            }

            Flight atAnother = FlightStart.Of(Entered(start));

            Near(atAnother.Place, new Vector3(100f, 0f, 34f));
            Assert.That(atAnother.ToEye(90f).Angles.Y, Is.EqualTo(45f));
            Near(FlightStart.Of(Entered()).Place, new Vector3(0f, 50f, 0f));
            Near(FlightStart.Of(new Level(new EmptyMapWith(start))).Place, new Vector3(8f, -16f, 56f));
        }

        [Test]
        public void WhereMapsAreOnlyLookedAtNobodyIsThereInFlightAndWhoWalksIsNotSeen()
        {
            ILevels levels = LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights());
            var level = new Level(new EmptyMapWith()) { Space = new GroundBelow() };
            Entity clerk = level.Add(new Dictionary<string, string>());
            level.Leader = level.Add(new Dictionary<string, string>());

            UnseenWalker.Enter(level, isWalking: false);
            Assert.That(level.Leader, Is.Null);
            Assert.That(level.Entities, Is.EqualTo(new[] { clerk }));

            var inTheGround = new Flight(new Vector3(0f, 0f, -200f), 0f);
            Assert.That(UnseenWalker.Land(level, levels, "hero", inTheGround), Is.False);
            Assert.That(level.Entities, Is.EqualTo(new[] { clerk }));

            Assert.That(UnseenWalker.Land(level, levels, "hero", new Flight(new Vector3(10f, 20f, 34f), 30f)));
            Near(level.Leader.Place, new Vector3(10f, 20f, 10f));
            Assert.That(level.Leader.Angles.Y, Is.EqualTo(30f));
            Assert.That((level.Leader.Look.IsHidden, level.Leader.Stops), Is.EqualTo((true, Stops.Box)));
        }

        [Test]
        public void ItGoesOnFromAnEye()
        {
            var eye = new Eye(new Vector3(1f, 2f, 3f), new Vector3(20f, 40f, 0f), 90f);

            Assert.That(new Flight(eye).ToEye(90f), Is.EqualTo(eye));
        }

        private static void Near(Vector3 place, Vector3 expected) =>
            Assert.That(Vector3.Distance(place, expected), Is.LessThan(0.001f), $"{place}");

        // All that is below a height of 0 is solid.
        private sealed class GroundBelow : ISpace
        {
            public Meeting Move(Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, in Obstacles obstacles) =>
                new Meeting(
                    1f, to, Vector3.Zero, 0f, null, Matter.None, null, from.Z + lowest.Z < 0f, null, false);

            public Matter At(Vector3 point) => throw new System.NotSupportedException();

            public void FindTouched(Vector3 lowest, Vector3 highest, Stops kind, List<Entity> found) =>
                throw new System.NotSupportedException();
        }

        private sealed class EmptyMapWith : IMap
        {
            public EmptyMapWith(params Dictionary<string, string>[] things)
            {
                Things = things;
            }

            public string Name => "room";

            public IReadOnlyList<IReadOnlyDictionary<string, string>> Things { get; }

            public string ThingsText => string.Empty;

            public IReadOnlyList<Body> Bodies { get; } =
                new[] { new Body(new Vector3(-10f, 0f, -10f), new Vector3(10f, 100f, 10f), new Solid[0]) };

            public IReadOnlyList<Face> Faces { get; } = new Face[0];

            public IReadOnlyList<FogBody> Fogs { get; } = new FogBody[0];

            public ILightmaps Light() => throw new System.NotSupportedException();

            public ISight Sight() => throw new System.NotSupportedException();

            public Vector3 LightAt(Vector3 place, Lights lights) => Vector3.Zero;
        }
    }
}
