using System.Linq;
using NUnit.Framework;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The box of the skills.</summary>
    [TestFixture]
    public sealed class SheetSkillTests
    {
        private const string SWEEP = "(16 16 96, 32 32 160, 96 96 255)", PIECE = "(0 0 0, 0 0 96, 0 0 204)";
        private const string WHITE = "(255 255 255)", DULL = "(128 128 128)";

        // What stands before the chart: four things, and the names of the world's skill.
        private const int BEFORE_CHART = 4;

        private SheetStage stage;

        [SetUp]
        public void SetUp() => stage = new SheetStage();

        [Test]
        public void WithoutAny()
        {
            stage.Show(new Member("Ada"));

            Assert.That(stage.Skills, Is.EqualTo(new[]
            {
                "fill 355,40 size 275,100 (1 1 1)",
                "panel 355,40 size 275,100 CharacterSkills centered",
                "panel 355,56 size 117,44 WorldSkillsHeading centered",
                "panel 474,56 size 156,-1 BattleSkillsHeading centered",
                "_anox10 383,61: NoWorldSkill (255 255 255)",
                "_anox10 515,90: NoBattleSkills (255 255 255)",
            }));
        }

        [TestCase("picklock", 2f, "WorldSkillName0", "MasteredSkill")]
        [TestCase("Yammer", 1f, "WorldSkillName1", "SkilledSkill")]
        [TestCase("comptalk", 1f, "WorldSkillName2", "SkilledSkill")]
        [TestCase("analyze", 1f, "WorldSkillName3", "SkilledSkill")]
        [TestCase("tractor", 1f, "WorldSkillName4", "SkilledSkill")]
        [TestCase("throwloonie", 1f, "WorldSkillName5", "SkilledSkill")]
        [TestCase("ragemight", 1f, "WorldSkillName6", "SkilledSkill")]
        public void TheOneForTheWorld(string skill, float level, string name, string grade)
        {
            var ada = new Member("Ada");
            ada.WorldSkills.Add(new WorldSkill(skill, level));
            stage.Painter.Height = 13;

            stage.Show(ada);

            // 15 letters are 75 wide, 13 of them 65 and 12 of them 60.
            int left = grade.Length == 13 ? 381 : 383;
            Assert.That(
                stage.Skills.Skip(BEFORE_CHART).Take(2),
                Is.EqualTo(new[] { $"_anox10 376,61: {name} {WHITE}", $"_anox10 {left},76: {grade} {WHITE}" }));
        }

        [Test]
        public void TwoForBattles()
        {
            stage.Show(stage.Skilled("Ada", 15, 30)).Pass(1f);

            Assert.That(Chart(), Is.EqualTo(new[]
            {
                $"bar 371,120: 30 of 30 {SWEEP}",
                "bar 371,120: none of 30 mark 15, no frame",
                $"fill 416,114 size 1,4 {WHITE}",
                $"fill 416,114 size 76,1 {WHITE}",
                $"fill 492,67 size 1,47 {WHITE}",
                $"fill 492,67 size 10,1 {WHITE}",
                $"fill 502,62 size 1,11 {WHITE}",
                $"_anox10 505,60 cut to 125: Trick 15 {WHITE}",
                "bar 371,120: none of 30 mark 30, no frame",
                $"fill 463,126 size 34,1 {WHITE}",
                $"fill 497,85 size 1,41 {WHITE}",
                $"fill 497,85 size 5,1 {WHITE}",
                $"fill 502,80 size 1,11 {WHITE}",
                $"_anox10 505,78 cut to 125: Trick 30 {WHITE}",
                $"_anox10 505,96: -- {DULL}",
                $"_anox10 505,114: -- {DULL}",
            }));
        }

        [Test]
        public void OneAloneIsTheLastOne()
        {
            stage.Show(stage.Skilled("Ada", 20)).Pass(1f);

            Assert.That(Chart().Skip(1).Take(6), Is.EqualTo(new[]
            {
                "bar 371,120: none of 20 mark 20, no frame",
                $"fill 463,126 size 34,1 {WHITE}",
                $"fill 497,67 size 1,59 {WHITE}",
                $"fill 497,67 size 5,1 {WHITE}",
                $"fill 502,62 size 1,11 {WHITE}",
                $"_anox10 505,60 cut to 125: Trick 20 {WHITE}",
            }));
        }

        [Test]
        public void TheCheapestIsTheFirst()
        {
            stage.Painter.Height = 13;
            stage.Show(stage.Skilled("Ada", 40, 7, 60, 25)).Pass(1f);

            string[] chart = Chart();
            Assert.That(
                chart.Where(line => line.Contains("cut")).Select(line => line.Split(' ')[1] + line.Split(':')[1]),
                Is.EqualTo(new[]
                {
                    $"505,60 Trick 7 {WHITE}", $"505,75 Trick 25 {WHITE}", $"505,90 Trick 40 {WHITE}",
                    $"505,105 Trick 60 {WHITE}",
                }));

            // 7 of 60 are 10.5 of 90, which with the half is 11.
            Assert.That(chart.Skip(2).Take(5), Is.EqualTo(new[]
            {
                $"fill 382,108 size 1,10 {WHITE}",
                $"fill 382,108 size 100,1 {WHITE}",
                $"fill 482,65 size 1,43 {WHITE}",
                $"fill 482,65 size 20,1 {WHITE}",
                $"fill 502,62 size 1,8 {WHITE}",
            }));

            // The name of the last one stands so low that its line hardly has to go up.
            Assert.That(chart.Skip(chart.Length - 5).Take(2), Is.EqualTo(new[]
            {
                $"fill 463,126 size 34,1 {WHITE}", $"fill 497,110 size 1,16 {WHITE}",
            }));
        }

        [TestCase(0.09375f, 1)]
        [TestCase(0.5f, 7)]
        [TestCase(0.96875f, 14)]
        public void TheSweepBeforeTheFirst(float seconds, int sweep)
        {
            stage.Sheets.Show(stage.Story, stage.Skilled("Ada", 15, 30));
            string[] chart = ChartAfter(seconds);

            Assert.That(chart[0], Is.EqualTo($"bar 371,120: {sweep} of 30 {SWEEP}"));
            Assert.That(chart[1], Is.EqualTo($"bar 371,120: {sweep} of 30 from 0 mark 15 {PIECE}, no frame"));
            Assert.That(chart[8], Is.EqualTo("bar 371,120: none of 30 mark 30, no frame"));
            Assert.That(chart.Where(line => line.Contains("255 255 255")), Is.Empty);
        }

        [Test]
        public void TheSweepAtTheBeginning()
        {
            stage.Sheets.Show(stage.Story, stage.Skilled("Ada", 15, 30));

            Assert.That(
                Chart().Where(line => line.StartsWith("bar")),
                Is.EqualTo(new[]
                {
                    "bar 371,120: none of 30", "bar 371,120: none of 30 mark 15, no frame",
                    "bar 371,120: none of 30 mark 30, no frame",
                }));
        }

        [Test]
        public void TheSweepBetweenThem()
        {
            stage.Sheets.Show(stage.Story, stage.Skilled("Ada", 15, 30));
            string[] chart = ChartAfter(1f);

            Assert.That(chart[1], Is.EqualTo("bar 371,120: none of 30 mark 15, no frame"));
            Assert.That(chart.Skip(2).Take(6), Has.All.EndsWith(WHITE));
            Assert.That(chart[8], Is.EqualTo("bar 371,120: none of 30 mark 30, no frame"));
            Assert.That(chart.Skip(9), Has.All.EndsWith(DULL));

            chart = ChartAfter(0.375f);
            Assert.That(chart[1], Is.EqualTo("bar 371,120: none of 30 mark 15, no frame"));
            Assert.That(chart[8], Is.EqualTo($"bar 371,120: 20 of 30 from 16 mark 30 {PIECE}, no frame"));
        }

        [Test]
        public void TheSweepBeginsForAnotherMember()
        {
            Member ada = stage.Skilled("Ada", 60), bo = stage.Skilled("Bo", 60);
            stage.Sheets.Show(stage.Story, ada);
            Assert.That(ChartAfter(0.5f)[0], Does.Contain(" 15 of 60 "));

            stage.Sheets.Show(stage.Story, ada);
            Assert.That(ChartAfter(0.5f)[0], Does.Contain(" 30 of 60 "));

            stage.Sheets.Show(stage.Story, bo);
            Assert.That(ChartAfter(0.25f)[0], Does.Contain(" 7 of 60 "));

            stage.Sheets.Show(stage.Story, null);
            stage.Pass(0.5f).Sheets.Show(stage.Story, bo);
            Assert.That(ChartAfter(0.5f)[0], Does.Contain(" 15 of 60 "));
        }

        [Test]
        public void TheSweepGoesOnWhileSomethingIsCompared()
        {
            Member ada = stage.Skilled("Ada", 60);
            stage.Sheets.Show(stage.Story, ada);
            Assert.That(ChartAfter(0.5f)[0], Does.Contain(" 15 of 60 "));

            stage.Compare(SheetStage.Ada("spear"), Slot.Weapon);
            Assert.That(ChartAfter(0.5f)[0], Does.Contain(" 30 of 60 "));

            stage.Compare(null, Slot.Weapon);
            Assert.That(ChartAfter(0.5f)[0], Does.Contain(" 45 of 60 "));
        }

        [Test]
        public void NobodyHasNone()
        {
            Assert.That(stage.Skills, Is.Empty);
            Assert.That(stage.Show(new Member("Ada")).Show(null).Skills, Is.Empty);
        }

        // Without the line that says that there is no skill for the world.
        private string[] Chart() => stage.Skills.Skip(BEFORE_CHART + 1).ToArray();

        private string[] ChartAfter(float seconds)
        {
            stage.Pass(seconds);
            return Chart();
        }
    }
}
