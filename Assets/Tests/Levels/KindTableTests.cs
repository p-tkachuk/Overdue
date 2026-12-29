using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    public sealed class KindTableTests
    {
        [Test]
        public void ReadsAClass()
        {
            EntityKind kind = MadeUpTable.Read(
                "guard|models/guard/guard.mda!NIGHT|1.5|2|.5|char|-16|-15|-1|14|13|60|shadow|1|64|200.5|8|1|0|9:2|0|0"
                + "|none|a guard").Find("guard");

            Assert.That(kind.Name, Is.EqualTo("guard"));
            Assert.That(kind.Model, Is.EqualTo("models/guard/guard.mda!NIGHT"));
            Assert.That(kind.Scale, Is.EqualTo(new Vector3(1.5f, 2f, 0.5f)));
            Assert.That(kind.Nature, Is.EqualTo(Nature.Character));
            Assert.That(kind.Lowest, Is.EqualTo(new Vector3(-16f, -15f, -1f)));
            Assert.That(kind.Highest, Is.EqualTo(new Vector3(14f, 13f, 60f)));
            Assert.That(kind.IsSolid, Is.True);
            Assert.That(kind.WalkSpeed, Is.EqualTo(64f));
            Assert.That(kind.RunSpeed, Is.EqualTo(200.5f));
            Assert.That(kind.Speed, Is.EqualTo(8f));
            Assert.That(kind.HasLamp, Is.True);
            Assert.That(kind.HasShadow, Is.True);
            Assert.That(kind.Description, Is.EqualTo("a guard"));
        }

        [Test]
        public void NamesCountWithoutCase()
        {
            IKinds kinds = MadeUpTable.Read(MadeUpTable.Line("OldStove"));

            Assert.That(kinds.Find("oldstove").Name, Is.EqualTo("OldStove"));
            Assert.That(kinds.Find("OLDSTOVE"), Is.SameAs(kinds.Find("oldstove")));
        }

        [Test]
        public void AClassThatIsNotThereIsNull() =>
            Assert.That(MadeUpTable.Read(MadeUpTable.Line("stove")).Find("stov"), Is.Null);

        [Test]
        public void ClassesStayInTheirOrder()
        {
            IKinds kinds = MadeUpTable.Read(
                MadeUpTable.Line("stove"), MadeUpTable.Line("apple"), MadeUpTable.Line("moss"));

            Assert.That(kinds.All.Select(kind => kind.Name), Is.EqualTo(new[] { "stove", "apple", "moss" }));
        }

        [Test]
        public void RemarksAndEmptyLinesAreNoClasses()
        {
            IKinds kinds = MadeUpTable.Read(
                "// the kitchen", "", "\t \t", MadeUpTable.Line("stove"), "; " + MadeUpTable.Line("apple"),
                "//" + MadeUpTable.Line("moss"));

            Assert.That(kinds.All.Select(kind => kind.Name), Is.EqualTo(new[] { "stove" }));
        }

        [Test]
        public void TheLastLineNeedsNoEnd()
        {
            IKinds kinds = LevelsUnderTest.Kinds(
                new TableFile(MadeUpTable.Line("stove") + "\r\n" + MadeUpTable.Line("apple", description: "red")));

            Assert.That(kinds.Find("apple").Description, Is.EqualTo("red"));
        }

        [Test]
        public void AFieldWithNothingInItDoesNotCount()
        {
            // Nobody has written whether it is solid, so the 40 of the next field says it.
            EntityKind kind = MadeUpTable.Read(
                "moth|models/moth.md2|1|1|1|charfly|0|0|0|1|1|1|noshadow||40|90|7|0|0|none").Find("moth");

            Assert.That(kind.HasShadow, Is.False);
            Assert.That(kind.IsSolid, Is.True);
            Assert.That(kind.WalkSpeed, Is.EqualTo(90f));
            Assert.That(kind.RunSpeed, Is.EqualTo(7f));
        }

        [Test]
        public void AShortLineHasNoDescription()
        {
            EntityKind kind = MadeUpTable.Read(
                "moth|models/moth.md2|1|1|1|general|0|0|0|1|1|1|noshadow|0|0|0|3|0|0|a moth").Find("moth");

            Assert.That(kind.Speed, Is.EqualTo(3f));
            Assert.That(kind.Description, Is.Empty);
        }

        [Test]
        public void ANumberMayHaveLettersBehindIt()
        {
            EntityKind kind = MadeUpTable.Read(
                MadeUpTable.Line("stove", box: "-8|-8|0|8|8|16F", speed: "none")).Find("stove");

            Assert.That(kind.Highest.Z, Is.EqualTo(16f));
            Assert.That(kind.Speed, Is.Zero);
        }

        [TestCase("general", Nature.Thing)]
        [TestCase("effect", Nature.Thing)]
        [TestCase("pickup", Nature.Pickup)]
        [TestCase("container", Nature.Chest)]
        [TestCase("bugspawn", Nature.Nest)]
        [TestCase("trashspawn", Nature.Nest)]
        [TestCase("noclip", Nature.Puppet)]
        [TestCase("char", Nature.Character)]
        [TestCase("playerchar", Nature.Member)]
        [TestCase("scavenger", Nature.Scavenger)]
        [TestCase("charfly", Nature.Flyer)]
        [TestCase("lottobot", Nature.Character)]
        [TestCase("bipidri", Nature.Character)]
        [TestCase("floater", Nature.Floater)]
        [TestCase("charhover", Nature.Hoverer)]
        [TestCase("charroll", Nature.Roller)]
        [TestCase("keyitem", Nature.KeyItem)]
        [TestCase("sprite", Nature.Sprite)]
        public void AWordSaysWhatItIs(string word, Nature nature) =>
            Assert.That(MadeUpTable.Read(MadeUpTable.Line("it", word)).Find("it").Nature, Is.EqualTo(nature));

        [Test]
        public void ASpriteHasNoBox()
        {
            EntityKind kind = MadeUpTable.Read(MadeUpTable.Line("it", "sprite", box: "-8|-8|0|8|8|16")).Find("it");

            Assert.That(kind.Lowest, Is.EqualTo(Vector3.Zero));
            Assert.That(kind.Highest, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void OneWithoutAModelIsNotDrawn() =>
            Assert.That(MadeUpTable.Read(MadeUpTable.Line("it", model: "nomodel")).Find("it").Model, Is.Null);

        [TestCase("char", true)]
        [TestCase("playerchar", true)]
        [TestCase("charfly", true)]
        [TestCase("bipidri", true)]
        [TestCase("floater", true)]
        [TestCase("charhover", true)]
        [TestCase("charroll", true)]
        [TestCase("scavenger", false)]
        [TestCase("keyitem", false)]
        [TestCase("general", false)]
        [TestCase("noclip", false)]
        [TestCase("lottobot", false)]
        public void OnlySomeHaveAGait(string word, bool hasGait)
        {
            EntityKind kind = MadeUpTable.Read(MadeUpTable.Line("it", word, gait: "60|180", speed: "6")).Find("it");

            Assert.That(kind.WalkSpeed, Is.EqualTo(hasGait ? 60f : 0f));
            Assert.That(kind.RunSpeed, Is.EqualTo(hasGait ? 180f : 0f));
            Assert.That(kind.Speed, Is.EqualTo(6f));
        }

        [TestCase("playerchar", "7:1", "7:1")]
        [TestCase("char", "7:1", null)]
        public void OnlyMembersHaveAnEntryOfTheirOwn(string word, string written, string sequence) =>
            Assert.That(
                MadeUpTable.Read(MadeUpTable.Line("it", word, sequence: written)).Find("it").Sequence,
                Is.EqualTo(sequence));

        [TestCase("1", true)]
        [TestCase("0", false)]
        [TestCase("lamp", false)]
        public void ANumberSaysWhetherTheLampShinesOnIt(string written, bool hasLamp) =>
            Assert.That(
                MadeUpTable.Read(MadeUpTable.Line("it", lamp: written)).Find("it").HasLamp, Is.EqualTo(hasLamp));

        [TestCase("|||")]
        [TestCase("|")]
        [TestCase("stove")]
        [TestCase("stove|a|b|c|d|e|f|g|h|i|j|k|l|m|n|o|p|q|r|s|t|u|v|w|x|y")]
        [TestCase("stove|models/stove.md2|99999999999999999999999999999999999999999999|-|+|char")]
        public void NoLineStopsTheTable(string line) =>
            Assert.That(MadeUpTable.Read(line, MadeUpTable.Line("apple")).Find("apple"), Is.Not.Null);

        [Test]
        public void WithoutTheFileThereAreNoClasses()
        {
            IKinds kinds = LevelsUnderTest.Kinds(new TableFile(null));

            Assert.That(kinds.All, Is.Empty);
            Assert.That(kinds.Find("stove"), Is.Null);
        }
    }
}
