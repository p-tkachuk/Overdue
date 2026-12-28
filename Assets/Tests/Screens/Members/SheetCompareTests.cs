using System.Linq;
using NUnit.Framework;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The figures beside those with something else on.</summary>
    [TestFixture]
    public sealed class SheetCompareTests
    {
        private const string ARROWS = SheetStage.GRADES + " arrows";

        private SheetStage stage;

        [SetUp]
        public void SetUp() => stage = new SheetStage().Show(SheetStage.FullAda());

        [Test]
        public void WithAnotherCell()
        {
            Member other = SheetStage.Ada("ring", "club", "box", "barrel");
            (other.Level, other.Experience, other.Health, other.MostHealth) = (5, 2500, 1f, 2f);
            (other.Nrg, other.MostNrg, other.NrgAtOnce) = (12.5f, 40f, 5);
            (other.Shields, other.MostShields) = (13, 24);

            stage.Compare(other, Slot.Shield);

            Assert.That(stage.Figures[1], Does.EndWith("[Ada|4]"));
            Assert.That(stage.Row("LevelUp"), Does.StartWith("270 of 900 mark 270 "));
            Assert.That(stage.Row("Health"), Does.StartWith("60.5 of 80 mark 60.5 "));
            Assert.That(
                stage.Row("Nrg"), Is.EqualTo($"12 of 40 mark 12 {SheetStage.RED}, Nrg {SheetStage.GREY}, Both"));
            Assert.That(stage.OverNrg, Is.EqualTo(new[]
            {
                $"bar 455,204: 12 of 40 from 7 {SheetStage.RED}, no frame, lines",
                "bar 455,204: none of 40 mark 24, no frame",
            }));
            Assert.That(
                stage.Shields, Is.EqualTo($"13 of 24 mark 13 {SheetStage.RED}, Shield {SheetStage.GREY}, Both"));
            Assert.That(Starts("Might", "Agility", "Wisdom"), Is.EqualTo(new[]
            {
                "10 of 100 mark 10", "21 of 100 mark 21", "42 of 100 mark 42",
            }));
            Assert.That(
                Starts("Beefiness", "Beat", "Speed", "BeatBlock", "MysBeat", "MysBlock"), Is.EqualTo(new[]
                {
                    "28 of 100 before 21 mark 10", "24 of 100 before 17 mark 15", "29 of 100 before 22 mark 21",
                    "25 of 100 before 18 mark 31", "56 of 100 before 49 mark 42", "57 of 100 before 50 mark 26",
                }));
            Assert.That(stage.Figures.Count(line => line.EndsWith(" arrows")), Is.EqualTo(6 + 1));
            Assert.That(Starts("Weapon", "MysPower", "MysAffinity"), Is.EqualTo(new[]
            {
                "45 of 100 mark 45", "45 of 100 mark 45", "55 of 100 before 45 mark 45",
            }));
        }

        [Test]
        public void TheSliderIsDimAndKeepsItsHelp()
        {
            stage.Compare(SheetStage.Ada("ring", "club"), Slot.Shield);
            Assert.That((stage.Slider.IsDim, stage.Slider.Help), Is.EqualTo((true, "ModifyYourShieldSettings")));
            Assert.That(stage.Shields, Does.StartWith("-1 of -1, ").And.EndsWith("Both --"));

            stage.Show(SheetStage.Ada("club")).Compare(SheetStage.FullAda(), Slot.Shield);
            Assert.That((stage.Slider.IsDim, stage.Slider.Help), Is.EqualTo((true, (string)null)));
            Assert.That(stage.Shields, Does.StartWith("30 of 60 "));

            stage.Compare(null, Slot.Shield);
            Assert.That(stage.Shields, Does.StartWith("-1 of -1, "));
        }

        [Test]
        public void AnotherWeapon()
        {
            stage.Show(SheetStage.Ada("club")).Compare(SheetStage.Ada("spear"), Slot.Weapon);
            Assert.That(
                stage.Row("Weapon"),
                Is.EqualTo("90 of 100 before 45 mark 45 ByValue, Weapon (160 160 160), " + ARROWS));

            stage.Show(SheetStage.Ada()).Compare(SheetStage.Ada("spear"), Slot.Weapon);
            Assert.That(
                stage.Row("Weapon"),
                Is.EqualTo("90 of 100 before -1 ByValue, Weapon (160 160 160), " + ARROWS));
        }

        [Test]
        public void AnotherDeviceIsOnlyInItsOwnRows()
        {
            stage.Compare(SheetStage.Ada("ring", "ring", "club", "cell", "crate"), Slot.Mystech);

            Assert.That(
                stage.Row("MysPower"),
                Is.EqualTo($"60 of 100 before 45 mark 45 ByValue, MysPower {SheetStage.GREY}, {SheetStage.GRADES}"));
            Assert.That(
                stage.Row("MysAffinity"),
                Is.EqualTo($"40 of 100 before 45 mark 45 ByValue, MysAffinity {SheetStage.GREY}, {SheetStage.GRADES}"));
            Assert.That(stage.Row("Beat"), Does.StartWith("17 of 100 mark 15 "));
            Assert.That(stage.Slider.IsDim, Is.False);
        }

        [Test]
        public void ADeviceForWhoHasNone()
        {
            stage.Show(SheetStage.Ada("club", "cell")).Compare(SheetStage.Ada("club", "cell", "crate"), Slot.Mystech);

            Assert.That(
                stage.Row("MysPower"),
                Is.EqualTo($"60 of 100 before -1 ByValue, MysPower {SheetStage.GREY}, {SheetStage.GRADES}"));
            Assert.That(stage.Row("MysAffinity"), Does.EndWith(SheetStage.GRADES));
        }

        [Test]
        public void ADeviceTakenOff()
        {
            stage.Compare(SheetStage.Ada("ring", "club", "cell"), Slot.Mystech);

            Assert.That(
                stage.Row("MysPower"),
                Is.EqualTo("-1 of 100 before 45 mark 45, MysPower (160 160 160), " + ARROWS));
            Assert.That(stage.Slider.IsDim, Is.True);

            stage.Show(SheetStage.Ada("ring")).Compare(SheetStage.Ada("band"), Slot.Aux);
            Assert.That(stage.Row("MysPower"), Does.EndWith("Both --"));
        }

        [TestCase("box", false)]
        [TestCase("cell", true)]
        [TestCase("band", true)]
        public void TakingOffTheLastWithEffects(string left, bool isCompared)
        {
            stage.Show(SheetStage.Ada("club", left, "ring")).Compare(SheetStage.Ada("club", left), Slot.Aux);

            Assert.That(stage.Row("Beat").EndsWith(" arrows"), Is.EqualTo(isCompared));
        }

        [Test]
        public void TheLastDeviceGoesByWhatIsLeftEvenThen()
        {
            stage.Show(SheetStage.Ada("club", "box")).Compare(SheetStage.Ada("club"), Slot.Mystech);

            Assert.That(
                stage.Row("MysPower"),
                Is.EqualTo($"-1 of 100 before 45 mark 45, MysPower {SheetStage.GREY}, {SheetStage.GRADES}"));
        }

        [Test]
        public void AllButTwoRowsAreFullAtOnce()
        {
            stage.Sheets.Show(stage.Story, SheetStage.FullAda());
            stage.Pass(0.25f).Compare(SheetStage.Ada("ring", "club", "box", "barrel"), Slot.Shield);

            Assert.That(Growing(), Is.EqualTo(new[] { "bar 455,188", "bar 455,204" }));
            Assert.That(stage.Figures.Where(line => line.Contains("grown")), Has.All.EndsWith(", grown 0.25"));
            Assert.That(stage.Shields, Does.EndWith("Both"));

            stage.Compare(null, Slot.Shield);
            Assert.That(Growing(), Has.Length.EqualTo(15));
            Assert.That(stage.Shields, Does.EndWith("Both, grown 0.25"));

            stage.Pass(0.75f);
            Assert.That(Growing(), Is.Empty);
        }

        [Test]
        public void WithAnotherDeviceAllRowsGoOnFillingUp()
        {
            stage.Sheets.Show(stage.Story, SheetStage.FullAda());
            stage.Pass(0.25f).Compare(SheetStage.Ada("ring", "club", "cell", "crate"), Slot.Mystech);

            Assert.That(Growing(), Has.Length.EqualTo(15));
        }

        [Test]
        public void NobodyIsComparedWithNobody()
        {
            stage = new SheetStage().Compare(SheetStage.FullAda(), Slot.Weapon).Pass(0.25f);
            Assert.That((stage.Figures.Length, stage.Skills.Length, stage.Slider.IsDim), Is.EqualTo((0, 0, true)));

            stage.Show(SheetStage.FullAda()).Show(null).Compare(SheetStage.Ada("spear"), Slot.Weapon).Pass(0.25f);
            Assert.That((stage.Figures.Length, stage.Skills.Length, stage.Slider.IsDim), Is.EqualTo((0, 0, true)));
        }

        [Test]
        public void ItIsForgottenWhenSomebodyIsShown()
        {
            Member other = SheetStage.Ada("ring", "club", "box", "barrel");
            stage.Compare(other, Slot.Shield).Show(SheetStage.FullAda());

            Assert.That(stage.Row("Beat"), Does.StartWith("17 of 100 mark 15 "));
            Assert.That(stage.Slider.IsDim, Is.False);
        }

        private string[] Growing() =>
            stage.Figures.Where(line => line.Contains("grown")).Select(line => line.Split(':')[0]).ToArray();

        // The numbers of these rows.
        private string[] Starts(params string[] titles) =>
            titles.Select(title => stage.Row(title)).Select(row => row.Substring(0, row.IndexOf(" ByValue"))).ToArray();
    }
}
