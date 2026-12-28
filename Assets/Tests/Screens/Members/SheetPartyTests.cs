using System.Linq;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The rows of the party, and the two bars alone.</summary>
    [TestFixture]
    public sealed class SheetPartyTests
    {
        private const string BLACK = "(0 0 0, 0 0 0, 0 0 0)";

        private SheetStage stage;

        [SetUp]
        public void SetUp() => stage = new SheetStage();

        [Test]
        public void WhoIsInIt()
        {
            Join("Cy", 7);
            Member leader = Join("Bo", 12);
            Join("Di", 3);
            stage.Story.Party.Leader = leader;
            foreach (string name in new[] { "Flo", "Eve" })
            {
                stage.Story.Party.Others.Add(new Member(name) { Level = 1 });
            }

            string[] lines = stage.Party();

            Assert.That(lines.Take(2), Is.EqualTo(new[]
            {
                "fill 355,40 size 275,410 (1 1 1)", "panel 355,40 size 275,410 PartyOverview",
            }));
            Assert.That(lines.Where(line => line.StartsWith("_")), Is.EqualTo(new[]
            {
                "_anox10 435,45: Bo (255 255 255)", "_anox10 375,61: BootyLevel[12] (255 255 255)",
                "_anox10 435,104: Cy (255 255 255)", "_anox10 380,120: BootyLevel[7] (255 255 255)",
                "_anox10 435,163: Di (255 255 255)", "_anox10 380,179: BootyLevel[3] (255 255 255)",
                "_anox10 430,222: Flo (121 121 121)", "_anox10 380,238: BootyLevel[1] (121 121 121)",
                "_anox10 430,281: Eve (121 121 121)", "_anox10 380,297: BootyLevel[1] (121 121 121)",
                "_anox10 430,340: ??? (121 121 121 alpha 0.30)",
                "_anox10 385,356: LevelUnknown (121 121 121 alpha 0.30)",
                "_anox10 430,399: ??? (121 121 121 alpha 0.30)",
                "_anox10 385,415: LevelUnknown (121 121 121 alpha 0.30)",
            }));
            Assert.That(
                lines.Where(line => line.StartsWith("bar")).Select(line => line.Split(':')[0]),
                Is.EqualTo(Enumerable.Range(0, 7).SelectMany(
                    row => new[] { $"bar 515,{45 + 59 * row}", $"bar 515,{61 + 59 * row}" })));
        }

        [Test]
        public void TheBarsOfAMemberAndOfAFreePlace()
        {
            Member ada = SheetStage.FullAda();
            stage.Story.Party.Members.Add(ada);
            stage.Story.Party.Leader = ada;

            string[] lines = stage.Party(), bars = lines.Where(line => line.StartsWith("bar")).ToArray();

            Assert.That(lines.Skip(2).Take(6).Select(line => line.Split(':')[0]), Is.EqualTo(new[]
            {
                "_anox10 430,45", "_anox10 380,61", "bar 515,45", "bar 515,61", "bar 515,61", "bar 515,61",
            }));
            Assert.That(bars.Take(6), Is.EqualTo(new[]
            {
                $"bar 515,45: 60.5 of 80 mark 60.5 ByShare, Health {SheetStage.GREY}, Inside",
                $"bar 515,61: 35 of 80 mark 35 {SheetStage.GREEN}, Nrg {SheetStage.GREY}",
                $"bar 515,61: 35 of 80 from 15 {SheetStage.GREEN}, no frame, lines",
                $"bar 515,61: 30 of 80 mark 60 {SheetStage.DARK_GREEN}, no frame",
                $"bar 515,104: -1 of -1 {BLACK}, Health {SheetStage.GREY}, Inside",
                $"bar 515,120: -1 of -1 {BLACK}, Nrg {SheetStage.GREY}, Inside",
            }));
            Assert.That(bars, Has.Length.EqualTo(4 + 6 * 2));
        }

        [Test]
        public void TheVariableIsThatOfTheStoryGiven()
        {
            stage.Story.Party.Others.Add(SheetStage.FullAda());
            stage.Story.Variables.Set(SheetStage.MAGIC, 0.0);

            Assert.That(stage.Party().Where(line => line.EndsWith("lines")), Is.Empty);
        }

        [Test]
        public void TheTwoBarsAlone()
        {
            // The story is known by then, and says that there is held NRG.
            stage.Show(SheetStage.FullAda()).Party();

            Assert.That(stage.Gauges(SheetStage.FullAda()), Is.EqualTo(new[]
            {
                $"bar 146,383: 60.5 of 80 mark 60.5 ByShare, Health {SheetStage.GREY}, Inside",
                $"bar 146,399: 35 of 80 mark 35 {SheetStage.GREEN}",
                $"bar 146,399: 30 of 80 mark 60 {SheetStage.DARK_GREEN}, no frame",
                $"bar 146,399: 35 of 80 {SheetStage.GREEN}, Nrg {SheetStage.GREY}, Inside, no frame, not filled",
            }));
        }

        [Test]
        public void TheTwoBarsWithoutACell()
        {
            Assert.That(stage.Gauges(SheetStage.Ada("club")).Skip(1), Is.EqualTo(new[]
            {
                "bar 146,399: none of -1",
                $"bar 146,399: -1 of -1 {SheetStage.RED}, Nrg {SheetStage.GREY}, Inside, no frame",
            }));
            Assert.That(stage.Gauges(null), Is.Empty);
        }

        [Test]
        public void WithoutFontsThereAreNoTexts()
        {
            stage.Painter.HasFonts = false;
            Member ada = stage.Skilled("Ada", 15, 30);
            ada.WorldSkills.Add(new WorldSkill("yammer", 1f));
            stage.Story.Party.Others.Add(ada);

            string[] all = stage.Show(ada).Skills.Concat(stage.Party()).ToArray();

            Assert.That(all.Where(line => line.StartsWith("_")), Is.Empty);
            Assert.That(all.Count(line => line.StartsWith("bar")), Is.EqualTo(3 + 7 * 2));
        }

        private Member Join(string name, int level)
        {
            var member = new Member(name) { Level = level };
            stage.Story.Party.Members.Add(member);
            return member;
        }
    }
}
