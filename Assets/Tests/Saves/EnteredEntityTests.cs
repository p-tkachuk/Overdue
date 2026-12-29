using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The world, the first entity and the camera in a level that comes from no save.</summary>
    internal sealed class EnteredEntityTests : EnteredTestBase
    {
        private const int BYTES = 2204;

        [Test]
        public void TheWorldHasThisAndNothingElse()
        {
            UnpackedSave.SavedNumbers world = Written(new SavedMap()).Entity(0);

            Assert.That(world.Bytes.Length, Is.EqualTo(BYTES));
            Assert.That(new[] { 8, 184, 264, 272 }.Select(world.Whole), Is.EqualTo(new[] { 1, 64, 1, 3 }));
            Assert.That(world.Text(1398), Is.EqualTo("worldspawn"));
            Assert.That(Enumerable.Range(0, 12).Select(index => world.Whole(1640 + index * 4)), Is.All.EqualTo(NOBODY));
            Assert.That(Places(world).Where(at => at < 1396 || at >= 1408 && at < 1640 || at >= 1688),
                Is.EqualTo(new[] { 8, 48, 52, 56, 136, 140, 184, 264, 272 }));
        }

        [Test]
        public void TheWordsOfTheWorldAreInItsBlock()
        {
            UnpackedSave.SavedNumbers world = Written(
                new SavedMap("message", "At the harbour", "fog", "0.1 0.2 0.3", "rgb", "0.5 0.25 1", "angles", "10 20 30")).Entity(0);

            Assert.That((world.Text(758), world.Text(1318), world.Three(48), world.Three(136)),
                Is.EqualTo(("At the harbour", "0.1 0.2 0.3", new Vector3(0.5f, 0.25f, 1f), new Vector3(10f, 20f, 30f))));
        }

        [TestCase("225", 225f)]
        [TestCase("0", 0f)]
        public void TheAngleOfTheWorldIsItsYaw(string angle, float yaw) =>
            Assert.That(Written(new SavedMap("angle", angle)).Entity(0).Three(136), Is.EqualTo(new Vector3(0f, yaw, 0f)));

        [Test]
        public void AWorldThatSaysNothingOfItsLampHasTheUsualOne()
        {
            UnpackedSave.SavedNumbers world = Written(new SavedMap()).Entity(0);

            Assert.That((world.Three(48), world.Three(136)), Is.EqualTo((Vector3.One, new Vector3(45f, 120f, 0f))));
        }

        [Test]
        public void AColorOfTheWorldCanBeInThreeWords() =>
            Assert.That(Written(new SavedMap("r", "0.5", "b", "0.25")).Entity(0).Three(48), Is.EqualTo(new Vector3(0.5f, 1f, 0.25f)));

        [Test]
        public void AnotherLampOfTheLevelIsInTheWorldsBlock()
        {
            UnpackedSave.SavedNumbers world = Written(new SavedMap("rgb", "0.5 0.25 1", "angles", "10 20 30"),
                level => level.Lamp = new Lamp(new Vector3(0.75f, 0.5f, 0.25f), new Vector3(10f, 20f, 30f))).Entity(0);

            Assert.That(world.Three(48), Is.EqualTo(new Vector3(0.75f, 0.5f, 0.25f)));
        }

        [Test]
        public void TheLeaderStandsOnTheWorldAndLeads()
        {
            UnpackedSave.SavedNumbers leader = Written(new SavedMap()).Entity(1);

            Assert.That((leader.Text(1398), leader.Whole(1708), leader.Whole(184), leader.Whole(228), leader.Whole(1652)),
                Is.EqualTo(("member", 1, 64, 46, 0)));
            Assert.That((leader.Three(124), leader.Float(140), leader.Whole(208)), Is.EqualTo((PLACE, 90f, 0x10000)));
        }

        [Test]
        public void TheLeaderWalksByOtherNumbers()
        {
            UnpackedSave.SavedNumbers walk = Written(new SavedMap()).Walk(1);

            Assert.That((walk.Whole(0), walk.Whole(4), walk.Whole(8)), Is.EqualTo((1, 1, 0x40)));
            Assert.That(Enumerable.Range(5, 8).Select(at => walk.Float(at * 4)),
                Is.EqualTo(new[] { 15f, 0.1f, 24f, 24f, 3f, 1f, 8f, 8f }));
            Assert.That(Enumerable.Range(13, 96).Concat(new[] { 3, 4 }).Where(at => walk.Whole(at * 4) != 0), Is.Empty);
        }

        [Test]
        public void TheLeaderCanTalkAsTheLevelIsSaved()
        {
            UnpackedSave written = Written(new SavedMap().With("classname", "character"),
                level => level.Leader.Talk = new TalkState { IsTalking = true, Turns = true, With = level.Find(2) });

            Assert.That((written.Walk(1).Whole(8), written.Walk(1).Whole(108 * 4), written.Entity(1).Whole(208)),
                Is.EqualTo((0xA00, 2, 0x18000)));
        }

        [Test]
        public void WhenAnotherLeadsTheFirstIsStillTheFirst()
        {
            UnpackedSave written = Written(new SavedMap().With("classname", "member"), level => level.Leader = level.Find(2));

            Assert.That(
                (written.Entity(1).Whole(1708), written.Entity(1).Whole(184), written.Walk(1).Float(5 * 4), written.Walk(1).Whole(8)),
                Is.EqualTo((0, 64, 15f, 0)));
            Assert.That(
                (written.Entity(2).Whole(1708), written.Entity(2).Whole(184), written.Walk(2).Float(6 * 4), written.Walk(2).Whole(8)),
                Is.EqualTo((1, 0, 0.5f, 0x40)));
            Assert.That((written.Entity(2).Whole(204), written.Entity(2).Whole(208)), Is.EqualTo((4, 0x10000)));
            Assert.That((Camera(written).Whole(2196), written.Find(GAME, 2).Whole(76), written.Find(GAME, 2).Whole(72)),
                Is.EqualTo((2, 2, 3)));
            var state = new UnpackedSave.SavedNumbers(written.Find(ENGINE, 0).Bytes.Skip(22).ToArray());
            Assert.That((state.Whole(281948), state.Whole(281952)), Is.EqualTo((0, 2)));
        }

        [Test]
        public void ThreeOfTheCameraComeBehindAllOthers()
        {
            UnpackedSave written = Written(new SavedMap().With("classname", "crate"),
                level => level.Add(7, Words("classname", "crate"), Parts.Kinds.Find("crate")).Look.SeenWith = level.Leader);

            Assert.That(written.Entities, Is.EqualTo(new[] { 0, 1, 2, 8, 9, 10 }));
            Assert.That(Enumerable.Range(8, 3).Select(number => written.Entity(number).Text(1398)),
                Is.EqualTo(new[] { "AnoxCam", "_dummy_from", "_dummy_to" }));
            Assert.That((written.Find(GAME, 0).Whole(0), written.Find(GAME, 2).Whole(72)), Is.EqualTo((11, 8)));
            Assert.That(new[] { 2176, 2180, 2184, 2188, 2192, 2196 }.Select(Camera(written).Whole),
                Is.EqualTo(new[] { 8, 9, 10, 0, 0, 1 }));
        }

        [Test]
        public void TheCameraIsAboveTheLeader()
        {
            UnpackedSave written = Written(new SavedMap(), level => level.Leader.PutAt(PLACE, new Vector3(20f, 90f, 5f)));

            UnpackedSave.SavedNumbers camera = written.Entity(2), other = written.Entity(3);
            var place = new Vector3(100f, 200f, 400f);
            var angles = new Vector3(0f, 90f, 0f);
            Assert.That(new[] { 124, 148, 172, 136 }.Select(camera.Three), Is.EqualTo(new[] { place, place, place, angles }));
            Assert.That(new[] { 124, 148, 172, 136 }.Select(other.Three), Is.All.EqualTo(Vector3.Zero));
            Assert.That(new[] { 2104, 2116, 2140, 2152 }.Select(Camera(written).Three), Is.EqualTo(new[] { place, angles, place, angles }));
        }

        [Test]
        public void TheThreeHaveOnlyWhatAllHave()
        {
            UnpackedSave.SavedNumbers one = Written(new SavedMap()).Entity(4);

            Assert.That((one.Bytes.Length, one.Whole(0), one.Whole(264), one.Whole(272), one.Whole(1688)),
                Is.EqualTo((BYTES, 4, 1, 0, 65536)));
            Assert.That((one.Three(112), one.Byte(436), one.Byte(437)), Is.EqualTo((Vector3.One, (int)'a', 1)));
            Assert.That(Enumerable.Range(0, 12).Select(index => one.Whole(1640 + index * 4)), Is.All.EqualTo(NOBODY));
            Assert.That(Places(one).Where(at => at < 1396 || at >= 1408 && at < 1640 || at > 1688 && (at < 1800 || at >= 1824)),
                Is.EqualTo(new[] { 0, 112, 116, 120, 264, 436 }));
        }

        [Test]
        public void HowTheCameraLooksIsAlwaysTheSame()
        {
            UnpackedSave.SavedNumbers camera = Camera(Written(
                new SavedMap(), level => level.Leader.PutAt(new Vector3(0f, 0f, -100f), default)));

            var wanted = new (int At, float Value)[]
            {
                (2200, 0.8f), (2204, 0.25f), (2208, 0.05f), (2212, 0.05f), (2216, 2f), (2220, 150f), (2224, 180f), (2236, 64f),
                (2240, 16f), (2248, 400f), (2252, 5f), (2256, 72f), (2272, 1f), (2276, 90f), (2280, 90f), (2284, 50f), (2288, 50f),
            };
            Assert.That(wanted.Select(one => camera.Float(one.At)), Is.EqualTo(wanted.Select(one => one.Value)));
            Assert.That((camera.Bytes.Length, camera.Whole(0), camera.Whole(2100)), Is.EqualTo((2300, 1, 2)));
            Assert.That(Places(camera).Except(wanted.Select(one => one.At)), Is.EqualTo(new[] { 0, 2100, 2176, 2180, 2184, 2196 }));
        }

        [TestCase("character_pal", 42f)]
        [TestCase("Character_Paco", 92f)]
        [TestCase("character_palace", 72f)]
        public void TwoAreLookedAtInAHeightOfTheirOwn(string kind, float height) =>
            Assert.That(Camera(Written(new SavedMap(), level => level.Leader.Kind = new EntityKind(kind, Nature.Member))).Float(2256),
                Is.EqualTo(height));

        [Test]
        public void TheCameraIsInNobodysWayWhenTheSaveIsReadAgain()
        {
            var map = new SavedMap();
            Level level = Enter(map);
            ISaves saves = SavesUnderTest.Create(Parts);

            ISave save = saves.Read(saves.Write(new Story(), level, "New"));
            Level again = save.Level(map);

            Assert.That(again.Entities.Where(one => one.Number > 1).All(one => one.Stops == Stops.Nothing && one.Kind == null), Is.True);
            var written = new UnpackedSave(saves.Write(save.Story(), again, "New"));
            Assert.That(written.Entities, Is.EqualTo(new[] { 0, 1, 2, 3, 4 }));
        }

        private static UnpackedSave.SavedNumbers Camera(UnpackedSave written) => written.Find(VIEW, 0);

        /// <summary>The places of all numbers of four bytes that are not 0.</summary>
        private static int[] Places(UnpackedSave.SavedNumbers block) => block.Changed(new byte[block.Bytes.Length]).ToArray();
    }
}
