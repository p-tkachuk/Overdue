using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The controls of a side: how they look, when they can be used, and what a click does.</summary>
    [TestFixture]
    public sealed class ShopButtonTests
    {
        private const string PICTURES = "graphics/interface/";
        private ShopStage stage;

        [SetUp]
        public void SetUp() => stage = new ShopStage();

        [TestCase(360, 110, 16, "shop/shop_add")]
        [TestCase(360, 308, 16, "shop/shop_add")]
        [TestCase(380, 110, 16, "shop/shop_rem")]
        [TestCase(380, 308, 16, "shop/shop_rem")]
        [TestCase(278, 330, 32, "shop/shop_pgdn")]
        [TestCase(246, 330, 32, "shop/shop_pgup")]
        public void SmallButtonsHavePictures(int x, int y, int size, string name)
        {
            stage.Open();
            PushButton button = stage.Board.Corner(x, y);

            Assert.That((button.Width, button.Height), Is.EqualTo((size, size)));
            Assert.That(
                new[] { button.Picture, button.BrightPicture, button.DimPicture, button.PressedPicture },
                Is.EqualTo(new[] { ".tga", "_hot.tga", "_dim.tga", "_push.tga" }.Select(end => PICTURES + name + end)));
            Assert.That(button.Text, Is.Null.Or.Empty);
            Assert.That(button.IsStretched, Is.False);
        }

        [TestCase(510, 447, "ShopExitBar", "ShopExitBar")]
        [TestCase(349, 413, "ShopResetBar", "ShopResetBar")]
        [TestCase(365, 376, "BuyBar", "SellBar")]
        [TestCase(510, 330, "SwitchToSellBar", "SwitchToBuyBar")]
        public void BarsHaveTexts(int x, int y, string buying, string selling)
        {
            stage.Open();
            PushButton button = stage.Board.Corner(x, y);

            Assert.That((button.Width, button.Height), Is.EqualTo((96, 16)));
            Assert.That(
                new[] { button.Picture, button.BrightPicture, button.DimPicture, button.PressedPicture },
                Is.EqualTo(new[] { "", "mo", "dk", "hi" }.Select(end => $"{PICTURES}fatstat/fs_bar{end}.tga")));
            Assert.That((button.Text, button.Font, button.IsStretched), Is.EqualTo((buying, "_standardthin", false)));
            Assert.That(stage.Board.Corner(x - 640, y).Text, Is.EqualTo(selling));
        }

        [Test]
        public void WhatCannotBeUsedIsDim()
        {
            stage.Counter.Buys.Put("Rope").Put("Lamp", count: 1);
            stage.Open();

            Assert.That((stage.CanUse(60, 132), stage.CanUse(60, 154)), Is.EqualTo((true, false)), "rows with a line");
            Assert.That(stage.Board.Corner(60, 110).IsUnseen, Is.True);
            Assert.That((stage.Board.Corner(60, 308).Width, stage.Board.Corner(60, 308).Height), Is.EqualTo((250, 16)));
            Assert.That((stage.CanUse(360, 132), stage.CanUse(360, 154)), Is.EqualTo((true, false)), "more");
            Assert.That((stage.CanUse(380, 132), stage.CanUse(365, 376)), Is.EqualTo((false, false)), "nothing chosen");
            Assert.That(
                (stage.CanUse(349, 413), stage.CanUse(510, 447), stage.CanUse(510, 330)),
                Is.EqualTo((true, true, true)));
            Assert.That(stage.CanUse(510 - 640, 447), Is.False, "the other side");

            stage.Click(361, 133, isUp: false);
            Assert.That(
                (stage.CanUse(360, 132), stage.CanUse(380, 132), stage.CanUse(365, 376)),
                Is.EqualTo((false, true, true)), "in the frame of the click");
        }

        [Test]
        public void TheButtonsOfARowSelectItAndChoose()
        {
            stage.Counter.Buys.Fill(14);
            stage.Open();
            stage.Press("END");
            Assert.That(stage.Heard, Is.EqualTo("done"));
            stage.Click(361, 133);
            Assert.That(stage.Heard, Is.EqualTo("movesel3, done, backdoor"));
            stage.Click(361, 133);
            Assert.That(stage.Heard, Is.EqualTo("backdoor"));
            Assert.That((stage.Shown, stage.Counter.Buys.Lines[5].Chosen), Is.EqualTo(("4, 5", 2)));

            stage.Click(381, 133);
            Assert.That(stage.Counter.Buys.Lines[5].Chosen, Is.EqualTo(1));
            Assert.That(stage.Heard, Is.EqualTo("movesel3, backdoor"));

            stage.Click(100, 155);
            Assert.That(stage.Shown, Is.EqualTo("4, 6"));
            Assert.That(stage.Heard, Is.EqualTo("movesel3, done"));
            stage.Click(100, 155);
            Assert.That(stage.Heard, Is.Empty, "it is selected already");
            Assert.That(stage.Counter.Buys.Total, Is.EqualTo(10));
        }

        [Test]
        public void ResetTakesAllBack()
        {
            stage.Counter.Buys.Fill(3);
            stage.Counter.Sells.Fill(1);
            stage.Counter.Sells.Choose(0, 1);
            stage.Open();
            stage.Press("=", times: 2);
            stage.Press("DOWNARROW");
            stage.Press("=");
            Assert.That(stage.Heard, Is.EqualTo("backdoor, backdoor, done, backdoor"));
            stage.Click(360, 420);

            Assert.That(stage.Heard, Is.EqualTo("movesel3, processing"));
            Assert.That(stage.Counter.Buys.Total, Is.Zero);
            Assert.That(stage.Counter.Sells.Total, Is.EqualTo(10), "of this side only");
            Assert.That((stage.CanUse(380, 110), stage.CanUse(365, 376)), Is.EqualTo((false, false)));
            Assert.That(stage.Shown, Is.EqualTo("0, 1"));
        }

        [Test]
        public void TradeIsForTheSideThatIsShown()
        {
            stage.Counter.Buys.Fill(3);
            stage.Counter.Sells.Put("Old coat", count: 2, price: 30);
            stage.Open();
            stage.Press("=", times: 2);
            Assert.That(stage.Heard, Is.EqualTo("backdoor, backdoor"));
            stage.Click(370, 380);
            Assert.That((stage.Heard, stage.Story.Party.Money), Is.EqualTo(("movesel3, processing", 480)));

            stage.Click(520, 340);
            stage.Frame(1f);
            stage.Press("END");
            stage.Press("=", times: 2);
            stage.Click(370, 380);
            Assert.That(stage.Story.Party.Money, Is.EqualTo(540));
        }
    }
}
