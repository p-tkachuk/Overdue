using System;
using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>
    /// The lists after a trade. <see cref="ShopStage.Shown"/> goes by the names of the lines, which stay the same when
    /// others are gone.
    /// </summary>
    [TestFixture]
    public sealed class ShopTradedTests
    {
        private ShopStage stage;

        [SetUp]
        public void SetUp() => stage = new ShopStage();

        [Test]
        public void TheListStaysWhereItIsAlsoWhenItIsShorterNow()
        {
            stage.Counter.Buys.Fill(17);
            BuyTheLast(3);
            Assert.That(stage.Shown, Is.EqualTo("10, -"));
            Assert.That((stage.CanUse(60, 242), stage.CanUse(60, 264)), Is.EqualTo((true, false)), "rows 6 and 7");
            Assert.That((stage.CanUse(278, 330), stage.CanUse(246, 330)), Is.EqualTo((false, true)));

            stage.Press("PGUP");
            Assert.That(stage.Shown, Is.EqualTo("10, 10"));
        }

        [TestCase(9, 3, "0, 0")]
        [TestCase(10, 3, "3, -")]
        [TestCase(12, 9, "11, -")]
        [TestCase(12, 10, "2, -")]
        public void ItTurnsBackOnlyWhenTooFewAreLeftOrNoneIsInSight(int left, int bought, string shown)
        {
            stage.Counter.Buys.Fill(left);
            BuyTheLast(bought);

            Assert.That(stage.Shown, Is.EqualTo(shown));
        }

        // 30 lines are left. The list begins with the line 21, and the line 0 is selected.
        [TestCase("", "21, -", 0, 0)]
        [TestCase("UPARROW", "21, -", 0, 0)]
        [TestCase("DOWNARROW", "21, -", 1, 1)]
        [TestCase("DOWNARROW DOWNARROW UPARROW", "12, 12", 12, 3)]
        [TestCase("PGUP", "21, 21", 21, 1)]
        [TestCase("PGUP UPARROW", "12, 20", 20, 2)]
        [TestCase("PGDN", "21, 29", 29, 1)]
        [TestCase("PGDN PGDN DOWNARROW", "21, 29", 29, 1)]
        [TestCase("HOME", "0, 0", 0, 0)]
        [TestCase("END", "20, 29", 29, 1)]
        public void KeysGoOnFromALineThatIsOutOfSight(string keys, string shown, int selected, int sounds)
        {
            stage.Counter.Buys.Fill(30);
            BuyTheLast(1);
            foreach (string key in keys.Split(' '))
            {
                stage.Press(key);
            }

            Assert.That((stage.Shown, stage.Counter.Buys.Selected), Is.EqualTo((shown, selected)));
            Assert.That(stage.Heard, Is.EqualTo(string.Join(", ", Enumerable.Repeat("done", sounds))));
        }

        [Test]
        public void ALineOutOfSightIsDescribedAndCanBeChosen()
        {
            stage.Counter.Buys.Fill(30);
            BuyTheLast(1);
            stage.Press("=");

            Assert.That(stage.Counter.Buys.Lines[0].Chosen, Is.EqualTo(1));
            Assert.That(stage.Shown, Is.EqualTo("21, -"));
            Assert.That(stage.Paint().Any(one =>
                one.StartsWith("anox5 53,331 ", StringComparison.Ordinal) && one.Contains("About L0")));
        }

        [Test]
        public void ThePageButtonsDoNotTakeItBeyondTheFirst()
        {
            stage.Counter.Buys.Fill(30);
            BuyTheLast(1);
            stage.Click(250, 340);

            Assert.That((stage.Shown, stage.Counter.Buys.Selected), Is.EqualTo(("12, -", 0)));
            Assert.That(stage.Heard, Is.EqualTo("movesel3"));
        }

        [Test]
        public void TheOtherListStaysToo()
        {
            stage.Counter.Buys.Put("L50");
            stage.Counter.Sells.Fill(12);
            stage.OpenSelling();
            stage.Press("PGDN");
            stage.Click(520, 340);
            stage.Frame(1f);
            stage.Press("=");
            stage.Click(370, 380);
            stage.Click(520, 340);
            stage.Frame(1f);
            Assert.That(stage.Shown, Is.EqualTo("50, -"), "one came in front, so it is the line 10 now");

            stage.Press("DOWNARROW");
            Assert.That(stage.Shown, Is.EqualTo("2, 10"), "they are the lines 3 and 11");
        }

        // Adds so many lines of one piece, opens the shop, and buys them. The first line is selected then.
        private void BuyTheLast(int count)
        {
            int all = stage.Counter.Buys.Lines.Count + count;
            for (int line = all - count; line < all; line++)
            {
                stage.Counter.Buys.Put("L" + line, count: 1);
            }

            stage.Open();
            stage.Press("END");
            stage.Press("=");
            for (int line = 1; line < count; line++)
            {
                stage.Press("UPARROW");
                stage.Press("=");
            }

            stage.Click(370, 380);
            stage.Point(0, 0);
            stage.Frame();
            stage.Machine.Heard.Clear();
        }
    }
}
