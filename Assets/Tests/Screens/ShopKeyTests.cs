using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The list, its ten rows, and the keys and the wheel for it.</summary>
    [TestFixture]
    public sealed class ShopKeyTests
    {
        private ShopStage stage;

        [SetUp]
        public void SetUp() => stage = new ShopStage();

        // The first line shown and the selected one, and how often the player hears that another one is selected.
        [TestCase(14, "", "0, 0", 0)]
        [TestCase(14, "DOWNARROW MWHEELDOWN DOWNARROW MWHEELUP UPARROW", "0, 1", 5)]
        [TestCase(14, "UPARROW", "0, 0", 0)]
        [TestCase(14, "PGUP", "0, 0", 0)]
        [TestCase(14, "HOME", "0, 0", 0)]
        [TestCase(14, "PGDN", "0, 9", 1)]
        [TestCase(14, "PGDN PGDN", "4, 13", 2)]
        [TestCase(14, "PGDN PGDN PGDN DOWNARROW END", "4, 13", 2)]
        [TestCase(14, "PGDN DOWNARROW", "4, 10", 2)]
        [TestCase(14, "PGDN MWHEELDOWN", "4, 10", 2)]
        [TestCase(14, "END", "4, 13", 1)]
        [TestCase(14, "END PGUP", "4, 4", 2)]
        [TestCase(14, "END PGUP PGUP", "0, 0", 3)]
        [TestCase(14, "END PGUP UPARROW", "0, 3", 3)]
        [TestCase(14, "END PGUP MWHEELUP", "0, 3", 3)]
        [TestCase(14, "END HOME", "0, 0", 2)]
        [TestCase(25, "PGDN DOWNARROW", "9, 10", 2)]
        [TestCase(25, "PGDN PGDN", "9, 18", 2)]
        [TestCase(25, "PGDN PGDN PGDN", "15, 24", 3)]
        [TestCase(25, "END", "15, 24", 1)]
        [TestCase(25, "END PGUP PGUP", "6, 6", 3)]
        [TestCase(25, "END PGUP UPARROW", "6, 14", 3)]
        [TestCase(12, "END PGUP UPARROW", "0, 1", 3)]
        [TestCase(4, "PGDN PGDN", "0, 3", 1)]
        [TestCase(4, "END END DOWNARROW", "0, 3", 1)]
        [TestCase(10, "PGDN PGDN DOWNARROW", "0, 9", 1)]
        public void KeysAndWheelGoThroughTheList(int lines, string keys, string shown, int sounds)
        {
            stage.Counter.Buys.Fill(lines);
            stage.Open();
            foreach (string key in keys.Split(' '))
            {
                stage.Press(key);
            }

            Assert.That(stage.Shown, Is.EqualTo(shown));
            Assert.That(stage.Heard, Is.EqualTo(string.Join(", ", Enumerable.Repeat("done", sounds))));
        }

        [TestCase("+", HeldKeys.None, 7)]
        [TestCase("=", HeldKeys.None, 7)]
        [TestCase("RIGHTARROW", HeldKeys.None, 7)]
        [TestCase("=", HeldKeys.Control, 16)]
        [TestCase("RIGHTARROW", HeldKeys.Control | HeldKeys.Shift, 16)]
        [TestCase("=", HeldKeys.Shift, 7)]
        [TestCase("-", HeldKeys.None, 5)]
        [TestCase("LEFTARROW", HeldKeys.None, 5)]
        [TestCase("-", HeldKeys.Control, 0)]
        [TestCase("LEFTARROW", HeldKeys.Control, 0)]
        [TestCase("ESCAPE", HeldKeys.None, 6)]
        [TestCase("1", HeldKeys.None, 6)]
        public void KeysChooseMoreAndLess(string key, HeldKeys held, int chosen)
        {
            stage.Counter.Buys.Fill(3);
            stage.Counter.Buys.Choose(1, 6);
            stage.Open();
            stage.Press(key, held);

            Assert.That(stage.Counter.Buys.Lines[1].Chosen, Is.EqualTo(chosen));
            Assert.That(stage.Heard, Is.EqualTo(chosen == 6 ? string.Empty : "backdoor"), "and no line gets selected");
            Assert.That(stage.Screen.IsOpen, Is.True);
        }

        [Test]
        public void ItIsHeardAlsoWhenNothingMoreCanBeChosen()
        {
            stage.Counter.Buys.Put("Rope", count: 1);
            stage.Open();
            stage.Press("-");
            stage.Press("=", times: 2);

            Assert.That(stage.Counter.Buys.Lines[0].Chosen, Is.EqualTo(1));
            Assert.That(stage.Heard, Is.EqualTo("backdoor, backdoor, backdoor"));
        }

        [Test]
        public void ThePageButtonsTakeTheMarkAlong()
        {
            stage.Counter.Buys.Fill(14);
            stage.Open();
            Assert.That((stage.CanUse(278, 330), stage.CanUse(246, 330)), Is.EqualTo((true, false)));
            stage.Press("DOWNARROW", times: 2);
            string heard = stage.Heard;
            stage.Click(280, 340);
            Assert.That(stage.Shown, Is.EqualTo("4, 6"));
            Assert.That(stage.Heard, Is.EqualTo("movesel3, done"));
            Assert.That((stage.CanUse(278, 330), stage.CanUse(246, 330)), Is.EqualTo((false, true)));

            stage.Click(250, 340);
            Assert.That(stage.Shown, Is.EqualTo("0, 2"));
            Assert.That(heard, Is.EqualTo("done, done"));
        }

        [TestCase(10, false)]
        [TestCase(11, true)]
        public void APageButtonNeedsALineUnderTheTen(int lines, bool canTurn)
        {
            stage.Counter.Buys.Fill(lines);
            stage.Open();

            Assert.That(stage.CanUse(278, 330), Is.EqualTo(canTurn));
            Assert.That(stage.CanUse(246, 330), Is.False);
        }

        [Test]
        public void OnAnEmptySideKeysDoNothing()
        {
            stage.Counter.Sells.Fill(1);
            stage.Open();
            foreach (string key in "HOME END PGUP PGDN UPARROW DOWNARROW = -".Split(' '))
            {
                stage.Press(key);
            }

            Assert.That(stage.Heard, Is.Empty);
            Assert.That(stage.Counter.Sells.Total, Is.Zero);
        }

        [Test]
        public void EachSideKeepsItsPlace()
        {
            stage.Counter.Buys.Fill(14);
            stage.Counter.Sells.Fill(12);
            stage.Open();
            stage.Press("PGDN", times: 2);
            stage.Click(520, 340);
            stage.Frame(1f);
            Assert.That(stage.Shown, Is.EqualTo("0, 0"));

            stage.Press("DOWNARROW");
            stage.Click(520, 340);
            stage.Frame(1f);
            Assert.That(stage.Shown, Is.EqualTo("4, 13"));
        }

        [Test]
        public void EnterIsForTheButtonThatHePointsAt()
        {
            stage.Counter.Buys.Put("Rope").Put("Lamp", count: 1);
            stage.Open();
            stage.Press("ENTER");
            Assert.That(stage.Heard, Is.Empty);
            stage.Point(361, 133);
            stage.Frame();
            stage.Screen.Press("ENTER", HeldKeys.None);
            stage.Screen.Press("ENTER", HeldKeys.None);

            Assert.That(stage.Counter.Buys.Lines[1].Chosen, Is.EqualTo(1));
            Assert.That(stage.Heard, Is.EqualTo("movesel3, done, backdoor"), "the second one finds it dim");
        }
    }
}
