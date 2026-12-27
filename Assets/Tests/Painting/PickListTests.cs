using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>
    /// How a pick list is worked: it stands at 100, 50, is 80 wide, and shows five rows of 9. Its bar begins at 164.
    /// </summary>
    public sealed class PickListTests
    {
        private BoardStage stage;

        [SetUp]
        public void SetUp() => stage = new BoardStage();

        [Test]
        public void PointingChoosesAndTakesTheKeys()
        {
            PickList list = stage.Pick(4);
            stage.Point(110f, 60f);
            Assert.That(stage.Taken(), Is.EqualTo("list chose 1"));
            Assert.That(stage.Board.WithKeys, Is.EqualTo(list));
            stage.Point(110f, 67.9f);
            Assert.That(stage.Taken(), Is.Empty);
            stage.Point(110f, 68f);
            Assert.That(stage.Taken(), Is.EqualTo("list chose 2"));
        }

        [Test]
        public void ThePointerCountsOnlyWhenItGoesUpOrDown()
        {
            PickList list = stage.Pick(4);
            stage.Point(110f, 60f);
            stage.Board.Press("DOWNARROW");
            stage.Frame();
            stage.Point(140f, 60.9f);
            Assert.That(list.Chosen, Is.EqualTo(2));
            stage.Board.WithKeys = null;
            stage.Point(300f, 60f);
            stage.Point(110f, 60f);
            Assert.That(list.Chosen, Is.EqualTo(2));
            Assert.That(stage.Board.WithKeys, Is.Null);
            stage.Point(110f, 61f);
            Assert.That(list.Chosen, Is.EqualTo(1));
            Assert.That(stage.Board.WithKeys, Is.EqualTo(list));
        }

        [Test]
        public void TheHeightIsKeptForAllPickLists()
        {
            stage.Pick(4);
            PickList other = stage.Pick(4);
            other.X = 300;
            stage.Point(110f, 60f);
            stage.Point(310f, 60f);
            Assert.That(other.Chosen, Is.EqualTo(-1));
            stage.Point(310f, 61f);
            Assert.That(other.Chosen, Is.EqualTo(1));
        }

        [Test]
        public void TheHeightIsKeptWhenTheListsChange()
        {
            stage.Pick(4);
            stage.Point(110f, 60f);
            stage.Board.Clear();
            PickList next = stage.Pick(4);
            stage.Frame();
            Assert.That(next.Chosen, Is.EqualTo(-1));
            Assert.That(stage.Board.WithKeys, Is.Null);
            stage.Point(110f, 61f);
            Assert.That(next.Chosen, Is.EqualTo(1));
        }

        [TestCase(179f)]
        [TestCase(180f)]
        public void TheBarGoesToTheRightSideOfTheList(float x)
        {
            PickList list = stage.Pick(12);
            stage.Point(x, 60f);
            Assert.That(stage.Board.PointedAt, Is.EqualTo(list));
            Assert.That(stage.Board.WithKeys, Is.Null);
            stage.Point(110f, 60f);
            Assert.That(list.Chosen, Is.EqualTo(1));
            stage.Board.WithKeys = null;
            stage.Click(x, 70f);
            Assert.That(stage.Board.WithKeys, Is.EqualTo(list));
            Assert.That((list.Chosen, list.Top), Is.EqualTo((1, 0)));
        }

        [Test]
        public void ADimRowIsChosenByPointingAndNotStartedByAClick()
        {
            PickList list = stage.Pick(4);
            list.Rows[1].IsDim = true;
            stage.Click(110f, 60f);
            Assert.That(stage.Taken(), Is.EqualTo("list chose 1"));
            stage.Board.Press("ENTER");
            Assert.That(stage.Taken(), Is.EqualTo("list started 1"));
        }

        [Test]
        public void AClickStartsTheRow()
        {
            PickList list = stage.Pick(4);
            stage.Click(110f, 60f);
            Assert.That(stage.Taken(), Is.EqualTo("list chose 1, list started 1"));
            list.Chosen = 3;
            stage.Click(110f, 60f);
            Assert.That(stage.Taken(), Is.EqualTo("list started 1"));
        }

        [Test]
        public void BelowTheLastRowOnlyTheKeysAreTaken()
        {
            PickList list = stage.Pick(2);
            list.Chosen = 0;
            stage.Click(110f, 80f);
            Assert.That(stage.Taken(), Is.Empty);
            Assert.That(list.Chosen, Is.Zero);
            Assert.That(stage.Board.WithKeys, Is.EqualTo(list));
        }

        [Test]
        public void TheListIsAsHighAsItsRows()
        {
            stage.Pick(5);
            stage.Point(110f, 96f);
            Assert.That(stage.Board.PointedAt, Is.Null);
        }

        [Test]
        public void TheBarOnlyScrolls()
        {
            PickList list = stage.Pick(12);
            stage.Point(170f, 60f);
            Assert.That(stage.Board.WithKeys, Is.Null);
            stage.Click(170f, 90f);
            Assert.That(list.Top, Is.EqualTo(1));
            Assert.That(stage.Board.WithKeys, Is.EqualTo(list));

            // The slider stands at 64, and goes on for one row less than are shown.
            stage.Click(170f, 78f);
            stage.Click(170f, 90f);
            list.Top = 7;
            stage.Click(170f, 52f);
            Assert.That(list.Top, Is.EqualTo(6));
            Assert.That(list.Chosen, Is.EqualTo(-1));
            Assert.That(stage.Taken(), Is.Empty);

            // From the bar onto the row beside it.
            stage.Point(110f, 52f);
            Assert.That(stage.Taken(), Is.EqualTo("list chose 6"));
        }

        [Test]
        public void TheSliderIsDragged()
        {
            PickList list = stage.Pick(26);
            list.Height = 90;
            stage.Down(170f, 70f);

            // Sixteen rows beyond the ten, over a way of 45.
            stage.Point(170f, 90f);
            Assert.That(list.Top, Is.EqualTo(7));
            stage.Point(300f, 90f);
            Assert.That(list.Top, Is.Zero);
        }

        [Test]
        public void ARowIsThatOfTheListAsItHasScrolled()
        {
            PickList list = stage.Pick(12);
            list.Top = 4;
            stage.Click(110f, 60f);
            Assert.That(stage.Taken(), Is.EqualTo("list chose 5, list started 5"));
        }

        [Test]
        public void ACallCanTakeTheListAwayBeforeTheClick()
        {
            PickList list = stage.Pick(4);
            list.HasChosen = () => stage.Board.Clear();
            stage.Click(110f, 60f);
            Assert.That(stage.Taken(), Is.Empty);
            Assert.That(stage.Board.PointedAt, Is.Null);
        }

        [Test]
        public void ADimListIsPassedBy()
        {
            PickList list = stage.Pick(4);
            list.IsDim = true;
            stage.Click(110f, 60f);
            Assert.That(list.Chosen, Is.EqualTo(-1));
        }

        [Test]
        public void OneThatNeverHasTheKeysChoosesAllTheSame()
        {
            stage.Pick(4).NeverHasKeys = true;
            stage.Click(110f, 60f);
            Assert.That(stage.Taken(), Is.EqualTo("list chose 1, list started 1"));
            Assert.That(stage.Board.WithKeys, Is.Null);
        }

        [Test]
        public void ItDoesNothingWhenThePointerIsSomebodyElses()
        {
            PickList list = stage.Pick(4);
            stage.Pointer.Place = new System.Numerics.Vector2(110f, 60f);
            stage.Board.Frame(false);
            Assert.That(list.Chosen, Is.EqualTo(-1));
        }
    }
}
