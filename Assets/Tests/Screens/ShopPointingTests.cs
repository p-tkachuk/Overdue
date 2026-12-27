using NUnit.Framework;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What is heard and said as the pointer goes over the screen, and what has the keys.</summary>
    [TestFixture]
    public sealed class ShopPointingTests
    {
        private ShopStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new ShopStage();
            stage.Counter.Buys.Put("Rope").Put("Lamp", count: 1);
            stage.Counter.Sells.Put("Old coat");
        }

        [Test]
        public void EachControlThatHeComesToIsHeard()
        {
            stage.Open();
            stage.Point(100, 112);
            stage.Frame();
            Assert.That(stage.Heard, Is.EqualTo("movesel3"));
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Board.Corner(60, 110)));

            stage.Point(120, 114);
            stage.Frame();
            Assert.That(stage.Heard, Is.Empty, "still the same");
            stage.Point(120, 134);
            stage.Frame();
            Assert.That(stage.Heard, Is.EqualTo("movesel3"));
            stage.Point(0, 0);
            stage.Frame();
            Assert.That(stage.Heard, Is.Empty);
            Assert.That(stage.Board.WithKeys, Is.Null);
            stage.Point(120, 134);
            stage.Frame();
            Assert.That(stage.Heard, Is.EqualTo("movesel3"), "coming back");
        }

        [Test]
        public void WhatGetsDimLosesTheKeysAndIsHeardWhenItIsBack()
        {
            stage.Open();
            stage.Click(361, 133, isUp: false);
            Assert.That(stage.Heard, Is.EqualTo("movesel3, done, backdoor"));
            Assert.That(stage.CanUse(360, 132), Is.False);
            Assert.That(stage.Board.WithKeys, Is.Null);
            stage.Frame();
            stage.Press("-");

            Assert.That(stage.Heard, Is.EqualTo("backdoor, movesel3"));
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Board.Corner(360, 132)));
        }

        [Test]
        public void AControlThatComesUnderThePointerIsHeard()
        {
            stage.Point(515, 335);
            stage.Door.Shop = stage.Counter;
            stage.Frame();
            stage.Frame(0.6f);
            Assert.That(stage.Heard, Is.EqualTo("distant_event"));
            stage.Frame(0.1f);
            stage.Frame();

            Assert.That(stage.Heard, Is.EqualTo("movesel3"));
        }

        // The place, and the text for buying and for selling.
        [TestCase(0, 0, "ChooseItemsToBuy", "ChooseItemsToSell")]
        [TestCase(100, 112, "SelectShopItem(Rope)", "SelectShopItem(Old coat)")]
        [TestCase(361, 112, "AddToYourShoppingCart(Rope)", "AddToYourSellList(Old coat)")]
        [TestCase(381, 112, "RemoveFromYourShoppingCart(Rope)", "RemoveFromYourSellList(Old coat)")]
        [TestCase(520, 450, "ExitShop(Ropes)", "ExitShop(Ropes)")]
        [TestCase(360, 420, "ResetYourSelections", "ResetYourSelections")]
        [TestCase(370, 380, "BuyTheItemsYouHaveSelected", "SellTheItemsYouHaveSelected")]
        [TestCase(520, 340, "SwitchTheShopToSellMode", "SwitchTheShopToBuyMode")]
        public void TheLineOfHelpSaysWhatAClickDoes(int x, int y, string buying, string selling)
        {
            stage.Counter.Buys.Choose(0, 1);
            stage.Counter.Sells.Choose(0, 1);
            stage.Open();
            stage.Point(x, y);
            stage.Frame();
            string said = stage.Help;
            stage.OpenSelling();
            stage.Point(x, y);
            stage.Frame();

            Assert.That((said, stage.Help), Is.EqualTo((buying, selling)));
        }

        [Test]
        public void TheLineOfHelpNamesThePages()
        {
            stage.Counter.Buys.Fill(24);
            stage.Counter.Sells.Fill(24);
            stage.Open();
            Assert.That(Pages(), Is.EqualTo("NextSalePage, PreviousSalePage, SelectShopItem(L10)"));

            stage.OpenSelling();
            Assert.That(Pages(), Is.EqualTo("NextInventoryPage, PreviousInventoryPage, SelectShopItem(L10)"));
        }

        [Test]
        public void WhileItSlidesTheLineOfHelpNamesNoControlAndNoFace()
        {
            stage.Open();
            stage.Click(520, 340);
            Assert.That(stage.Help, Is.EqualTo("ChooseItemsToSell"));
            stage.Point(40, 410);
            stage.Frame();
            Assert.That(stage.Help, Is.EqualTo("ChooseItemsToSell"));
            stage.Frame(1f);
            Assert.That(stage.Help, Is.EqualTo("FaceBoxHint"));
            stage.Click(520, 450, isUp: false);

            Assert.That(stage.Help, Is.EqualTo("ChooseItemsToSell"), "on the way out, from the click on");
        }

        [TestCase(29, 420, "ChooseItemsToBuy")]
        [TestCase(311, 420, "ChooseItemsToBuy")]
        [TestCase(40, 396, "ChooseItemsToBuy")]
        [TestCase(30, 397, "FacesHint")]
        [TestCase(310, 479, "FacesHint")]
        [TestCase(62, 402, "FacesHint")]
        [TestCase(63, 410, "FacesHint")]
        [TestCase(62, 436, "FacesHint")]
        [TestCase(30, 403, "FaceThinksItOk(Boots)")]
        [TestCase(62, 435, "FaceThinksItOk(Boots)")]
        [TestCase(80, 410, "FaceLikesIt(Grumpos)")]
        [TestCase(120, 410, "FaceDislikesIt(Pal)")]
        [TestCase(160, 410, "FaceCannotUseIt(Rho)")]
        [TestCase(200, 410, "FaceBoxHint")]
        [TestCase(240, 410, "FaceThinksItOk(Stiletto)")]
        [TestCase(280, 410, "FaceBoxHint")]
        public void TheLineOfHelpSaysHowAFaceLooks(int x, int y, string said)
        {
            People(stage);
            stage.Open();
            stage.Point(x, y);
            stage.Frame();

            Assert.That(stage.Help, Is.EqualTo(said));
        }

        /// <summary>Five people, whom the first thing suits differently. All others are the same to them.</summary>
        internal static void People(ShopStage stage)
        {
            foreach (string name in new[] { "stiletto", "rho", "boots", "pal" })
            {
                stage.Story.Party.Members.Add(new Member(name));
            }

            stage.Story.Party.Others.Add(new Member("grumpos"));
            stage.Tastes.Set("grumpos", "Rope", Liking.Better);
            stage.Tastes.Set("pal", "Rope", Liking.Worse);
            stage.Tastes.Set("rho", "Rope", Liking.CannotWear);
        }

        private string Pages()
        {
            stage.Point(280, 340);
            stage.Frame();
            string on = stage.Help;
            stage.Click(280, 340);
            stage.Point(250, 340);
            stage.Frame();
            string back = stage.Help;
            stage.Point(100, 134);
            stage.Frame();
            return $"{on}, {back}, {stage.Help}";
        }
    }
}
