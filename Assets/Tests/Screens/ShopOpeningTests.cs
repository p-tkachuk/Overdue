using System.Linq;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Painting;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>When the screen of a shop comes and goes, what it holds meanwhile, and how its sides slide.</summary>
    [TestFixture]
    public sealed class ShopOpeningTests
    {
        private const string PRICE_OF_ALL = "$$$";
        private ShopStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new ShopStage();
            stage.Counter.Buys.Fill(3);
            stage.Counter.Sells.Put("Old coat", 2);
        }

        [Test]
        public void WithoutAShopNothingHappens()
        {
            stage.Frame();

            Assert.That(stage.Screen.IsOpen, Is.False);
            Assert.That(stage.Board.WasPointers, Is.False, "but the board has its frame");
            Assert.That(stage.Holds.Of(Things.Keys), Is.EqualTo(Holder.Walking));
            Assert.That(stage.Heard, Is.Empty);
        }

        [Test]
        public void ItOpensInTheFrameInWhichThereIsAShop()
        {
            stage.Door.Shop = stage.Counter;
            Assert.That(stage.Screen.IsOpen, Is.False);
            stage.Frame(0.3f);

            Assert.That(stage.Screen.IsOpen, Is.True);
            Assert.That(stage.Heard, Is.EqualTo("distant_event"));
            Assert.That(
                new[] { Things.Keys, Things.Pointer, Things.Leader }.Select(stage.Holds.Of),
                Is.All.EqualTo(Holder.Menu));
            Assert.That(stage.Holds.Of(Things.Time), Is.EqualTo(Holder.Walking), "the time goes on");
            string[] painted = stage.Paint();
            Assert.That(painted[0], Is.EqualTo("all over: 0 0 0"));
            Assert.That(painted.Skip(1).Where(one => !one.StartsWith("part ")), Is.EqualTo(new[]
            {
                "controls", "_anox10 6,464 ChooseItemsToBuy: 255 255 0",
            }), "nothing of the sides yet");
        }

        [Test]
        public void ItSlidesInFromAbove()
        {
            stage.Door.Shop = stage.Counter;
            stage.Frame(0.1f);
            var tops = new int[7];
            for (int at = 0; at < tops.Length; at++)
            {
                stage.Frame(0.1f);
                tops[at] = Place(1);
            }

            Assert.That(tops, Is.EqualTo(new[] { -373, -271, -180, -104, -47, -12, 0 }));
        }

        [Test]
        public void TheOtherSideSlidesInAndBack()
        {
            stage.Open();
            stage.Click(520, 340, isUp: false);
            Assert.That(stage.Heard, Is.EqualTo("movesel3, displaychange"));
            Assert.That(Place(0), Is.Zero);
            Assert.That(Slide(), Is.EqualTo(new[] { 219, 403, 531, 602, 632, 639, 0 }), "at last selling is alone");
            Assert.That(stage.Paint().Count(one => one.Contains(PRICE_OF_ALL)), Is.EqualTo(1));
            Assert.That(stage.Board.Corner(510, 330).Text, Is.EqualTo("SwitchToBuyBar"));

            stage.Pointer.Buttons = 0;
            stage.Frame();
            stage.Click(520, 340, isUp: false);

            Assert.That(Slide(), Is.EqualTo(new[] { 420, 236, 108, 37, 7, 0, 0 }));
            Assert.That(stage.Board.Corner(510, 330).Text, Is.EqualTo("SwitchToSellBar"));
        }

        [Test]
        public void SellingLiesToTheLeftOfBuyingAndIsPaintedBehindIt()
        {
            stage.Open();
            stage.Click(520, 340, isUp: false);
            stage.Frame(0.1f);

            Assert.That(
                stage.Paint().Where(one => one.StartsWith("anoxthin")), Is.EqualTo(new[]
                {
                    "anoxthin 281,112 L0: 1 1 1", "anoxthin 281,134 L1: 0 240 255", "anoxthin 281,156 L2: 0 240 255",
                    "anoxthin -359,112 Old coat: 1 1 1",
                }));
            Assert.That(stage.Board.Corner(60 + 219 - 640, 110), Is.Not.Null, "the controls go along");
        }

        [Test]
        public void WhileItSlidesNothingCanBeClickedButKeysCount()
        {
            stage.Door.Shop = stage.Counter;
            stage.Frame();
            stage.Frame(0.6f);
            stage.Click(520, 440);
            Assert.That(stage.Board.Controls.Where(one => !one.IsDim), Is.Empty);

            stage.Press("DOWNARROW");
            Assert.That(stage.Counter.Buys.Selected, Is.EqualTo(1));
            Assert.That(stage.Board.Controls.Where(one => !one.IsDim), Is.Empty);
            stage.Frame(1f);
            stage.Click(520, 340);
            stage.Press("=");

            Assert.That(stage.Counter.Sells.Lines[0].Chosen, Is.EqualTo(1), "for the side that is coming");
            stage.Frame(1f);
            stage.Click(520, 340);
            stage.Press("UPARROW");

            Assert.That(stage.Counter.Buys.Selected, Is.Zero, "and on the way back");
        }

        [Test]
        public void ExitSlidesItOut()
        {
            stage.Open();
            stage.Click(520, 450, isUp: false);
            Assert.That(stage.Heard, Is.EqualTo("movesel3, distant_event"));
            Assert.That(Place(1), Is.Zero);

            var tops = new int[6];
            for (int at = 0; at < tops.Length; at++)
            {
                stage.Frame(0.1f);
                tops[at] = Place(1);
            }

            Assert.That(tops, Is.EqualTo(new[] { -106, -208, -299, -375, -432, -467 }));
            Assert.That(stage.Door.Left, Is.Zero);
            stage.Frame(0.1f);
            Assert.That(stage.Door.Left, Is.EqualTo(1));
        }

        [Test]
        public void OnTheWayOutNothingCanBeDoneAnyMore()
        {
            stage.Open();
            stage.Click(520, 450);
            Assert.That(stage.Board.WithKeys, Is.Null);
            Assert.That(stage.Board.WasPointers, Is.False);
            Assert.That(stage.CanUse(510, stage.Board.Controls.Max(one => one.Y)), Is.True, "but nothing gets dim");
            string heard = stage.Heard;

            stage.Press("DOWNARROW");
            stage.Press("=");
            stage.Press("ENTER");

            Assert.That(heard + stage.Heard, Is.EqualTo("movesel3, distant_event"));
            Assert.That((stage.Counter.Buys.Selected, stage.Counter.Buys.Total), Is.EqualTo((0, 0)));
        }

        [Test]
        public void OnTheWayOutNothingGetsDim()
        {
            stage.Open();
            stage.Press("=");
            stage.Click(520, 450);
            stage.Story.Party.Money = 0;
            stage.Frame();

            Assert.That(stage.Board.Controls.Single(one => (one as PushButton)?.Text == "BuyBar").IsDim, Is.False);
        }

        [Test]
        public void EverythingIsLetGoBeforeTheShopIsLeft()
        {
            stage.Open();
            string seen = null;
            stage.Door.Leaving = () => seen =
                $"{stage.Screen.IsOpen} {stage.Board.Controls.Count} {stage.Holds.Of(Things.Keys)} "
                + $"{stage.Holds.Of(Things.Pointer)} {stage.Holds.Of(Things.Leader)}";
            stage.Click(520, 450);
            stage.Frame(1f);

            Assert.That(seen, Is.EqualTo("False 0 Walking Walking Walking"));
        }

        [Test]
        public void TheNextShopOpensAnew()
        {
            stage.OpenSelling();
            var next = new ShopCounter(stage.Story.Party);
            next.Buys.Fill(20);
            stage.Door.Leaving = () => stage.Door.Shop = next;
            stage.Click(520, 450);
            stage.Frame(1f);
            Assert.That(stage.Screen.IsOpen, Is.False);
            Assert.That(stage.Heard, Does.EndWith("distant_event"));

            stage.Frame();
            Assert.That(stage.Screen.IsOpen, Is.True);
            Assert.That(stage.Heard, Is.EqualTo("distant_event"));
            stage.Frame(1f);
            Assert.That(stage.Shown, Is.EqualTo("0, 0"));
            Assert.That(stage.Board.Corner(510, 330).Text, Is.EqualTo("SwitchToSellBar"));
            stage.Press("END");
            Assert.That(next.Buys.Selected, Is.EqualTo(19));
        }

        [Test]
        public void ANewStoryClosesItWithoutAWord()
        {
            stage.Open();
            stage.Door.Shop = null;
            stage.Screen.Begin(new Story());

            Assert.That(stage.Screen.IsOpen, Is.False);
            Assert.That(stage.Board.Controls, Is.Empty);
            Assert.That(stage.Holds.Of(Things.Keys), Is.EqualTo(Holder.Walking));
            stage.Frame(1f);
            Assert.That(stage.Door.Left, Is.Zero);
            Assert.That(stage.Heard, Is.Empty);
        }

        [Test]
        public void ItStaysOpenWhenTheLevelIsLeft()
        {
            stage.Open();
            stage.Holds.Clear();
            stage.Frame();

            Assert.That(stage.Screen.IsOpen, Is.True);
            Assert.That(
                new[] { Things.Keys, Things.Pointer, Things.Leader }.Select(stage.Holds.Of),
                Is.All.EqualTo(Holder.Menu));
        }

        // Where the left upper corner of the side is that is painted first, from the middle line of its head.
        private int Place(int axis)
        {
            string sum = stage.Paint().First(one => one.Contains(PRICE_OF_ALL));
            string[] place = sum.Split(' ')[1].Split(',');
            return int.Parse(place[axis]) - new[] { 460 - 3 * 7, 84 }[axis];
        }

        private int[] Slide()
        {
            var places = new int[7];
            for (int at = 0; at < places.Length; at++)
            {
                stage.Frame(0.1f);
                places[at] = Place(0);
            }

            return places;
        }
    }
}
