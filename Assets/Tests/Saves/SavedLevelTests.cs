using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Saves;

namespace Overdue.Tests
{
    /// <summary>What belongs to the level and to nobody in it.</summary>
    internal sealed class SavedLevelTests : SaveTestBase
    {
        [Test]
        public void TheLevelGoesOnInItsTickWithItsMusicAndWeather()
        {
            var map = new SavedMap();
            Level level = Read(new WrittenSave(map) { Ticks = 7792 }).Level(map);

            Assert.That(level.Map, Is.SameAs(map));
            Assert.That(level.Ticks, Is.EqualTo(7792));
            Assert.That(level.Lights.Step, Is.EqualTo(7792));
            Assert.That(level.Music, Is.EqualTo("mp3/harbour/waves.mp3"));
            Assert.That(level.Weather, Is.SameAs(Parts.Weathers.Weather));
        }

        [Test]
        public void WhereNoMusicPlayedThereIsNone()
        {
            var map = new SavedMap();
            Assert.That(Read(new WrittenSave(map) { Music = null }).Level(map).Music, Is.Null);
        }

        [Test]
        public void AnotherMapIsRefused()
        {
            var map = new SavedMap("message", "Caf\u00e9 at the harbour");
            ISave save = Read(new WrittenSave(map));

            Assert.That(save.Level(map), Is.Not.Null);
            Assert.Throws<InvalidDataException>(() => save.Level(new SavedMap("message", "Cafe at the harbour")));
        }

        [Test]
        public void TheLeaderIsTheFirstEntity()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            save.Leader.Three(1860, new Vector3(100f, -20f, 0f));
            Level level = Read(save).Level(map);

            Assert.That(level.Leader, Is.SameAs(level.Find(1)));
            Assert.That(level.Leader.Velocity, Is.EqualTo(new Vector3(100f, -20f, 0f)));
        }

        [Test]
        public void TheLeaderIsTheOneWhomThePlayerLeads()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map).With(
                new WrittenEntity(5, "member").Whole(1708, 1).Three(1860, new Vector3(0f, 30f, 0f)).Walks((3, 2)));
            save.Leader.Whole(1708, 0).Three(1860, new Vector3(100f, -20f, 0f)).Walks((3, 2));
            Level level = Read(save).Level(map);

            Assert.That(level.Leader, Is.SameAs(level.Find(5)));
            Assert.That(level.Leader.Velocity, Is.EqualTo(new Vector3(0f, 30f, 0f)));
            Assert.That(level.Find(1).Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(level.Find(1).Walk.Follows, Is.SameAs(level.Leader));
            Assert.That(level.Leader.Walk.Follows, Is.Null);
        }

        [Test]
        public void ALevelCanBeWithoutALeader()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            save.Entities.RemoveAt(1);

            Assert.That(Read(save).Level(map).Leader, Is.Null);
        }

        [Test]
        public void LampsAreOutAsTheyWere()
        {
            var map = new SavedMap();
            foreach (string style in new[] { "32", "33", "34", "5" })
            {
                map.With("classname", "light", "targetname", "lamp", "style", style);
            }

            var save = new WrittenSave(map).WithLamp(32, "a").WithLamp(33, "m").WithLamp(5, "a").WithLamp(40, "a")
                .With(Enumerable.Range(2, 4).Select(number => new WrittenEntity(number, "light")).ToArray());

            Assert.That(Read(save).Level(map).Lights.Out, Is.EquivalentTo(new[] { 32 }));
        }

        [Test]
        public void TheLampOfTheWorldIsAsTheMapHasItUntilSomebodyChangesIt()
        {
            var map = new SavedMap("rgb", "0.5 0.25 1", "angles", "-30 90 0");
            Lamp lamp = LevelOf(map).Lamp;

            Assert.That(lamp.Color, Is.EqualTo(new Vector3(0.5f, 0.25f, 1f)));
            Assert.That(lamp.Direction, Is.EqualTo(new Vector3(-30f, 90f, 0f)));
        }

        [Test]
        public void TheLampOfTheWorldKeepsWhatItWasChangedTo()
        {
            var map = new SavedMap("rgb", "0.5 0.25 1", "angles", "-30 90 0");
            var save = new WrittenSave(map);
            save.World.Three(48, new Vector3(0.000025f, 1.5f, 0f));
            Lamp changedColor = Read(save).Level(map).Lamp;
            save.World.Three(48, Vector3.Zero).Three(136, new Vector3(-45.5f, 180f, 0f));
            Lamp changedAngles = Read(save).Level(map).Lamp;

            Assert.That(Vector3.Distance(changedColor.Color, new Vector3(0.000025f, 1.5f, 0f)), Is.LessThan(0.000002f));
            Assert.That(changedColor.Direction, Is.EqualTo(new Vector3(-30f, 90f, 0f)));
            Assert.That(changedAngles.Color, Is.EqualTo(new Vector3(0.5f, 0.25f, 1f)));
            Assert.That(changedAngles.Direction, Is.EqualTo(new Vector3(-45.5f, 180f, 0f)));
        }

        [Test]
        public void EveryoneInTheLampHasThatOfTheLevel()
        {
            var map = new SavedMap().With("classname", "crate").With("classname", "crate");
            Level level = LevelOf(
                map, new WrittenEntity(2, "crate").Whole(104, 0x800), new WrittenEntity(3, "crate"));

            Assert.That(level.Find(2).Look.Lighting.Lamp, Is.SameAs(level.Lamp));
            Assert.That(level.Find(3).Look.Lighting.Lamp, Is.Null);
        }

        [Test]
        public void TheSpaceIsAskedForOnceWhenAllAreThere()
        {
            var map = new SavedMap()
                .With("classname", "func_door", "model", "*1", "target", "way")
                .With("classname", "func_areaportal", "targetname", "way", "style", "3");
            Level level = LevelOf(
                map, new WrittenEntity(2, "func_door").Model("*1").Target("way").Whole(1988, 0),
                new WrittenEntity(3, "func_areaportal").Named("way"));

            Assert.That(level.Space, Is.Not.Null);
            Assert.That(Parts.Collision.Asked, Is.EqualTo(new[] { (4, 1, true) }));
        }

        [Test]
        public void EntitiesGoByTheirNumbersWhereverTheyStandInTheFile()
        {
            Level level = LevelOf(
                new SavedMap(), new WrittenEntity(40, "crate"), new WrittenEntity(7, "crate"),
                new WrittenEntity(12, "crate"));

            Assert.That(level.Entities.Select(one => one.Number), Is.EqualTo(new[] { 0, 1, 7, 12, 40 }));
        }
    }
}
