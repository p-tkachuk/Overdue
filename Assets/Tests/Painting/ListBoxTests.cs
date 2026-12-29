using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>
    /// How a list box is worked with the mouse, and lists of both kinds with keys. They stand at 100, 50, are 80 wide,
    /// and show five rows of 9. A bar begins at 164.
    /// </summary>
    public sealed class ListBoxTests
    {
        private BoardStage stage;

        [SetUp]
        public void SetUp() => stage = new BoardStage();

        [Test]
        public void AClickChooses()
        {
            ListBox list = stage.ListBox(4);
            stage.Point(110f, 60f);
            Assert.That(stage.Taken(), Is.Empty);
            stage.Click(110f, 60f);
            stage.Click(110f, 60f);
            Assert.That(stage.Taken(), Is.EqualTo("list chose 1, list chose 1"));
            Assert.That(stage.Board.WithKeys, Is.EqualTo(list));
            list.Rows[2].IsDim = true;
            stage.Click(110f, 70f);
            stage.Click(110f, 90f);
            Assert.That(stage.Taken(), Is.Empty);
            Assert.That(list.Chosen, Is.EqualTo(1));
        }

        [Test]
        public void ItSaysWhatIsPointedAt()
        {
            ListBox list = stage.ListBox(9);
            list.Top = 2;
            list.Rows[3].IsDim = true;
            Assert.That(Pointed(110f, 60f), Is.EqualTo(3));
            Assert.That(Pointed(110f, 50f), Is.EqualTo(2));
            Assert.That(Pointed(163f, 60f), Is.EqualTo(3));
            Assert.That(Pointed(165f, 60f), Is.LessThan(0));
            Assert.That(Pointed(110f, 60f), Is.EqualTo(3));
            Assert.That(Pointed(90f, 60f), Is.LessThan(0));
            list.Rows.RemoveRange(4, 5);
            list.Top = 0;
            Assert.That(Pointed(110f, 90f), Is.LessThan(0));
            Assert.That(Pointed(165f, 60f), Is.EqualTo(1), "without a bar");
            stage.Board.Frame(false);
            Assert.That(list.PointedAt, Is.LessThan(0));

            int Pointed(float x, float y)
            {
                stage.Point(x, y);
                return list.PointedAt;
            }
        }

        [Test]
        public void WhatLiesOverItHasThePointer()
        {
            stage.Button("a", 100, 50, 20, 20);
            ListBox list = stage.ListBox(4);
            stage.Point(110f, 60f);
            Assert.That(list.PointedAt, Is.LessThan(0));
        }

        [TestCase("UPARROW", 6, 5)]
        [TestCase("MWHEELUP", 6, 5)]
        [TestCase("DOWNARROW", 6, 7)]
        [TestCase("MWHEELDOWN", 6, 7)]
        [TestCase("PGUP", 6, 2)]
        [TestCase("KP_PGUP", 6, 2)]
        [TestCase("PGDN", 6, 10)]
        [TestCase("KP_PGDN", 6, 10)]
        [TestCase("HOME", 6, 0)]
        [TestCase("END", 6, 11)]
        [TestCase("PGUP", 3, 0)]
        [TestCase("PGDN", 9, 11)]
        [TestCase("PGUP", 0, 0)]
        [TestCase("PGDN", 11, 11)]
        [TestCase("HOME", 0, 0)]
        [TestCase("END", 11, 11)]
        [TestCase("DOWNARROW", -1, 0)]
        [TestCase("PGDN", -1, 3)]
        [TestCase("PGUP", -1, 0)]
        public void KeysChoose(string key, int from, int to)
        {
            foreach (RowList list in new RowList[] { stage.Pick(12), stage.ListBox(12) })
            {
                list.Chosen = from;
                stage.Board.WithKeys = list;
                Assert.That(stage.Board.Press(key), Is.True);
                Assert.That(stage.Taken(), Is.EqualTo($"list chose {to}"));
                Assert.That(list.Chosen, Is.EqualTo(to));
            }
        }

        [TestCase("MWHEELUP", 5, 4)]
        [TestCase("MWHEELDOWN", 5, 6)]
        [TestCase("MWHEELUP", 0, 0)]
        [TestCase("MWHEELDOWN", 7, 7)]
        public void TheWheelScrollsInsteadIfThePlayerWantsIt(string key, int top, int then)
        {
            stage.Choices.ScrollsListsByWheel = true;
            foreach (RowList list in new RowList[] { stage.Pick(12), stage.ListBox(12) })
            {
                (list.Chosen, list.Top) = (6, top);
                stage.Board.WithKeys = list;
                Assert.That(stage.Board.Press(key), Is.True);
                Assert.That((list.Top, list.Chosen), Is.EqualTo((then, 6)));
                Assert.That(stage.Taken(), Is.Empty);
            }
        }

        [TestCase("UPARROW", 0)]
        [TestCase("UPARROW", -1)]
        [TestCase("DOWNARROW", 11)]
        [TestCase("a", 3)]
        public void AtAnEndTheyDoNot(string key, int from)
        {
            foreach (RowList list in new RowList[] { stage.Pick(12), stage.ListBox(12) })
            {
                list.Chosen = from;
                stage.Board.WithKeys = list;
                Assert.That(stage.Board.Press(key), Is.True);
                Assert.That(stage.Taken(), Is.Empty);
                Assert.That(list.Chosen, Is.EqualTo(from));
            }
        }

        [Test]
        public void AnEmptyListHasNoKeys()
        {
            foreach (RowList list in new RowList[] { stage.Pick(0), stage.ListBox(0) })
            {
                stage.Board.WithKeys = list;
                foreach (string key in new[] { "UPARROW", "DOWNARROW", "PGUP", "PGDN", "HOME", "END", "ENTER" })
                {
                    Assert.That(stage.Board.Press(key), Is.True);
                }

                stage.Board.Type('a');
                stage.Click(110f, 60f);
                Assert.That(list.Chosen, Is.EqualTo(-1));
            }

            Assert.That(stage.Taken(), Is.Empty);
        }

        [TestCase(0, 0, "DOWNARROW", 0)]
        [TestCase(4, 0, "DOWNARROW", 1)]
        [TestCase(3, 3, "UPARROW", 2)]
        [TestCase(5, 3, "UPARROW", 3)]
        [TestCase(1, 0, "PGDN", 1)]
        [TestCase(6, 5, "PGUP", 2)]
        [TestCase(2, 0, "END", 7)]
        [TestCase(11, 7, "HOME", 0)]
        [TestCase(1, 6, "DOWNARROW", 2)]
        [TestCase(11, 2, "UPARROW", 6)]
        public void TheChosenRowIsScrolledIntoSight(int from, int top, string key, int then)
        {
            foreach (RowList list in new RowList[] { stage.Pick(12), stage.ListBox(12) })
            {
                (list.Chosen, list.Top) = (from, top);
                int topWhenAsked = -1;
                list.HasChosen = () => topWhenAsked = list.Top;
                stage.Board.WithKeys = list;
                stage.Board.Press(key);
                Assert.That(topWhenAsked, Is.EqualTo(then));
            }
        }

        [Test]
        public void EnterStartsOnlyInAPickList()
        {
            PickList pick = stage.Pick(3);
            stage.Board.WithKeys = pick;
            stage.Board.Press("ENTER");
            Assert.That(stage.Taken(), Is.Empty);
            pick.Chosen = 2;
            stage.Board.Press("ENTER");
            Assert.That(stage.Taken(), Is.EqualTo("list started 2"));
            ListBox box = stage.ListBox(3);
            box.Chosen = 1;
            stage.Board.WithKeys = box;
            Assert.That(stage.Board.Press("ENTER"), Is.True);
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void EscapeAndTabAreAsForAnyControl()
        {
            PickList pick = stage.Pick(3);
            ListBox box = stage.ListBox(3);
            stage.Board.WithKeys = box;
            stage.Board.Press("TAB");
            Assert.That(stage.Board.WithKeys, Is.EqualTo(pick));
            stage.Board.Press("ESCAPE");
            Assert.That(stage.Board.WithKeys, Is.Null);
        }

        [TestCase('b', 0, 2)]
        [TestCase('B', 0, 2)]
        [TestCase('b', 2, 4)]
        [TestCase('b', 4, 2)]
        [TestCase('a', 0, 5)]
        [TestCase('3', 1, 3)]
        [TestCase('z', 1, 1)]
        [TestCase('3', 3, 3)]
        [TestCase('z', -1, 0)]
        [TestCase('b', -1, 0)]
        public void ALetterChoosesTheNextRowThatBeginsWithIt(char letter, int from, int to)
        {
            ListBox list = Named();
            list.Chosen = from;
            stage.Board.WithKeys = list;
            Assert.That(stage.Board.Type(letter), Is.True);
            Assert.That(stage.Taken(), Is.EqualTo($"list chose {to}"));
        }

        [TestCase('-')]
        [TestCase(' ')]
        [TestCase('\r')]
        public void OtherCharactersDoNot(char letter)
        {
            ListBox list = Named();
            list.Rows[1] = new ListRow("- none");
            list.Chosen = 0;
            stage.Board.WithKeys = list;
            Assert.That(stage.Board.Type(letter), Is.True);
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void APickListKnowsNoLetters()
        {
            PickList list = stage.Pick(5);
            stage.Board.WithKeys = list;
            Assert.That(stage.Board.Type('c'), Is.True);
            Assert.That(list.Chosen, Is.EqualTo(-1));
        }

        [Test]
        public void ALetterScrolls()
        {
            ListBox list = stage.ListBox(12);
            list.Chosen = 0;
            stage.Board.WithKeys = list;
            stage.Board.Type('k');
            Assert.That(list.Top, Is.EqualTo(6));
            stage.Board.Type('c');
            Assert.That(list.Top, Is.EqualTo(2));
        }

        private ListBox Named()
        {
            ListBox list = stage.ListBox(0);
            list.Rows.AddRange(new[] { "Apple", "cherry", "berry", "3 plums", "Bread", "ale" }
                .Select(name => new ListRow(name)));
            return list;
        }
    }
}
