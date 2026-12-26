using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What streams out of the entities: read from a save, and written into one.</summary>
    internal sealed class PlumeTests : WriteTestBase
    {
        private const uint GAME = 1;
        private const int BYTES = 132;

        [Test]
        public void EveryEntityHasAListOfItsPlumes()
        {
            Level level = Read(Save(Row(1, "town/smoke", "null", 7, 2500), Row(2, "town/fire", "hand", 0, 0))).Level(new SavedMap());

            Assert.That(Told(level.Find(1)), Is.EqualTo(new[] { ("town/smoke", (string)null, 7, 2.5f) }));
            Assert.That(Told(level.Find(2)), Is.EqualTo(new[] { ("town/fire", "hand", 0, 0f) }));
            Assert.That((level.Find(0).Plumes.Count, level.Find(3).Plumes.Count), Is.EqualTo((0, 0)));
        }

        [TestCase("particles/town/smoke.apd", "town/smoke")]
        [TestCase("particles/smoke.apd", "smoke")]
        [TestCase("Particles/Town/Smoke.APD", "Town/Smoke")]
        [TestCase("town/smoke", "town/smoke")]
        [TestCase("town/smoke.apd", "town/smoke")]
        [TestCase("particles/town/smoke", "town/smoke")]
        public void TheNameIsThePathWithoutItsFolderAndItsEnding(string path, string script)
        {
            byte[] row = RowOf(path, 2);

            Assert.That(Read(Save(row)).Level(new SavedMap()).Find(2).Plumes.Single().Script, Is.EqualTo(script));
            Assert.That(Written(_ => { }, row), Is.EqualTo(row), "Untouched it stays as it is.");
        }

        [TestCase("town/smoke")]
        [TestCase("Town\\Smoke")]
        [TestCase("town/smoke.apd")]
        [TestCase("TOWN/SMOKE.APD")]
        [TestCase("town\\\\smoke")]
        [TestCase("town\\/smoke")]
        public void TheFileHasTheWholePathHoweverTheNameIsWritten(string script)
        {
            byte[] wanted = RowOf("particles/town/smoke.apd", 2);

            Assert.That(Written(level => level.Find(2).Plumes.Add(new Plume(script))), Is.EqualTo(wanted));

            byte[] old = Marked((byte[])wanted.Clone(), 77);
            Assert.That(Written(level => level.Find(2).Plumes[0] = new Plume(script), old), Is.EqualTo(old), "It has its old row.");
        }

        [Test]
        public void WithoutTheBlockAllListsAreEmpty() =>
            Assert.That(Read(new WrittenSave(new SavedMap())).Level(new SavedMap()).Entities.Select(one => one.Plumes.Count), Is.All.Zero);

        [Test]
        public void TheLastPlumeStandsFirstInTheFile()
        {
            Level level = Read(Save(Row(2, "c", "null", 0, 0), Row(2, "b", "null", 0, 0), Row(2, "a", "null", 0, 0))).Level(new SavedMap());

            Assert.That(level.Find(2).Plumes.Select(one => one.Script), Is.EqualTo(new[] { "a", "b", "c" }));
        }

        [Test]
        public void ARowAboutNobodyIsPassedOverAndNotWritten()
        {
            byte[] some = Row(2, "a", "null", 0, 0);

            Assert.That(Written(_ => { }, Row(900, "b", "null", 0, 0), some), Is.EqualTo(some));
        }

        [Test]
        public void WhatNobodyTouchedStaysByteForByte()
        {
            byte[] junk = Row(2, "town/smoke", "hand", 3, 1234);
            Encoding.ASCII.GetBytes("junk").CopyTo(junk, 8 + 40);
            junk[96 + 9] = 5;
            junk[108] = junk[112] = junk[121] = 77;

            Assert.That(Written(_ => { }, Row(1, "x", "null", 0, 50), junk, Row(3, "y", "null", 0, 0)).Skip(BYTES).Take(BYTES),
                Is.EqualTo(junk));
        }

        [Test]
        public void HowLongItHasStreamedIsWrittenIntoItsOldRow()
        {
            byte[] old = Row(2, "town/smoke", "hand", 3, 1234), wanted = (byte[])old.Clone();
            old[121] = wanted[121] = 77;
            BitConverter.GetBytes(4500).CopyTo(wanted, 116);

            Assert.That(Written(level => level.Find(2).Plumes[0].Seconds = 4.5f, old), Is.EqualTo(wanted));
        }

        [Test]
        public void ANewPlumeHasThisRow() =>
            Assert.That(Written(level => level.Find(2).Plumes = new List<Plume> { new Plume("town/smoke", number: 9) { Seconds = 1.25f } }),
                Is.EqualTo(Row(2, "town/smoke", "null", 9, 1250)));

        [Test]
        public void ANewOneComesBeforeThoseThatWereThere()
        {
            byte[] first = Row(2, "a", "null", 0, 0), other = Row(3, "x", "null", 0, 0);
            first[121] = 77;

            Assert.That(Written(level => level.Find(2).Plumes.Add(new Plume("b", "hand")), first, other),
                Is.EqualTo(Row(2, "b", "hand", 0, 0).Concat(first).Concat(other)));
        }

        [Test]
        public void TheRowsGoByTheNumbersOfTheEntities() =>
            Assert.That(Written(level =>
            {
                level.Find(3).Plumes.Add(new Plume("c"));
                level.Find(0).Plumes.Add(new Plume("a"));
                level.Find(2).Plumes.Add(new Plume("b"));
            }), Is.EqualTo(Row(0, "a", "null", 0, 0).Concat(Row(2, "b", "null", 0, 0)).Concat(Row(3, "c", "null", 0, 0))));

        [Test]
        public void ItsRowIsTheOneWithTheSameScriptSpotAndNumber()
        {
            byte[][] old =
            {
                Marked(Row(2, "a", "hand", 1, 0), 1), Marked(Row(2, "a", "null", 1, 0), 2), Marked(Row(2, "b", "null", 1, 0), 3),
                Marked(Row(2, "a", "null", 2, 0), 4), Marked(Row(3, "a", "null", 2, 0), 5),
            };

            // They are taken out and put back in another order.
            byte[] written = Written(level =>
            {
                List<Plume> all = level.Find(2).Plumes.ToList();
                level.Find(2).Plumes = new List<Plume> { all[2], all[0], all[3], all[1] };
            }, old);

            Assert.That(Enumerable.Range(0, 5).Select(row => (int)written[row * BYTES + 121]), Is.EqualTo(new[] { 3, 1, 4, 2, 5 }));
        }

        [Test]
        public void TwoOfTheSameKeepTwoRows()
        {
            byte[] one = Marked(Row(2, "a", "null", 0, 100), 1), other = Marked(Row(2, "a", "null", 0, 200), 2);

            Assert.That(Written(_ => { }, one, other), Is.EqualTo(one.Concat(other)));
            Assert.That(Written(level => level.Find(2).Plumes.RemoveAt(0), one, other), Is.EqualTo(one));
        }

        [Test]
        public void WhoHasNoListOrHasGoneHasNoRow() =>
            Assert.That(Written(level =>
            {
                level.Find(2).Plumes = null;
                level.Remove(level.Find(3));
            }, Row(1, "x", "null", 0, 0), Row(2, "a", "null", 0, 0), Row(3, "b", "null", 0, 0)), Is.EqualTo(Row(1, "x", "null", 0, 0)));

        [Test]
        public void WhoWasMadeSinceHasRowsToo()
        {
            byte[] written = Written(level =>
            {
                Entity made = level.Add(new Dictionary<string, string> { ["classname"] = "crate" }, Parts.Kinds.Find("crate"));
                made.Plumes = new List<Plume> { new Plume("a") };
                Entity held = level.Add(new Dictionary<string, string> { ["classname"] = "crate" }, Parts.Kinds.Find("crate"));
                held.Look.SeenWith = level.Leader;
                held.Plumes = new List<Plume> { new Plume("b") };
            });

            Assert.That(written, Is.EqualTo(Row(4, "a", "null", 0, 0)));
        }

        [Test]
        public void LongTextsAreCutLikeAllOthers()
        {
            byte[] written = Written(level => level.Find(2).Plumes.Add(new Plume(new string('s', 90), new string('p', 20))));

            Assert.That(written, Is.EqualTo(RowOf("particles/" + new string('s', 69), 2, new string('p', 11))));
        }

        private static (string Script, string Spot, int Number, float Seconds)[] Told(Entity one) =>
            one.Plumes.Select(plume => (plume.Script, plume.Spot, plume.Number, plume.Seconds)).ToArray();

        /// <summary>A save with a crate at 2 and one at 3, and these rows.</summary>
        private static WrittenSave Save(params byte[][] rows)
        {
            WrittenSave save = new WrittenSave(new SavedMap()).With(new WrittenEntity(2, "crate"), new WrittenEntity(3, "crate"));
            save.Behind.Add((GAME, 10, rows.SelectMany(row => row).ToArray()));
            return save;
        }

        private static byte[] Row(int number, string script, string spot, int own, int milliseconds) =>
            RowOf($"particles/{script}.apd", number, spot, own, milliseconds);

        private static byte[] RowOf(string path, int number, string spot = "null", int own = 0, int milliseconds = 0)
        {
            var row = new byte[BYTES];
            foreach ((int at, int value) in new[] { (0, -1245921232), (4, BYTES), (88, number), (92, own), (112, -1), (116, milliseconds) })
            {
                BitConverter.GetBytes(value).CopyTo(row, at);
            }

            Encoding.ASCII.GetBytes(path).CopyTo(row, 8);
            Encoding.ASCII.GetBytes(spot).CopyTo(row, 96);
            return row;
        }

        // Something that a new row does not have.
        private static byte[] Marked(byte[] row, byte mark)
        {
            row[121] = mark;
            return row;
        }

        private byte[] Written(Action<Level> change, params byte[][] rows) =>
            Written(new SavedMap(), Save(rows), change).Find(GAME, 10).Bytes;
    }
}
