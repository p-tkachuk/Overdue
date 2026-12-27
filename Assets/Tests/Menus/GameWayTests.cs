using System.Linq;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>Where Tab and the arrow keys lead on the page, and where one comes in from outside.</summary>
    [TestFixture]
    public sealed class GameWayTests
    {
        private const string LEFT = "LEFTARROW", RIGHT = "RIGHTARROW", UP = "UPARROW", DOWN = "DOWNARROW", TAB = "TAB";

        private GamesStage stage;

        [SetUp]
        public void SetUp() => stage = new GamesStage();

        [Test]
        public void UpAndDownGoRoundAmongTheDifficulties()
        {
            Enter(0);

            Assert.That(new[] { UP, UP, UP, DOWN, DOWN }.Select(key => stage.Press(key)), Is.EqualTo(new[]
            {
                "ReallyEasy", "WayTooHard", "NormalDifficulty", "WayTooHard", "ReallyEasy",
            }));
        }

        [Test]
        public void UpAndDownGoRoundAmongTheSlots()
        {
            Enter(2);

            stage.Press(UP);
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Slots()[8]));
            stage.Press(DOWN);
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Slots()[0]));
            stage.Press(DOWN);
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Slots()[1]));
        }

        [TestCase(RIGHT, LEFT, HeldKeys.None, "NormalDifficulty")]
        [TestCase(TAB, TAB, HeldKeys.Shift, "out")]
        public void KeysLeadThroughAllColumnsAndBack(string on, string back, HeldKeys held, string end)
        {
            Enter(0);
            stage.Taken();

            Assert.That((stage.Press(on), stage.Seen.First()), Is.EqualTo(("list", "list")), "an empty one too");
            Assert.That((stage.Press(on), stage.Seen.Length), Is.EqualTo(("EmptySlot", 9)));
            Assert.That(stage.Taken(), Is.EqualTo("pointer 361,74; pointer 501,64"));
            Assert.That((stage.Press(on), stage.Seen.Length), Is.EqualTo(("out", 9)));
            Assert.That((stage.Press(back, held), stage.Press(back, held)), Is.EqualTo(("list", "NormalDifficulty")));
            Assert.That(stage.Press(back, held), Is.EqualTo(end));
        }

        [TestCase(RIGHT, "list")]
        [TestCase(LEFT, "NormalDifficulty")]
        public void ShiftChangesNothingWithTheArrows(string key, string to)
        {
            Enter(0);

            Assert.That(stage.Press(key, HeldKeys.Shift), Is.EqualTo(to));
        }

        [Test]
        public void GoingToTheSlotsMeansTheFirstEmptyOne()
        {
            stage.Flow.Add(1, "a");
            stage.Flow.Add(2, "b");
            stage.Flow.Add(4, "d");
            Enter(1);

            stage.Press(RIGHT);

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Slots()[2]));
        }

        [Test]
        public void FullSlotsArePassedOver()
        {
            Fill();
            Enter(1);

            Assert.That(stage.Press(RIGHT), Is.EqualTo("out"));
            Assert.That(stage.Page.Last, Is.SameAs(stage.Slots()[8]), "but from outside one comes to the last");
        }

        [Test]
        public void DimColumnsArePassedOver()
        {
            stage.Desk.WhyNotSave = SaveHindrance.Forbidden;
            Enter(1);
            Assert.That(stage.Press(TAB), Is.EqualTo("out"));

            stage.Page.Hide();
            stage.Open(2);
            stage.Board.WithKeys = stage.List;
            Assert.That((stage.Press(LEFT), stage.Press(RIGHT)), Is.EqualTo(("out", "out")));
        }

        [Test]
        public void OnlyGoingOutBackwardsLeavesNoColumnChosen()
        {
            Enter(0);
            stage.Page.Press(TAB, HeldKeys.Shift);
            stage.Frame();
            Assert.That(stage.Seen, Has.Length.EqualTo(3), "the frame did not take the keys");

            stage.Page.Press(TAB, HeldKeys.Shift);
            stage.Board.WithKeys = null;
            stage.Frame();
            Assert.That(stage.Seen, Is.Empty);

            stage.PointAtColumn(2);
            stage.Board.GoTo(stage.Slots()[0]);
            stage.Page.Press(TAB, HeldKeys.None);
            stage.Board.WithKeys = null;
            stage.Frame();
            Assert.That(stage.Seen, Has.Length.EqualTo(9));
        }

        [Test]
        public void TheLeftArrowGoesOutBackwardsToo()
        {
            stage.Open(2);
            stage.Board.WithKeys = stage.List;

            Assert.That(stage.Page.Press(LEFT, HeldKeys.None), Is.False);
            stage.Board.WithKeys = null;
            stage.Frame();

            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void OtherKeysAndKeysOfOthersAreNotThePages()
        {
            Enter(0);
            Assert.That((stage.Page.Press("ENTER", HeldKeys.None), stage.Page.Press(UP, HeldKeys.None)),
                Is.EqualTo((false, false)));
            stage.Board.WithKeys = null;
            Assert.That(stage.Page.Press(TAB, HeldKeys.None), Is.False);
            Assert.That(stage.Seen, Has.Length.EqualTo(3));
        }

        [TestCase(true, "NormalDifficulty", "EmptySlot")]
        [TestCase(false, "NormalDifficulty", "list")]
        public void FromOutsideOneComesToTheFirstOrTheLastColumn(bool maySave, string first, string last)
        {
            stage.Flow.Add(7, "g");
            stage.Desk.WhyNotSave = maySave ? SaveHindrance.None : SaveHindrance.LeaderHeld;
            stage.Open();

            Control one = stage.Page.First, other = stage.Page.Last;
            Assert.That(stage.Seen, Is.Empty, "asking for them chooses nothing");
            stage.Board.GoTo(other);
            stage.Frame();
            Assert.That((stage.WithKeys, stage.Seen.First()), Is.EqualTo((last, last)));
            stage.Board.GoTo(one);
            stage.Frame();
            Assert.That((stage.WithKeys, stage.Seen.Length), Is.EqualTo((first, 3)));
        }

        [Test]
        public void AnEmptyListIsNotEnteredFromOutside()
        {
            stage.Desk.WhyNotSave = SaveHindrance.NoGame;
            stage.Open();
            Assert.That(stage.Page.Last, Is.SameAs(stage.Button("NormalDifficulty")));

            stage.Page.Hide();
            stage.Flow.Add(12, "l");
            stage.Open(2);

            Assert.That((stage.Page.First, stage.Page.Last), Is.EqualTo(((Control)stage.List, (Control)stage.List)));
        }

        // Points at a column and gives the control the keys that one goes to in it.
        private void Enter(int column)
        {
            stage.Open();
            stage.PointAtColumn(column);
            stage.Board.GoTo(
                column == 0 ? stage.Button("NormalDifficulty") : column == 1 ? stage.List : (Control)stage.Slots()[0]);
        }

        private void Fill()
        {
            for (int slot = 1; slot <= 9; slot++)
            {
                stage.Flow.Add(slot, "x");
            }
        }
    }
}
