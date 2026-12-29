using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.Saves;

namespace Overdue.Tests
{
    /// <summary>The file as a whole, and what is no save.</summary>
    internal sealed class SaveFileTests : SaveTestBase
    {
        private static readonly SavedMap MAP = new SavedMap();

        [Test]
        public void ASaveSaysItsMapItsCommentAndHowLongItWasPlayed()
        {
            ISave save = Read(new WrittenSave(MAP) { MapName = "Mill", Comment = "Caf\u00e9\nmill", Played = 7200123 });

            Assert.That(save.MapName, Is.EqualTo("Mill"));
            Assert.That(save.Comment, Is.EqualTo("Caf\u00e9\nmill"));
            Assert.That(save.Story().Played, Is.EqualTo(7200123));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void AnotherNumberAtTheBeginningIsNoSave(int which)
        {
            var save = new WrittenSave(MAP);
            save.Marks[which]++;

            IsNoSave(save.File());
        }

        [Test]
        public void WhatIsNotPackedIsNoSave()
        {
            IsNoSave(Array.Empty<byte>());
            IsNoSave(new byte[] { 0x1F });
            IsNoSave(new byte[2000]);
            IsNoSave(new WrittenSave(MAP).Unpacked());
        }

        [Test]
        public void ABrokenPackingIsNoSave()
        {
            byte[] file = new WrittenSave(MAP).File();
            IsNoSave(file.Take(file.Length / 2).ToArray());

            // The bits after the ten bytes of the packing's own head say how it is packed: these say nothing that is.
            file[10] = 0xFF;
            IsNoSave(file);
        }

        [Test]
        public void WhatEndsTooSoonIsNoSave()
        {
            var save = new WrittenSave(MAP);
            byte[] plain = save.Unpacked();
            int header = save.Header().Length;
            foreach (int length in new[] { 0, 3, 16, 25, header - 1, header, header + 5, header + 12, plain.Length - 1 })
            {
                IsNoSave(WrittenSave.Pack(plain.Take(length).ToArray()));
            }
        }

        [TestCase(-1)]
        [TestCase(int.MinValue)]
        [TestCase(int.MaxValue)]
        [TestCase(100000000)]
        public void ALengthThatCannotBeIsNoSave(int length)
        {
            var save = new WrittenSave(MAP);

            // That of the comment, and that of the first block.
            foreach (int at in new[] { 20, save.Header().Length + 8 })
            {
                byte[] plain = save.Unpacked();
                BitConverter.GetBytes(length).CopyTo(plain, at);
                IsNoSave(WrittenSave.Pack(plain));
            }
        }

        [Test]
        public void AFileThatUnpacksToFarTooMuchIsNoSave() =>
            IsNoSave(WrittenSave.Pack(new WrittenSave(MAP).Unpacked().Concat(new byte[100000000]).ToArray()));

        /// <summary>The kinds of the blocks that have to be there, and one byte more or less in them.</summary>
        [TestCase(WrittenSave.ENGINE, 0u)]
        [TestCase(WrittenSave.GAME, 3u)]
        [TestCase(WrittenSave.GAME, 6u)]
        public void WhatHasToBeThereMakesTheSave(uint module, uint kind)
        {
            var save = new WrittenSave(MAP);
            IsNoSave(WithBlock(save, module, kind, _ => null));
            IsNoSave(WithBlock(save, module, kind, block => block.Take(block.Length - 1).ToArray()));
        }

        [Test]
        public void EntitiesHaveOneSizeAndNumbersOfTheirOwnAndTheWorldIsThere()
        {
            var save = new WrittenSave(MAP).With(new WrittenEntity(2, "crate"), new WrittenEntity(2, "crate"));
            IsNoSave(save.File());

            save = new WrittenSave(MAP);
            save.Before.Add((WrittenSave.GAME, 1, new byte[2203]));
            IsNoSave(save.File());

            save = new WrittenSave(MAP);
            save.Entities.RemoveAt(0);
            IsNoSave(save.File());
        }

        [Test]
        public void ATableOfCornersThatIsTooShortIsNoSave()
        {
            var save = new WrittenSave(MAP).WithCorners(5, 6);
            IsNoSave(WithBlock(save, WrittenSave.WALKS, 0, block =>
            {
                BitConverter.GetBytes(3).CopyTo(block, 12);
                return block;
            }));
        }

        [Test]
        public void TheFileIsNotChanged()
        {
            byte[] file = new WrittenSave(MAP).File();
            var before = (byte[])file.Clone();

            SavesUnderTest.Create(Parts).Read(file).Level(MAP);

            Assert.That(file, Is.EqualTo(before));
        }

        private static byte[] WithBlock(WrittenSave save, uint module, uint kind, Func<byte[], byte[]> change)
        {
            var blocks = save.Blocks().Select(block =>
            {
                if (BitConverter.ToUInt32(block, 0) != module || BitConverter.ToUInt32(block, 4) != kind)
                {
                    return block;
                }

                byte[] changed = change((byte[])block.Clone()) ?? Array.Empty<byte>();
                return changed.Length == 0 ? changed : WrittenSave.Block(module, kind, changed.Skip(12).ToArray());
            });
            return WrittenSave.Pack(WrittenSave.Joined(blocks.Prepend(save.Header())));
        }

        [Test]
        public void ATableOfCornersThatIsCutShortIsNoSave() => IsNoSave(
            WithBlock(new WrittenSave(MAP), WrittenSave.WALKS, 0u, block => block.Take(block.Length - 1).ToArray()));

        [Test]
        public void WithoutATableOfCornersASaveIsReadAndWrittenWithOne()
        {
            ISaves saves = SavesUnderTest.Create(Parts);
            ISave read = saves.Read(WithBlock(new WrittenSave(MAP), WrittenSave.WALKS, 0u, _ => null));

            var written = new UnpackedSave(saves.Write(read.Story(), read.Level(MAP), "Again"));

            Assert.That(written.Blocks.Count(one => one.Module == WrittenSave.WALKS && one.Kind == 0), Is.EqualTo(1));
            Assert.That((written.Walk(1).Whole(0), written.Walk(1).Whole(4)), Is.EqualTo((1, 1)), "who walks has his block");
        }

        private void IsNoSave(byte[] file) =>
            Assert.Throws<InvalidDataException>(() => SavesUnderTest.Create(Parts).Read(file));
    }
}
