using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The file as a whole: its header, its blocks and their order, and that nothing is lost.</summary>
    internal sealed class WrittenFileTests : WriteTestBase
    {
        private const uint RULES = 1242942782, SCENES = 92939792, WINDOWS = 1253, VIEW = 73834835, NOBODYS = 1500798241;

        [Test]
        public void ASaveThatNobodyHasTouchedIsTheSameByteForByte()
        {
            var map = new SavedMap("angles", "10 20 0").With("classname", "func_door", "wait", "3")
                .With("classname", "character", "targetname", "bob").With("classname", "func_train");
            WrittenSave save = Full(map).With(
                new WrittenEntity(2, "func_door").Whole(1988, 2).Next(50.1f).Three(1860,
                    new System.Numerics.Vector3(0f, 0f, 100f)).Float(1760, 3f),
                new WrittenEntity(3, "character").Named("bob").Walks((2, 0x2004), (3, 1), (82, 7), (105, 12f)).Plays(2, 'b', 0x44),
                new WrittenEntity(5, "func_train").Whole(200, 9).Whole(1644, 3).Next(3f),
                new WrittenEntity(9, "crate").At(float.NaN, 3f, 4f).Whole(272, 7).Text(276, "talk"));

            Assert.That(Written(map, save, _ => { }).Bytes, Is.EqualTo(save.Unpacked()));
        }

        [Test]
        public void TheHeaderHasTheCommentAndTheTimePlayed()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            ISaves saves = SavesUnderTest.Create(Parts);
            ISave read = saves.Read(save.File());
            Story story = read.Story();
            story.Played = 123456;

            var written = new UnpackedSave(saves.Write(story, read.Level(map), "The mill\nat night"));

            Assert.That((written.Comment, written.Played, written.User, written.Last),
                Is.EqualTo(("The mill\nat night", 123456, "UserName", "")));
            Assert.That(BitConverter.ToInt32(written.Bytes, 16), Is.EqualTo(24 + "The mill\nat night".Length + "UserName".Length));
        }

        [Test]
        public void OfALongCommentEightyLettersAreKept()
        {
            var map = new SavedMap();
            ISaves saves = SavesUnderTest.Create(Parts);
            ISave read = saves.Read(new WrittenSave(map).File());

            var written = new UnpackedSave(saves.Write(read.Story(), read.Level(map), new string('a', 80) + "bcd"));

            Assert.That(written.Comment, Is.EqualTo(new string('a', 80)));
            Assert.That(BitConverter.ToInt32(written.Bytes, 16), Is.EqualTo(24 + 80 + "UserName".Length));
        }

        [Test]
        public void TheBlocksComeInTheirOrderHoweverTheyLay()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            var orders = new (uint Module, uint[] Kinds)[]
            {
                (0, new uint[] { 1 }), (1, new uint[] { 7, 11, 2, 0 }), (1, new uint[] { 8, 9, 10 }),
                (RULES, new uint[] { 654324, 654321, 654323, 654325, 654326 }), (SCENES, new uint[] { 0 }),
                (WINDOWS, new uint[] { 13, 1, 9, 10, 3, 5, 7, 12, 11 }), (VIEW, new uint[] { 0, 1 }),
            };
            foreach ((uint module, uint[] kinds) in orders.Reverse())
            {
                foreach (uint kind in kinds.Reverse())
                {
                    save.Behind.Add((module, kind, OfKind(module, kind)));
                }
            }

            UnpackedSave written = Written(map, save, _ => { });

            // What experience is worth has nine blocks, which another test counts.
            Assert.That(written.Blocks.Select(one => (one.Module, one.Kind)).Where(one => one != (RULES, 654326u)), Is.EqualTo(new (uint, uint)[]
            {
                (0, 0), (0, 1), (1, 7), (1, 6), (1, 11), (1, 2), (1, 0), (1, 1), (1, 1), (1, 3), (1, 8), (1, 9), (1, 10),
                (1228461089, 0), (772845304, 0), (RULES, 654324), (RULES, 654321), (RULES, 654323), (RULES, 654325),
                (SCENES, 0), (WINDOWS, 13), (WINDOWS, 1), (WINDOWS, 9), (WINDOWS, 10), (WINDOWS, 3), (WINDOWS, 5),
                (WINDOWS, 7), (WINDOWS, 12), (WINDOWS, 11), (VIEW, 0), (VIEW, 1),
            }));
        }

        [Test]
        public void SeveralBlocksOfAKindStayInTheirOrder()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            save.Behind.Add((RULES, 654322, new byte[] { 3 }));
            save.Behind.Add((RULES, 654322, new byte[] { 1 }));
            save.Behind.Add((RULES, 654322, new byte[] { 2 }));

            Assert.That(Written(map, save, _ => { }).Blocks.Where(one => one.Module == RULES && one.Kind == 654322).Select(one => one.Bytes[0]),
                Is.EqualTo(new[] { 3, 1, 2 }));
        }

        [Test]
        public void ABlockThatNobodyKnowsComesBehindThoseOfItsModuleOrBehindAll()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            save.Before.Add((NOBODYS, 2, new byte[] { 1 }));
            save.Before.Add((NOBODYS, 1, new byte[] { 2 }));
            save.Before.Add((1, 99, new byte[] { 3 }));
            save.Before.Add((1, 98, new byte[] { 4 }));
            save.Before.Add((772845304, 1, new byte[436]));

            Assert.That(Written(map, save, _ => { }).Blocks.Select(one => (one.Module, one.Kind)).Where(one => one.Module != RULES), Is.EqualTo(new (uint, uint)[]
            {
                (0, 0), (0, 1), (1, 6), (1, 1), (1, 1), (1, 3), (1, 8), (1, 98), (1, 99), (1228461089, 0), (772845304, 0), (772845304, 1),
                (WINDOWS, 1), (WINDOWS, 9), (WINDOWS, 10), (WINDOWS, 5), (WINDOWS, 7), (WINDOWS, 12), (WINDOWS, 11),
                (NOBODYS, 2), (NOBODYS, 1),
            }.Where(one => one != (0u, 1u))));
        }

        [Test]
        public void EntitiesComeByTheirNumbersEachWithItsWalkBehindIt()
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(
                new WrittenEntity(9, "crate"), new WrittenEntity(4, "character").Walks(), new WrittenEntity(6, "crate"));

            UnpackedSave written = Written(map, save, _ => { });

            Assert.That(written.Entities, Is.EqualTo(new[] { 0, 1, 4, 6, 9 }));
            Assert.That(written.Walk(4), Is.Not.Null);
            Assert.That(written.Walk(9), Is.Null);
        }

        [Test]
        public void WhoHasLeftTheLevelIsNotInTheFile()
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(new WrittenEntity(4, "character").Walks(), new WrittenEntity(6, "crate"));

            UnpackedSave written = Written(map, save, level => level.Remove(level.Find(4)));

            Assert.That(written.Entities, Is.EqualTo(new[] { 0, 1, 6 }));
            Assert.That(written.Blocks.Count(one => one.Module == 772845304 && one.Kind == 1), Is.Zero);
        }

        [Test]
        public void TheBlocksOfTheStoryAreThoseOfTheOneThatIsGiven()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            save.Behind.Add((RULES, 654322, new byte[] { 1 }));
            ISaves saves = SavesUnderTest.Create(Parts);
            var story = new Story();
            story.Unread.Add(WrittenSave.Block(RULES, 654322, new byte[] { 8 }));

            var written = new UnpackedSave(saves.Write(story, saves.Read(save.File()).Level(map), "Other"));

            Assert.That(written.Find(RULES, 654322).Bytes, Is.EqualTo(new byte[] { 8 }));
        }

        [Test]
        public void WritingChangesNothingAndCanBeDoneAgain()
        {
            var map = new SavedMap().With("classname", "func_door");
            ISaves saves = SavesUnderTest.Create(Parts);
            ISave read = saves.Read(Full(map).With(new WrittenEntity(2, "func_door")).File());
            Level level = read.Level(map);
            Story story = read.Story();
            level.Ticks += 5;
            level.Music = null;
            level.Find(2).Mover.Stage = Stage.Leaving;
            level.Find(2).PutAt(new System.Numerics.Vector3(1f, 2f, 3f), default);
            byte[][] before = level.Unread.Concat(story.Unread).Append(level.Find(2).Unread).Select(one => (byte[])one.Clone()).ToArray();

            byte[] first = new UnpackedSave(saves.Write(story, level, "Once")).Bytes;
            byte[] second = new UnpackedSave(saves.Write(story, level, "Once")).Bytes;

            Assert.That(level.Unread.Concat(story.Unread).Append(level.Find(2).Unread).ToArray(), Is.EqualTo(before));
            Assert.That(second, Is.EqualTo(first));
        }

        // One with blocks of every module, in the order of the game's own.
        private WrittenSave Full(SavedMap map)
        {
            var save = new WrittenSave(map);
            save.Leader.At(1f, 2f, 3f);
            save.Before.Add((0, 1, new byte[4 * 256 + 4]));
            save.Before.Add(StoryBlocks.Gone("8c5f77a \"!\" \"!\" 12 -340 5"));
            save.Between.Add((1, 11, new byte[] { 0, 0, 0, 0 }));
            save.Between.Add((1, 2, Enumerable.Range(0, 724).Select(one => (byte)one).ToArray()));
            save.Between.Add((1, 0, new byte[] { 200, 0, 0, 0 }));
            save.Pairs.AddRange(StoryBlocks.Pairs(("crab", "Gull", "40:1250"), ("worldspawn", "crab", "3:7")));
            save.Behind.AddRange(new[]
            {
                PartyBlocks.Box(5),
                PartyBlocks.PartyOf(new[] { PartyBlocks.Member("Bo", 1f, 2f, 3f) }, new[] { PartyBlocks.Member("Anna", 4f, 5f, 6f) }, "Bo"),
                PartyBlocks.Shops(0), PartyBlocks.Waiting((byte)1, (byte)1, "2 Anna 1 2 3", "Anna"),
            });
            save.Behind.AddRange(PartyBlocks.Worth("Harbour", 1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f));
            save.Behind.AddRange(new[]
            {
                StoryBlocks.File("harbour"), StoryBlocks.Numbers(("mill", 2f), ("quay21", 1f), ("quay1p", 0.1f)),
                StoryBlocks.LongArrays((7, 1f)), StoryBlocks.ShortArrays((8, 2f)), StoryBlocks.Text("Bay$", "Caf\u00e9"),
                StoryBlocks.Scenes("rain"), StoryBlocks.Windows((1, 90007)), StoryBlocks.Opened((1, 1000)), StoryBlocks.Entered(500),
            });
            save.Behind.Add((VIEW, 0, new byte[] { 9 }));
            save.Behind.Add((NOBODYS, 0, new byte[] { 7, 7 }));
            return save;
        }

        private static byte[] OfKind(uint module, uint kind) => (module, kind) switch
        {
            (0, 1) => new byte[4 * 256 + 4],
            (1, 2) => new byte[724],
            (1, 10) => new byte[0],
            (1, 8) => StoryBlocks.Pairs(("crab", "gull", "1:2"))[0].Item3,
            (1, 9) => StoryBlocks.Pairs(("crab", "gull", "1:2"))[1].Item3,
            (1, 7) => StoryBlocks.Gone("0 \"!\" \"!\" 1 2 3").Item3,
            (RULES, 654324) => PartyBlocks.Box(5).Item3,
            (RULES, 654321) => PartyBlocks.PartyOf(new byte[0][], new byte[0][], string.Empty).Item3,
            (RULES, 654323) => PartyBlocks.Shops(0).Item3,
            (RULES, 654325) => PartyBlocks.Waiting((byte)1, (byte)1, "2 Anna 1 2 3", "Anna").Item3,
            (RULES, 654326) => PartyBlocks.Worth("Harbour")[0].Item3,
            (WINDOWS, 1) => StoryBlocks.Numbers(("mill", 2f)).Item3,
            (WINDOWS, 3) => StoryBlocks.Text("Bay$", "x").Item3,
            (WINDOWS, 5) => new byte[0],
            (WINDOWS, 7) => new byte[160],
            (WINDOWS, 9) => new byte[160000],
            (WINDOWS, 10) => new byte[22528],
            (WINDOWS, 12) => new byte[160],
            (WINDOWS, 13) => StoryBlocks.File("harbour").Item3,
            _ => new byte[4],
        };
    }
}
