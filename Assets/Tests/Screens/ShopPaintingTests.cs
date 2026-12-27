using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What a side shows, from the back to the front, with the letters of <see cref="ShopPainter"/>.</summary>
    [TestFixture]
    public sealed class ShopPaintingTests
    {
        private const string FIRST_OF_ROW = "fill 353.5,";
        private const string FACES = "graphics/interface/shop/";
        private ShopStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new ShopStage();
            stage.Counter.Buys.Put("Rope", count: 100, price: 12, owned: 3).Put("Lamp", count: 1, price: 1500);
            stage.Counter.Buys.Choose(1, 1);
            stage.Counter.Buys.Choose(0, 11);
            stage.Counter.Sells.Put("Old coat", count: 1, price: 1500).Put("Hat", count: 2);
        }

        [Test]
        public void ASideHasItsFramesTextsAndPictures()
        {
            ShopPointingTests.People(stage);
            stage.Open();

            Assert.That(stage.Paint().Skip(1).TakeWhile(one => !one.StartsWith(FIRST_OF_ROW)), Is.EqualTo(Lines(@"
                fill 330,329 to 463,363: 48 48 48
                fill 50,329 to 313,363: 48 48 48
                fill 432,109 to 436,347: 0 240 255
                thick frame 50,20 size 413,40
                thick frame 50,80 size 263,25
                thick frame 330,80 size 133,25
                thick frame 30,397 size 280,45
                thin frame 330,107 size 133,220
                thin frame 50,107 size 263,220
                thin frame 330,329 size 133,34
                thin frame 50,329 size 263,34
                _main12 239,24 Ropes: 0 240 255
                _standardthin 239,44 Knots: 0 240 255
                thin frame 483,20 size 128,128
                picture graphics/ropes.png 483,20 stretched 128,128
                _main12 60,84 ItemColumn: 0 240 255
                _main12 303,84 $: 0 240 255
                _main12 345,84 #: 0 240 255
                _main12 439,84 $$$: 0 240 255
                lit thin frame 360,345 size 101,15
                fill 360,345 to 461,360: 1 1 1
                thick frame 483,383 size 147,25
                thin frame 483,410 size 147,24
                _main12 525,388 PartyCash: 0 240 255
                lit thin frame 503,414 size 107,15
                fill 503,414 to 610,429: 1 1 1
                prochars2 587,417 500: 255 255 255
                picture graphics/interface/shop/shop_nub_1.tga 465,319
                picture graphics/interface/shop/shop_nub_1.tga 320,365
                picture graphics/interface/shop/shop_nub_1.tga 465,436
                picture graphics/interface/shop/shop_nub_2.tga 465,275
                picture graphics/interface/shop/shop_left_1.tga 0,4
                picture graphics/interface/shop/shop_left_2.tga 0,254
                prochars2 432,348 1632: 160 0 0
                picture graphics/interface/shop/boots_facen.tga 30,403
                picture graphics/interface/shop/grumpos_faceh.tga 70,403
                picture graphics/interface/shop/pal_facea.tga 110,403
                picture graphics/interface/shop/rho_faceb.tga 150,403
                picture graphics/interface/shop/stiletto_facen.tga 230,403
                anox5 53,331 from 53 to 249, last 343, About Rope: 255 255 255
                anox5 53,355 OwnedByParty(3): 255 255 255")));
        }

        [Test]
        public void ARowHasItsLineOrIsEmpty()
        {
            stage.Open();
            string[] rows = stage.Paint().SkipWhile(one => !one.StartsWith(FIRST_OF_ROW))
                .TakeWhile(one => one != "controls").ToArray();

            Assert.That(rows.Take(28), Is.EqualTo(Lines(@"
                fill 353.5,117.5 to 381.5,120.5: 0 240 255
                lit thin frame 335,111 size 20,15
                fill 335,111 to 355,126: 1 1 1
                lit thin frame 400,111 size 60,15
                fill 400,111 to 460,126: 1 1 1
                fill 60,110 to 310,126: 0 240 255
                anoxthin 62,112 Rope: 1 1 1
                prochars3 287,114 $12: 1 1 1
                prochars3 341,114 11: 0 240 255
                prochars3 439,114 132: 0 240 255
                fill 51.5,128.5 to 311.5,129.5: 0 80 96
                fill 353.5,139.5 to 381.5,142.5: 0 240 255
                lit thin frame 335,133 size 20,15
                fill 335,133 to 355,148: 1 1 1
                lit thin frame 400,133 size 60,15
                fill 400,133 to 460,148: 1 1 1
                anoxthin 62,134 Lamp: 0 240 255
                prochars3 273,136 $1500: 0 240 255
                _anox6 52,136 @: 0 240 255
                prochars3 348,136 1: 0 240 255
                prochars3 432,136 1500: 0 240 255
                fill 51.5,150.5 to 311.5,151.5: 0 80 96
                fill 353.5,161.5 to 381.5,164.5: 0 80 96
                thin frame 335,155 size 20,15
                fill 335,155 to 355,170: 1 1 1
                thin frame 400,155 size 60,15
                fill 400,155 to 460,170: 1 1 1
                fill 51.5,172.5 to 311.5,173.5: 0 80 96")));
            Assert.That(rows.Length, Is.EqualTo(28 + 7 * 6 - 1));
            Assert.That(rows.Last(), Is.EqualTo("fill 400,309 to 460,324: 1 1 1"), "no line under the last row");
            stage.Press("DOWNARROW");
            Assert.That(stage.Paint(), Has.Member("anoxthin 62,134 Lamp: 1 1 1"));
            Assert.That(stage.Paint(), Has.Member("_anox6 52,136 @: 0 240 255"), "beside the mark");
        }

        [Test]
        public void SellingShowsNeitherTheLastPieceNorTooMuch()
        {
            stage.Counter.Sells.Choose(0, 1);
            stage.OpenSelling();
            string[] painted = stage.Paint();

            Assert.That(painted, Has.None.StartsWith("_anox6"));
            Assert.That(painted, Has.Member("prochars2 432,348 1500: 0 160 0"));
            Assert.That(painted, Has.Member("anoxthin 62,112 Old coat: 1 1 1"));
        }

        [TestCase(1631, "160 0 0")]
        [TestCase(1632, "0 160 0")]
        public void TheSumIsRedWhenItIsMoreThanTheMoney(int money, string color)
        {
            stage.Story.Party.Money = money;
            stage.Open();

            Assert.That(stage.Paint(), Has.Member($"prochars2 432,348 1632: {color}"));
        }

        [Test]
        public void ThePartysMoneyIsThatOfNow()
        {
            stage.Open();
            stage.Story.Party.Money = 2000;
            stage.Frame();
            stage.Click(370, 380);

            Assert.That(stage.Paint(), Has.Member("prochars2 587,417 368: 255 255 255"));
        }

        [TestCase(null)]
        [TestCase("none.png")]
        public void AShopWithoutPictureAndSloganGetsOthers(string picture)
        {
            stage.Counter.Shop.Picture = picture;
            stage.Counter.Shop.Slogan = null;
            stage.Painter.Missing.Add("graphics/none.png");
            stage.Painter.Missing.Add("_main12");
            stage.Open();
            string[] painted = stage.Paint();

            Assert.That(painted, Has.Member("picture graphics/anoxstartup.png 483,20 stretched 128,128"));
            Assert.That(painted, Has.Member("_standardthin 190,44 WeReallyNeedASlogan: 0 240 255"));
            Assert.That(painted, Has.None.StartsWith("_main12"));
        }

        [Test]
        public void TheLineOfHelpIsShorterThanTheScreen()
        {
            stage.Open();
            string[] painted = stage.Paint();
            const string START = "part graphics/interface/fatstat/borders.bmp ";

            Assert.That(
                painted.SkipWhile(one => one != "controls").Skip(1), Is.EqualTo(
                    new[] { START + "0,460 of 19,19 size 19,19" }
                        .Concat(Enumerable.Range(1, 23).Select(at => $"{START}{19 * at},460 of 19,38 size 19,19"))
                        .Append(START + "444,460 of 19,0 size 19,19")
                        .Append("_anox10 6,464 ChooseItemsToBuy: 255 255 0")));
        }

        [Test]
        public void TheFacesAreForTheSelectedLineOfTheSideThatIsShown()
        {
            stage.Story.Party.Members.Add(new Member("rho"));
            stage.Tastes.Set("rho", "Rope", Liking.Better);
            stage.Tastes.Set("rho", "Lamp", Liking.Worse);
            stage.Tastes.Set("rho", "Hat", Liking.CannotWear);
            stage.Story.Party.Money = 2000;
            stage.Open();
            string all = Face();
            stage.Press("DOWNARROW");
            all += Face();
            stage.Click(370, 380);
            all += Face();
            Assert.That(all, Is.EqualTo("hah"), "the lamp is gone, so the rope is selected again");

            stage.Click(520, 340);
            stage.Press("END");
            stage.Frame(0.1f);
            Assert.That(
                stage.Paint().Count(one => one.StartsWith($"picture {FACES}rho_faceb.tga ")), Is.EqualTo(2),
                "on both sides");
        }

        [Test]
        public void AnotherSideChangesTheFacesAtOnce()
        {
            stage.Story.Party.Members.Add(new Member("rho"));
            stage.Tastes.Set("rho", stage.Counter.Buys.Lines[0].Name, Liking.Better);
            stage.Open();
            string buying = Face();
            stage.Click(520, 340);
            stage.Frame(1f);

            Assert.That(buying + Face(), Is.EqualTo("hn"));
        }

        [Test]
        public void WithoutALineThereIsNoDescriptionAndNoFace()
        {
            var empty = new ShopStage();
            ShopPointingTests.People(empty);
            empty.Open();
            string[] painted = empty.Paint();

            Assert.That(painted, Has.None.StartsWith("anox5"));
            Assert.That(painted.Where(one => one.Contains("_face")), Is.Empty);
            empty.Point(40, 410);
            empty.Frame();
            Assert.That(empty.Help, Is.EqualTo("FaceBoxHint"));
        }

        private static string[] Lines(string text) => text.Split('\n').Select(one => one.Trim())
            .Where(one => one.Length > 0).ToArray();

        // The letter behind "_face" of the only face that is shown.
        private string Face()
        {
            string face = stage.Paint().Single(one => one.Contains("_face"));
            return face.Substring(face.IndexOf("_face", StringComparison.Ordinal) + 5, 1);
        }
    }
}
