using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.Saves;

namespace Overdue.Tests
{
    /// <summary>What a save says of the keys, for whoever puts them back.</summary>
    internal sealed class SavedKeySetTests : SaveTestBase
    {
        private const uint ENGINE = WrittenSave.ENGINE, KEYS = 1;
        private const int SETS = 4, OF_A_SET = 256;

        [Test]
        public void EachSetUpToTheOneInUseIsThere()
        {
            ISave save = SaveWith(Block(1, (0, 13, "talk"), (1, 0, "first"), (1, 255, "jump high"), (2, 7, "gone")));

            Assert.That(save.Keys.Count, Is.EqualTo(2));
            Assert.That(save.Keys.Select(set => set.Count), Is.All.EqualTo(OF_A_SET));
            Assert.That(save.Keys.Select(LinesOf), Is.EqualTo(new[] { "13 talk", "0 first, 255 jump high" }));
            Assert.That(save.Keys[0][12], Is.Empty);
        }

        [Test]
        public void ASaveNeedNotHaveThem() =>
            Assert.That(Read(new WrittenSave(new SavedMap())).Keys, Is.Empty);

        [TestCase(-1)]
        [TestCase(4)]
        public void AWrongSetIsABrokenSave(int inUse) =>
            Assert.That(() => SaveWith(Block(inUse)), Throws.InstanceOf<InvalidDataException>());

        [Test]
        public void ABlockThatEndsTooSoonIsABrokenSave()
        {
            byte[] whole = Block(0, (3, 255, "jump"));
            byte[] block = whole.Take(whole.Length - 6).ToArray();

            Assert.That(() => SaveWith(block), Throws.InstanceOf<InvalidDataException>());
        }

        private static string LinesOf(IReadOnlyList<string> set) => string.Join(", ",
            Enumerable.Range(0, set.Count).Where(key => set[key].Length > 0).Select(key => $"{key} {set[key]}"));

        private ISave SaveWith(byte[] block)
        {
            var save = new WrittenSave(new SavedMap());
            save.Before.Add((ENGINE, KEYS, block));
            return Read(save);
        }

        private static byte[] Block(int inUse, params (int Set, int Key, string Line)[] lines)
        {
            var block = new List<byte>();
            for (int at = 0; at < SETS * OF_A_SET; at++)
            {
                string line = lines.FirstOrDefault(one => one.Set * OF_A_SET + one.Key == at).Line;
                block.Add((byte)(line == null ? 0 : 1));
                block.AddRange(line == null ? new byte[0] : WrittenSave.Text(line));
            }

            block.AddRange(BitConverter.GetBytes(inUse));
            return block.ToArray();
        }
    }
}
