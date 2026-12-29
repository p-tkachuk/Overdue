using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>A save in which the player leads another one than before.</summary>
    internal sealed class WrittenLeaderTests : WriteTestBase
    {
        private const int LEADS = 1708, BITS = 8, DOES = 12, PLAYED = 0x40, STATE = 208, MOVES = 204;
        private const uint VIEW = 73834835;

        private static readonly Vector3 PLACE = new Vector3(10f, 20f, -30f), VELOCITY = new Vector3(8f, 0f, -1f);

        [Test]
        public void ThePlayerHasTheNewOneAndNobodyElse()
        {
            UnpackedSave written = Led((level, second) => level.Leader = second);

            Assert.That(new[] { 0, 1, 5, 6 }.Select(number => written.Entity(number).Whole(LEADS)), Is.EqualTo(new[] { 0, 0, 1, 0 }));
        }

        [Test]
        public void ThePlayerHasTheNewOneAlsoWhenTheOldOneIsGone()
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(new WrittenEntity(5, "member").Whole(LEADS, 1));
            save.Leader.Whole(LEADS, 0).Walks((2, 0x80000), (3, 2));

            UnpackedSave written = Written(map, save, level =>
            {
                level.Remove(level.Leader);
                level.Leader = level.Find(1);
            });

            Assert.That((written.Entity(1).Whole(LEADS), written.Walk(1).Whole(DOES), written.Walk(1).Whole(BITS)),
                Is.EqualTo((1, 0, 0x80000 | PLAYED)));
        }

        [Test]
        public void TheBlockOfTheLeaderIsAboutTheNewOneThoughHeHasNotMoved()
        {
            UnpackedSave.SavedNumbers block = Led((level, second) =>
            {
                level.Leader = second;
                second.Velocity = VELOCITY;
            }).Find(UnpackedSave.GAME, 2);

            Assert.That(new[] { 142, 144, 146, 148, 150, 152 }.Select(block.Short), Is.EqualTo(new[] { 80, 160, -240, 64, 0, -8 }));
            Assert.That((block.Float(92), (int)(ushort)block.Short(158)), Is.EqualTo((90f, 16384)));
        }

        [Test]
        public void ThePlayerMovesTheNewOneAndTheOldOneFollows()
        {
            UnpackedSave written = Led((level, second) =>
            {
                level.Leader.Walk.Follows = second;
                level.Leader = second;
                second.Walk.Follows = null;
            });

            Assert.That((written.Walk(5).Whole(BITS), written.Walk(5).Whole(DOES)), Is.EqualTo((0x80000 | PLAYED, 0)));
            Assert.That((written.Walk(1).Whole(BITS), written.Walk(1).Whole(DOES)), Is.EqualTo((0, 2)));
        }

        [Test]
        public void WhoGetsTheLeadIsFreeAndWhoGaveItIsHeldBehindHim()
        {
            UnpackedSave written = Led((level, second) =>
            {
                level.Leader.Walk.Follows = second;
                level.Leader = second;
                second.Walk.Follows = null;
            });

            Assert.That((written.Entity(5).Whole(STATE), written.Entity(5).Whole(MOVES)), Is.EqualTo((0x110000, 4)));
            Assert.That((written.Entity(1).Whole(STATE), written.Entity(1).Whole(MOVES)), Is.EqualTo((0x18000, 4)));
        }

        [Test]
        public void WhoGaveTheLeadAndDoesNotComeAlongIsNotHeld()
        {
            UnpackedSave written = Led((level, second) => level.Leader = second);

            Assert.That((written.Entity(1).Whole(STATE), written.Entity(1).Whole(MOVES)), Is.EqualTo((0x10000, 5)));
        }

        [Test]
        public void WhoHasJoinedIsWrittenOnlyWhileHeLeads()
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(
                new WrittenEntity(5, "member").Whole(LEADS, 1).Whole(STATE, 0x110000).Walks((0, 0), (1, 0)),
                new WrittenEntity(6, "member").Whole(STATE, 0x10000).Walks((3, 2)));
            save.Leader.Whole(LEADS, 0).Whole(STATE, 0x18000).Walks((3, 2));

            Assert.That(Written(map, save, _ => { }).Entities, Is.EqualTo(new[] { 0, 1, 5, 6 }));
            UnpackedSave passed = Passed(map, save, story => story.Party.Members.Add(new Member("Anna")));
            Assert.That(passed.Entities, Is.EqualTo(new[] { 0, 1, 6 }));
            Assert.That(passed.Blocks.Count(one => one.Module == UnpackedSave.WALKS && one.Kind == 1), Is.EqualTo(2));
        }

        [Test]
        public void WhoHasJoinedAPartyThatWaitsIsNotWritten()
        {
            var map = new SavedMap();
            UnpackedSave passed = Passed(map, Joined(map), story =>
            {
                var waiting = new WaitingParty(1);
                waiting.Members.Add("anna");
                story.Party.Waiting.Add(waiting);
            });

            Assert.That(passed.Entities, Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void WhoHasLeftThePartySinceIsWrittenAsOneWhoHasNotJoined()
        {
            var map = new SavedMap();
            UnpackedSave passed = Passed(map, Joined(map), story => story.Party.Members.Add(new Member("Bo")));

            Assert.That(passed.Entities, Is.EqualTo(new[] { 0, 1, 5 }));
            Assert.That(passed.Entity(5).Whole(STATE), Is.EqualTo(0x10000));
        }

        [TestCase("character_pal", 12)]
        [TestCase("character_democratus", 11)]
        [TestCase("member", 4)]
        public void TwoWhoLeadMoveInTheirOwnWay(string name, int moves)
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(new WrittenEntity(5, name).Whole(MOVES, 5));

            Assert.That(Written(map, save, level => level.Leader = level.Find(5)).Entity(5).Whole(MOVES), Is.EqualTo(moves));
        }

        [Test]
        public void TheBlocksOfTheLevelNameTheNewOne()
        {
            var map = new SavedMap();
            WrittenSave save = Party(map);
            save.Behind.Add((VIEW, 0, new byte[2300]));

            UnpackedSave written = Written(map, save, level => level.Leader = level.Find(5));

            byte[] texts = written.Find(UnpackedSave.ENGINE, 0).Bytes;
            Assert.That(
                (written.Find(UnpackedSave.GAME, 2).Whole(76), written.Find(VIEW, 0).Whole(2196),
                    BitConverter.ToInt32(texts, texts.Length - 1096 * 256 - 24 - 1372 + 281952)),
                Is.EqualTo((5, 5, 5)));
        }

        [Test]
        public void ABlockOfNothingStaysThat()
        {
            UnpackedSave written = Led((level, _) => level.Leader = level.Find(6));

            Assert.That((written.Entity(6).Whole(LEADS), written.Walk(6).Bytes.Any(one => one != 0)), Is.EqualTo((1, false)));
        }

        [Test]
        public void WhoReadsItHasTheNewOneInTheLead()
        {
            var map = new SavedMap();
            WrittenSave save = Party(map);
            Saves.ISaves saves = SavesUnderTest.Create(Parts);
            Saves.ISave read = saves.Read(save.File());
            Level level = read.Level(map);
            level.Leader.Walk.Follows = level.Find(5);
            level.Leader = level.Find(5);
            level.Leader.Walk.Follows = null;
            level.Leader.Velocity = VELOCITY;

            Level again = saves.Read(saves.Write(read.Story(), level, "Again")).Level(map);

            Assert.That((again.Leader, again.Leader.Velocity, again.Find(1).Walk.Follows, again.Leader.Walk.Follows),
                Is.EqualTo((again.Find(5), VELOCITY, again.Find(5), (Entity)null)));
        }

        [Test]
        public void WithTheSameLeaderNothingOfThisIsWritten()
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(
                new WrittenEntity(5, "member").Whole(LEADS, 3).At(1f, 2f, 3f).Walks((2, 0x80), (3, 2)));
            save.Leader.Whole(LEADS, 0).Walks((2, PLAYED), (3, 2));
            save.Between.Add((UnpackedSave.GAME, 2, Enumerable.Repeat((byte)9, 724).ToArray()));
            save.Pairs.AddRange(StoryBlocks.Pairs());
            save.Behind.AddRange(PartyBlocks.OfNothing().Concat(StoryBlocks.OfNothing()));

            Assert.That(Written(map, save, _ => { }).Bytes, Is.EqualTo(save.Unpacked()));
        }

        [Test]
        public void WithoutAnyNumberTheFirstEntityIsANewLeader()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            save.Leader.Whole(LEADS, 0).At(1f, 2f, 3f).Walks((2, 0x80000), (3, 2));
            save.Between.Add((UnpackedSave.GAME, 2, Enumerable.Repeat((byte)9, 724).ToArray()));

            UnpackedSave written = Written(map, save, _ => { });

            Assert.That((written.Entity(1).Whole(LEADS), written.Walk(1).Whole(BITS), written.Walk(1).Whole(DOES)),
                Is.EqualTo((1, 0x80000 | PLAYED, 0)));
            Assert.That(new[] { 142, 144, 146, 148, 150, 152 }.Select(written.Find(UnpackedSave.GAME, 2).Short),
                Is.EqualTo(new[] { 8, 16, 24, 0, 0, 0 }));
        }

        [Test]
        public void ANewLeaderWhoStandsHasNoVelocityLeft()
        {
            UnpackedSave written = Led((level, second) => level.Leader = second);

            Assert.That(written.Entity(5).Three(1860), Is.EqualTo(Vector3.Zero));
        }

        // The entity 5 has joined and leads. By his class he is Anna.
        private static WrittenSave Joined(SavedMap map)
        {
            WrittenSave save = new WrittenSave(map).With(
                new WrittenEntity(5, "member").Whole(LEADS, 1).Whole(STATE, 0x110000).Walks((0, 0), (1, 0)));
            save.Leader.Whole(LEADS, 0).Whole(STATE, 0x18000).Walks((3, 2));
            return save;
        }

        // The entity 1 leads, 5 follows him, and 6 has a block about how he walks with nothing in it.
        private static WrittenSave Party(SavedMap map)
        {
            WrittenSave save = new WrittenSave(map).With(
                new WrittenEntity(5, "member").At(PLACE.X, PLACE.Y, PLACE.Z).Three(136, new Vector3(0f, 90f, 0f))
                    .Whole(STATE, 0x198000).Whole(MOVES, 5).Three(1860, VELOCITY).Walks((2, 0x80000), (3, 2)),
                new WrittenEntity(6, "member").Walks((0, 0), (1, 0)));
            save.Leader.Whole(STATE, 0x10000).Whole(MOVES, 5).Walks((2, PLAYED));
            save.Between.Add((UnpackedSave.GAME, 2, Enumerable.Repeat((byte)9, 724).ToArray()));
            return save;
        }

        /// <summary>The entity 1 gets the lead of such a save, with another story.</summary>
        private UnpackedSave Passed(SavedMap map, WrittenSave save, Action<Story> change)
        {
            Saves.ISaves saves = SavesUnderTest.Create(Parts);
            Saves.ISave read = saves.Read(save.File());
            Level level = read.Level(map);
            level.Leader = level.Find(1);
            Story story = read.Story();
            change(story);
            return new UnpackedSave(saves.Write(story, level, read.Comment));
        }

        private UnpackedSave Led(Action<Level, Entity> change)
        {
            var map = new SavedMap();
            return Written(map, Party(map), level => change(level, level.Find(5)));
        }
    }
}
