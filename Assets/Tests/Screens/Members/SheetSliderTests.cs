using System;
using NUnit.Framework;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The slider with the shields: the board paints it.</summary>
    [TestFixture]
    public sealed class SheetSliderTests
    {
        private SheetStage stage;
        private Member ada;

        [SetUp]
        public void SetUp()
        {
            stage = new SheetStage();
            ada = SheetStage.FullAda();
        }

        [Test]
        public void ItsPlaceAndItsLook()
        {
            NumberSlider slider = stage.Show(ada).Slider;

            Assert.That((slider.X, slider.Y, slider.Width, slider.Height), Is.EqualTo((363, 218, 274, 16)));
            Assert.That((slider.TakesDigits, slider.IsDim), Is.EqualTo((true, false)));
            Assert.That(slider.Help, Is.EqualTo("ModifyYourShieldSettings"));
            Assert.That(
                stage.Shields,
                Is.EqualTo($"30 of 60 mark 30 {SheetStage.DARK_GREEN}, Shield {SheetStage.GREY}, Both"));
        }

        [Test]
        public void WhoHasNoShieldsCanSetNone()
        {
            stage.Sheets.Show(stage.Story, SheetStage.Ada("club"));

            Assert.That((stage.Slider.IsDim, stage.Slider.Help), Is.EqualTo((true, (string)null)));
            Assert.That(stage.Shields, Does.StartWith("-1 of -1, "));
            Assert.That(stage.Shields, Does.EndWith("Both --, grown 0"));

            stage.Sheets.Show(stage.Story, ada);

            Assert.That((stage.Slider.IsDim, stage.Slider.Help), Is.EqualTo((false, "ModifyYourShieldSettings")));
            Assert.That(stage.Shields, Does.EndWith("Both, grown 0"));
        }

        [Test]
        public void ItIsDimForNobody()
        {
            Assert.That(stage.Slider.IsDim, Is.True);
            Assert.That(stage.Show(ada).Slider.IsDim, Is.False);
            Assert.That(stage.Show(null).Slider.IsDim, Is.True);
        }

        [Test]
        public void ItGoesWithTheRecordsAndTheTime()
        {
            stage.Sheets.Show(stage.Story, ada);
            ada.Shields = 12;
            Assert.That(stage.Pass(0.5f).Shields, Does.StartWith("12 of 60 mark 12 ").And.EndsWith("grown 0.5"));

            ada.Shields = 41;
            Assert.That(stage.Pass(0.5f).Shields, Does.StartWith($"41 of 60 mark 41 {SheetStage.RED}"));
            Assert.That(stage.Shields, Does.EndWith("Both"));
        }

        [Test]
        public void ACellThatIsPutOnOrTakenOffCountsAtOnce()
        {
            Member bare = SheetStage.Ada("club");
            stage.Show(bare);
            foreach (int most in new[] { 60, 0, 60 })
            {
                (bare.MostNrg, bare.MostShields) = (most, most);
                stage.Pass(0.25f);

                Assert.That(stage.Slider.IsDim, Is.EqualTo(most == 0));
                Assert.That(stage.Slider.Help, Is.EqualTo(most == 0 ? null : "ModifyYourShieldSettings"));
            }
        }

        [Test]
        public void WhatThePageSetsStays()
        {
            Action changed = () => { }, settled = () => { };
            var ways = new Ways { Up = new PushButton(0, 0) };
            (stage.Slider.Changed, stage.Slider.Settled, stage.Slider.Ways) = (changed, settled, ways);

            stage.Show(ada).Compare(SheetStage.Ada(), Slot.Weapon).Pass(1f).Show(null);

            Assert.That(stage.Slider.Changed, Is.SameAs(changed));
            Assert.That(stage.Slider.Settled, Is.SameAs(settled));
            Assert.That(stage.Slider.Ways, Is.SameAs(ways));
        }
    }
}
