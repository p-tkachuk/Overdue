using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What a kind gives to a new block, and the block about how somebody walks.</summary>
    internal sealed class NewKindTests : NewTestBase
    {
        private const int ALWAYS = int.MinValue, PEOPLE = 0x2030003, ON_GROUND = 0x40000000;

        [TestCase("thing", 0, 0, 0, 0, ALWAYS, 0)]
        [TestCase("pickup", 0, 0, 0x2000, 0, ALWAYS, 0)]
        [TestCase("chest", 0, 0, 0x4000, 0, ALWAYS, 0)]
        [TestCase("nest", 0, 0, 0, 0, 0, 0)]
        [TestCase("puppet", 1, 0, 0, 0, ALWAYS, 0)]
        [TestCase("character", 5, PEOPLE, 0, 4, ALWAYS, 0)]
        [TestCase("runner", 5, PEOPLE, 0, 4, ALWAYS | 0x20, 0)]
        [TestCase("member", 5, PEOPLE, 0x10000, 4, ALWAYS, 0)]
        [TestCase("scavenger", 5, PEOPLE, 0, 0, ALWAYS, 0)]
        [TestCase("flyer", 6, PEOPLE, 1, 4, ALWAYS | 0x20000000, 23)]
        [TestCase("floater", 10, 0x2030023, 0, 0, ALWAYS, 0)]
        [TestCase("hoverer", 11, 0, 0, 0, ALWAYS, 0)]
        [TestCase("roller", 12, 0, 0, 0, ALWAYS, 0)]
        [TestCase("keyitem", 5, PEOPLE, 0, 0, ALWAYS, 0)]
        [TestCase("sprite", 8, 0x2000003, 0, 0, 0x4002000, 0)]
        public void ItsNatureIsInNumbersAndBits(string name, int moves, int stoppedBy, int bits, int kind, int look, int next)
        {
            UnpackedSave.SavedNumbers one = Made("classname", name);

            Assert.That((one.Whole(204), one.Whole(196), one.Whole(208), one.Whole(192), one.Whole(100), one.Whole(1696), one.Float(1772)),
                Is.EqualTo((moves, stoppedBy, bits, kind, look, next, 0f)));
            Assert.That((one.Whole(1692), one.Whole(1700), one.Whole(1704)), Is.EqualTo((0, 0, 0)));
        }

        [TestCase("character", 76)]
        [TestCase("member", 76)]
        [TestCase("flyer", 76)]
        [TestCase("scavenger", 0)]
        [TestCase("crate", 0)]
        public void WhoHasATargetIsTouched(string name, int touched) =>
            Assert.That(Made("classname", name, "target", "path").Whole(1700), Is.EqualTo(touched));

        [Test]
        public void HisGaitGoesWithHisSize()
        {
            UnpackedSave.SavedNumbers runner = Made(one =>
            {
                one.Look.Scale = new Vector3(1f, 2f, 3f);
                one.PutAt(default, new Vector3(0f, 77.5f, 0f));
            }, "classname", "runner");

            Assert.That((runner.Float(40), runner.Float(44), runner.Float(1724), runner.Float(1720)), Is.EqualTo((80f, 180f, 8f, 77.5f)));
        }

        [TestCase("floater")]
        [TestCase("hoverer")]
        [TestCase("roller")]
        public void WhoFloatsHoversOrRollsHasHisSpeedAndHisYaw(string name)
        {
            UnpackedSave.SavedNumbers one = Made(some => some.PutAt(default, new Vector3(0f, 77.5f, 0f)), "classname", name);

            Assert.That((one.Float(1724), one.Float(1720)), Is.EqualTo((5f, 77.5f)));
        }

        [TestCase("character", null, 0)]
        [TestCase("member", null, 0)]
        [TestCase("scavenger", null, 0)]
        [TestCase("keyitem", null, 0)]
        [TestCase("character", 1, 1)]
        public void WhoWalksStandsOnWhatIsRightBelowHim(string name, int? floorIs, int standsOn)
        {
            Parts.Collision.Floor = 0f;
            Parts.Collision.FloorIs = floorIs;

            UnpackedSave.SavedNumbers one = Made(some => some.PutAt(new Vector3(0f, 0f, 3f), default), "classname", name);

            Assert.That((one.Whole(100) & ON_GROUND, one.Whole(1652)), Is.EqualTo((ON_GROUND, standsOn)));
        }

        [TestCase("character", 5f)]
        [TestCase("flyer", 3f)]
        [TestCase("crate", 3f)]
        [TestCase("floater", 3f)]
        public void NobodyElseStandsOnAnything(string name, float above)
        {
            Parts.Collision.Floor = 0f;

            UnpackedSave.SavedNumbers one = Made(some => some.PutAt(new Vector3(0f, 0f, above), default), "classname", name);

            Assert.That((one.Whole(100) & ON_GROUND, one.Whole(1652)), Is.EqualTo((0, NOBODY)));
        }

        [TestCase("crate")]
        [TestCase("scavenger")]
        public void OthersHaveNoGait(string name)
        {
            UnpackedSave.SavedNumbers one = Made(some => some.PutAt(default, new Vector3(0f, 77.5f, 0f)), "classname", name);

            Assert.That((one.Float(40), one.Float(44), one.Float(1724), one.Float(1720)), Is.EqualTo((0f, 0f, 0f, 0f)));
        }

        [TestCase("runner", 8f, 3.84718871f)]
        [TestCase("flyer", 5f, 3.10667467f)]
        public void WhoWalksHasABlockOfNumbers(string name, float speed, float eased)
        {
            UnpackedSave.SavedNumbers walk = Walk(_ => { }, "classname", name);

            var wanted = new (int At, float Value)[]
            {
                (5, 4f * eased), (6, 0.5f), (7, 24f), (8, 24f), (9, eased), (10, 0.6f), (11, speed), (12, speed / 2f),
            };
            Assert.That((walk.Whole(0), walk.Whole(4)), Is.EqualTo((1, 2)));
            Assert.That(wanted.Select(one => walk.Float(one.At * 4) - one.Value), Is.All.InRange(-0.0001f, 0.0001f));
            Assert.That(Enumerable.Range(13, 96).Concat(new[] { 2, 3, 4 }).Where(at => walk.Whole(at * 4) != 0), Is.Empty);
        }

        [Test]
        public void AScavengerLooksForLitterInItsBlock()
        {
            UnpackedSave.SavedNumbers walk = Walk(_ => { }, "classname", "scavenger");

            Assert.That((walk.Whole(0), walk.Whole(4), walk.Whole(3 * 4), walk.Text(13 * 4)), Is.EqualTo((1, 2, 5, "item_trash")));
            Assert.That(Enumerable.Range(5, 8).Select(at => walk.Float(at * 4)),
                Is.EqualTo(new[] { 0f, 0.5f, 24f, 24f, 0f, 0.6f, 0f, 0f }));
            Assert.That(Enumerable.Range(16, 93).Concat(new[] { 2, 4 }).Where(at => walk.Whole(at * 4) != 0), Is.Empty);
        }

        [TestCase("crate")]
        [TestCase("puppet")]
        [TestCase("nest")]
        [TestCase("path_corner")]
        public void WhoDoesNotWalkHasNone(string name) => Assert.That(Walk(_ => { }, "classname", name), Is.Null);

        [TestCase("character")]
        [TestCase("scavenger")]
        public void HeComesBackToTheYawWithWhichHeCame(string name)
        {
            UnpackedSave.SavedNumbers walk = Walk(one =>
            {
                one.PutAt(default, new Vector3(0f, -33.9f, 0f));
                one.PutAt(default, new Vector3(0f, 50f, 0f));
            }, "classname", name, "angle", "90");

            Assert.That(walk.Whole(107 * 4), Is.EqualTo(-33));
        }

        [Test]
        public void WhatHeDoesIsInHisBlock()
        {
            UnpackedSave.SavedNumbers walk = Walk(one => one.Walk = new WalkState
            {
                Errand = new Errand { Place = new Vector3(5f, 6f, 7f), Reach = 9f, IsRunning = true },
            }, "classname", "character");

            Assert.That((walk.Whole(8), walk.Three(93 * 4), walk.Float(92 * 4)), Is.EqualTo((0x2108, new Vector3(5f, 6f, 7f), 9f)));
        }

        [Test]
        public void HeCanGoToACornerThatTheLevelHad()
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(new WrittenEntity(4, "path_corner").At(1f, 2f, 3f)).WithCorners(9, 4);

            UnpackedSave written = Written(
                map, save, level => Add(level, "classname", "character").Walk = new WalkState { Corner = level.Find(4) });

            UnpackedSave.SavedNumbers walk = written.Walk(5);
            Assert.That((walk.Whole(12), walk.Whole(16), walk.Three(86 * 4)), Is.EqualTo((1, 1, new Vector3(1f, 2f, 3f))));
        }

        [Test]
        public void WhoFollowsTheLeaderMovesInAnotherWay()
        {
            UnpackedSave written = Written(level =>
            {
                Add(level, "classname", "member").Walk = new WalkState { Follows = level.Leader };
                Add(level, "classname", "member").Walk = new WalkState { Follows = level.Find(2) };
            });

            Assert.That((written.Entity(2).Whole(204), written.Walk(2).Whole(12)), Is.EqualTo((4, 2)));
            Assert.That((written.Entity(3).Whole(204), written.Walk(3).Whole(12)), Is.EqualTo((5, 0)));
        }

        [Test]
        public void WhatIsReadAgainIsTheSame()
        {
            var map = new SavedMap();
            Saves.ISaves saves = SavesUnderTest.Create(Parts);
            Saves.ISave read = saves.Read(new WrittenSave(map).File());
            Level level = read.Level(map);
            Entity runner = Add(level, "classname", "runner", "targetname", "Tom");
            runner.PutAt(new Vector3(1f, 2f, 3f), new Vector3(0f, 30f, 0f));
            runner.Stops = Stops.Box;
            runner.Look.Model = "models/of/other.mda";
            runner.Animation.Own = "talk_c";
            runner.Walk = new WalkState { StandsUntil = NOW + 20, TurnsTo = 45f };

            Entity again = saves.Read(saves.Write(read.Story(), level, "Again")).Level(map).Find(2);

            Assert.That((again.Place, again.Angles, again.Stops, again.Look.Model, again.Animation.Own, Word(again, "targetname")),
                Is.EqualTo((runner.Place, runner.Angles, Stops.Box, "models/of/other.mda", "talk_c", "Tom")));
            Assert.That((again.Walk.StandsUntil, again.Walk.TurnsTo, again.Kind.Name), Is.EqualTo((NOW + 20L, (float?)45f, "Runner")));
        }

        private UnpackedSave.SavedNumbers Walk(Action<Entity> change, params string[] words) =>
            Written(level => change(Add(level, words))).Walk(2);
    }
}
