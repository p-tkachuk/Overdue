using System.Linq;
using NUnit.Framework;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>The data's records: section 1 of the spec.</summary>
    public sealed class GameRecordTests
    {
        private const string LAMP =
            "#object Lamp\n{\n\ttype string \"item\"\n\tbuy_value int 35\n\tweight float 2.5\n}\n";

        [Test]
        public void ARecordHasAKindANameAndValues()
        {
            GameRecord lamp = Read(LAMP).Find("Lamp");

            Assert.That(lamp.Name, Is.EqualTo("Lamp"));
            Assert.That(lamp.Kind, Is.EqualTo(RecordKind.Object));
            Assert.That(lamp.Text("type"), Is.EqualTo("item"));
            Assert.That(lamp.Whole("buy_value"), Is.EqualTo(35));
            Assert.That(lamp.Number("weight"), Is.EqualTo(2.5f));
            Assert.That(lamp.Keys, Is.EquivalentTo(new[] { "type", "buy_value", "weight" }));
        }

        [TestCase("object", RecordKind.Object)]
        [TestCase("monster", RecordKind.Monster)]
        [TestCase("npc", RecordKind.Npc)]
        [TestCase("mystech", RecordKind.Mystech)]
        [TestCase("quest", RecordKind.Quest)]
        [TestCase("LEVEL", RecordKind.Level)]
        public void AllKindsAreRead(string word, RecordKind kind)
        {
            Assert.That(Read($"#{word}\tOne Thing\n{{\n}}\n").Find("One Thing").Kind, Is.EqualTo(kind));
        }

        [Test]
        public void ALineWithAnotherWordBeginsNoRecord()
        {
            IGameRecords records = Read("#include Lamp\n{\n\tbuy_value int 1\n}\n#object Chair\n{\n}\n");

            Assert.That(records.All.Select(one => one.Name), Is.EqualTo(new[] { "Chair" }));
        }

        [Test]
        public void NamesAndKeysCountWithoutCase()
        {
            GameRecord lamp = Read(LAMP).Find("lAMP");

            Assert.That(lamp.Name, Is.EqualTo("Lamp"));
            Assert.That(lamp.Whole("Buy_Value"), Is.EqualTo(35));
        }

        [TestCase("Se\u00f1or Lamp")]
        [TestCase("Bag o' Nails (old-type_2)")]
        public void NamesHaveMoreThanLetters(string name)
        {
            Assert.That(Read($"#object {name}  \r\n{{\r\n}}\r\n").Find(name).Name, Is.EqualTo(name));
        }

        [Test]
        public void ATextGoesFromTheFirstMarkToTheLast()
        {
            GameRecord lamp =
                Read("#object Lamp\n{\n desc string \"He said \"tea\" and meant it.\"// x int 1\n}\n").Find("Lamp");

            Assert.That(lamp.Text("desc"), Is.EqualTo("He said \"tea\" and meant it."));
        }

        [Test]
        public void AFileIsATextToo()
        {
            Assert.That(
                Read("#object Lamp\n{\n model file \"models/lamp one\"\n}\n").Find("Lamp").Text("model"),
                Is.EqualTo("models/lamp one"));
        }

        [Test]
        public void AnEmptyTextIsAValue()
        {
            GameRecord lamp = Read("#object Lamp\n{\n area string \"\"\n}\n").Find("Lamp");

            Assert.That(lamp.Has("area"), Is.True);
            Assert.That(lamp.Text("area"), Is.Empty);
        }

        [Test]
        public void ANumberIsTheNextWord()
        {
            GameRecord lamp = Read(
                "#object Lamp\n{\n one int 4\t// lamps\n two float\t.5 more\n three float 10.0'\n}\n").Find("Lamp");

            Assert.That(lamp.Whole("one"), Is.EqualTo(4));
            Assert.That(lamp.Number("two"), Is.EqualTo(0.5f));
            Assert.That(lamp.Number("three"), Is.EqualTo(10f));
        }

        [Test]
        public void WhatIsNotThereIsNotZero()
        {
            GameRecord lamp = Read("#object Lamp\n{\n one int 0\n}\n").Find("Lamp");

            Assert.That(lamp.Has("one"), Is.True);
            Assert.That(lamp.Has("two"), Is.False);
            Assert.That(lamp.Whole("two", 7), Is.EqualTo(7));
            Assert.That(lamp.Text("two"), Is.Empty);
        }

        [Test]
        public void TheFirstOfTwoValuesOfAKeyCounts()
        {
            Assert.That(Read("#object Lamp\n{\n one int 1\n ONE int 2\n}\n").Find("Lamp").Whole("one"), Is.EqualTo(1));
        }

        [Test]
        public void RemarksOfALineArePassedOver()
        {
            GameRecord lamp = Read(
                "// #object Chair\n#object Lamp // a lamp\n{ // of iron\n\n\t//one int 1\n\ttwo int 2\n} // end\n")
                .Find("Lamp");

            Assert.That(lamp.Keys, Is.EqualTo(new[] { "two" }));
        }

        [Test]
        public void ARemarkCanCoverWholeRecords()
        {
            IGameRecords records = Read("/*\n#object Chair\n{\n one int 1\n}\n*/\n" + LAMP);

            Assert.That(records.All.Select(one => one.Name), Is.EqualTo(new[] { "Lamp" }));
        }

        [Test]
        public void OfOneNameTheRecordThatIsReadLaterCounts()
        {
            var data = new MadeUpData("#object Lamp\n{\n one int 1\n old int 1\n}\n#level LAMP\n{\n one int 2\n}\n");

            GameRecord lamp = new PartiesUnderTest(data).Records.Find("Lamp");
            Assert.That(lamp.Whole("one"), Is.EqualTo(2));
            Assert.That(lamp.Has("old"), Is.False);
            Assert.That(lamp.Kind, Is.EqualTo(RecordKind.Level));
        }

        [Test]
        public void AFoldersFilesAreReadBeforeThoseOfTheFoldersInIt()
        {
            var data = new MadeUpData("#object Lamp\n{\n from int 1\n}\n");
            data.Put("objects/all/far/lamp.gdb", "#object Lamp\n{\n from int 3\n}\n");
            data.Put("objects/all/lamp.gdb", "#object Lamp\n{\n from int 2\n}\n");
            data.Put("objects/all/lamp.txt", "#object Lamp\n{\n from int 4\n}\n");
            data.Put("elsewhere/lamp.gdb", "#object Chair\n{\n}\n");

            IGameRecords records = new PartiesUnderTest(data).Records;
            Assert.That(records.Find("Lamp").Whole("from"), Is.EqualTo(3));
            Assert.That(records.All.Count, Is.EqualTo(1));
        }

        [Test]
        public void AFileThatCannotBeReadIsPassedOver()
        {
            var data = new MadeUpData(LAMP) { Unreadable = "objects/bad.gdb" };
            data.Put("objects/bad.gdb", "#object Chair\n{\n}\n");

            Assert.That(new PartiesUnderTest(data).Records.All.Count, Is.EqualTo(1));
        }

        [TestCase("#object")]
        [TestCase("#object Chair\n}\n{\n")]
        [TestCase("#object Chair\n{\n one\n two int\n three string \"\n four string \"open\n}\n")]
        [TestCase("}\n{\n}\n#\n{ }\n/*")]
        public void DamagedTextsAreEndured(string text)
        {
            Assert.That(Read(LAMP + text).Find("Lamp").Whole("buy_value"), Is.EqualTo(35));
        }

        [Test]
        public void ThereIsNoRecordOfAnUnknownName()
        {
            Assert.That(Read(LAMP).Find("Chair"), Is.Null);
            Assert.That(Read(LAMP).Find(null), Is.Null);
        }

        [Test]
        public void TheFilesAreReadOnceAndNotBeforeTheyAreAskedFor()
        {
            var data = new MadeUpData(LAMP);
            IGameRecords records = new PartiesUnderTest(data).Records;
            Assert.That(data.Reads, Is.EqualTo(0));

            GameRecord[] found = Enumerable.Range(0, 32).AsParallel().Select(_ => records.Find("Lamp")).ToArray();
            Assert.That(found.Distinct().Count(), Is.EqualTo(1));
            Assert.That(data.Reads, Is.EqualTo(1));
        }

        private static IGameRecords Read(string text) => new PartiesUnderTest(new MadeUpData(text)).Records;
    }
}
