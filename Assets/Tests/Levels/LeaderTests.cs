using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    public sealed class LeaderTests
    {
        private const string START = "info_player_start";

        [Test]
        public void TheLeaderIsTheFirstEntity()
        {
            Level level = Enter(new Arrival { Leader = "HERO" }, new WrittenMap().With("classname", "coin"));

            Assert.That(level.Leader, Is.SameAs(level.Find(1)));
            Assert.That(level.Leader.Kind.Name, Is.EqualTo("hero"));
            Assert.That(level.Find(2).Words["classname"], Is.EqualTo("coin"));
        }

        [Test]
        public void HeIsMadeByTheTable()
        {
            Entity leader = Enter(new Arrival { Leader = "hero" }, new WrittenMap()).Leader;

            Assert.That(leader.Words["classname"], Is.EqualTo("hero"));
            Assert.That(leader.Words["sequence"], Is.EqualTo("7:1"));
            Assert.That(leader.Look.Model, Is.EqualTo("models/box.md2"));
            Assert.That(leader.Highest, Is.EqualTo(new Vector3(8f, 8f, 16f)));
            Assert.That(leader.Stops, Is.EqualTo(Stops.Box));
        }

        [Test]
        public void TheLampOfTheWorldShinesOnHim()
        {
            Level level = Enter(
                new Arrival { Leader = "lantern" },
                new WrittenMap().With("classname", "worldspawn", MadeUpLights.OF_WORLD, "7"));

            Assert.That(level.Leader.Look.Lighting.Lamp, Is.SameAs(level.Lamp));
        }

        [TestCase(null)]
        [TestCase("nobody_knows_him")]
        public void WithoutOneThereIsNoFirstEntity(string leader)
        {
            Level level = Enter(new Arrival { Leader = leader }, new WrittenMap().With("classname", "coin"));

            Assert.That(level.Leader, Is.Null);
            Assert.That(level.Find(1), Is.Null);
            Assert.That(level.Find(2).Words["classname"], Is.EqualTo("coin"));
        }

        [TestCase("fromstreet", 2)]
        [TestCase("FromCellar", 4)]
        [TestCase("fromattic", 2)]
        [TestCase(null, 3)]
        [TestCase("", 3)]
        public void HeBeginsAtTheStartThatWasAskedFor(string entrance, int start)
        {
            Level level = Enter(
                new Arrival { Leader = "hero", Entrance = entrance },
                new WrittenMap()
                    .With("classname", START, "targetname", "fromstreet", "origin", "100 0 0", "angle", "90")
                    .With("classname", START, "origin", "200 0 0", "angle", "180")
                    .With("classname", START, "targetname", "fromcellar", "origin", "300 0 0", "angle", "270"));

            Assert.That(level.Leader.Place, Is.EqualTo(level.Find(start).Place));
            Assert.That(level.Leader.PlaceBefore, Is.EqualTo(level.Leader.Place));
            Assert.That(level.Leader.Angles, Is.EqualTo(level.Find(start).Angles));
        }

        [Test]
        public void WithoutANameItIsTheFirstIfAllHaveOne()
        {
            Level level = Enter(
                new Arrival { Leader = "hero" },
                new WrittenMap()
                    .With("classname", START, "targetname", "fromstreet", "origin", "100 0 0")
                    .With("classname", START, "targetname", "fromcellar", "origin", "300 0 0"));

            Assert.That(level.Leader.Place, Is.EqualTo(level.Find(2).Place));
        }

        [Test]
        public void HeStandsWhereTheStartHasComeDown()
        {
            Level level = Enter(
                new Arrival { Leader = "hero" },
                new WrittenMap().WithFloor(0f).With("classname", START, "origin", "0 0 50"));

            Assert.That(level.Leader.Place, Is.EqualTo(level.Find(2).Place));
            Assert.That(level.Leader.Place.Z, Is.EqualTo(0f).Within(0.1f));
        }

        [Test]
        public void HeHoldsNobodyWhoComesDown()
        {
            Level level = Enter(
                new Arrival { Leader = "hero" },
                new WrittenMap().WithFloor(0f)
                    .With("classname", START, "origin", "0 0 0").With("classname", "clerk", "origin", "0 0 50"));

            Assert.That(level.Find(3).Place.Z, Is.EqualTo(0f).Within(0.1f));
        }

        private static Level Enter(Arrival arrival, WrittenMap map) =>
            LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights()).Enter(map, arrival);
    }
}
