using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>
    /// What lists look like. They stand at 100, 50, are 80 wide, and show five rows of 9. A letter goes 6 on.
    /// </summary>
    public sealed class ListLookTests
    {
        private const string LETTERS = "abcdefghijklmnopqrstuvwxyz";
        private const string CHOSEN = ": 0 96 111 255";

        private BoardStage stage;

        [SetUp]
        public void SetUp() => stage = new BoardStage();

        [Test]
        public void RowsStandUnderEachOther()
        {
            PickList pick = stage.Pick(3);
            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "102,50 a", "102,59 b", "102,68 c" }));
            stage.Board.Remove(pick);
            stage.ListBox(3);
            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "105,51 a", "105,60 b", "105,69 c" }));
        }

        [Test]
        public void OnlyWholeRowsFromTheTopOnAreShown()
        {
            stage.Pick(9).Top = 3;
            Assert.That(
                stage.Frame().Rows,
                Is.EqualTo(new[] { "102,50 d", "102,59 e", "102,68 f", "102,77 g", "102,86 h" }));
        }

        [TestCase(5, 12)]
        [TestCase(6, 10)]
        public void APickListOfOneColumnLeavesFour(int rows, int letters)
        {
            stage.Pick(rows).Rows[0].Cells[0] = LETTERS;
            Assert.That(stage.Frame().Rows[0], Is.EqualTo("102,50 " + LETTERS.Substring(0, letters)));
        }

        [TestCase(5, 11)]
        [TestCase(6, 9)]
        public void AListBoxLeavesTen(int rows, int letters)
        {
            stage.ListBox(rows).Rows[0].Cells[0] = LETTERS;
            Assert.That(stage.Frame().Rows[0], Is.EqualTo("105,51 " + LETTERS.Substring(0, letters)));
        }

        // The width is 200. How many letters each column shows, and where they begin.
        [TestCase(1, new[] { 60, 80 }, "9@102 13@162 10@242")]
        [TestCase(6, new[] { 60, 80 }, "9@102 10@162 7@226")]
        [TestCase(6, new[] { 80, 80 }, "10@102 13@166 4@246")]
        [TestCase(6, new[] { 120 }, "16@102 10@206")]
        [TestCase(1, new[] { 50, 40, 60 }, "7@102 6@152 10@192 8@252")]
        [TestCase(6, new[] { 50, 40, 60 }, "7@102 6@152 7@192 5@236")]
        public void ColumnsStandBesideEachOther(int rows, int[] columns, string expected)
        {
            PickList list = stage.Pick(rows);
            (list.Width, list.Columns) = (200, columns);
            list.Rows[0] = new ListRow(Enumerable.Range(0, columns.Length + 1)
                .Select(at => new string((char)('A' + at), 50)).ToArray());
            Painted painted = stage.Frame();
            string found = string.Join(" ", Enumerable.Range(0, columns.Length + 1).Select(at =>
            {
                float[] lefts = painted.Cutouts.Where(one => one.Picture != null && one.First.Place.Y == 50f
                    && one.PartFrom == new Vector2((1 + at) * 16, 64)).Select(one => one.First.Place.X).ToArray();
                return $"{lefts.Length}@{lefts.DefaultIfEmpty().Min()}";
            }));
            Assert.That(found, Is.EqualTo(expected));
        }

        [Test]
        public void CellsCanBeMissingOrTooMany()
        {
            PickList list = stage.Pick(0);
            list.Columns = new[] { 20, 20 };
            list.Rows.Add(new ListRow("a", null, "c", "d"));
            list.Rows.Add(new ListRow(string.Empty, "b"));
            list.Rows.Add(new ListRow());
            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "102,50 ac", "122,59 b" }));
        }

        [Test]
        public void APickListFillsTheChosenRowWhilePointedAtOrWithKeys()
        {
            PickList list = stage.Pick(3);
            list.Chosen = 1;
            Assert.That(stage.Frame().Boxes, Is.Empty);
            stage.Board.WithKeys = list;
            Assert.That(stage.Frame().Boxes, Is.EqualTo(new[] { "100 59 180 68" + CHOSEN }));
            Assert.That(stage.Paint().Order, Is.EqualTo("box text"));
            stage.Board.WithKeys = null;
            list.NeverHasKeys = true;
            Assert.That(stage.Point(110f, 70f).Boxes, Is.EqualTo(new[] { "100 68 180 77" + CHOSEN }));
        }

        [Test]
        public void AListBoxAlwaysFillsTheChosenRowAndThePointedOne()
        {
            ListBox list = stage.ListBox(4);
            list.Chosen = 1;
            list.ChosenColor = new Vector4(0f, 88f, 95f, 255f) / 255f;
            Assert.That(stage.Frame().Boxes, Is.EqualTo(new[] { "100 59 180 68: 0 88 95 255" }));
            Assert.That(
                stage.Point(110f, 70f).Boxes,
                Is.EqualTo(new[] { "100 59 180 68: 0 88 95 255", "100 68 180 77: 0 112 127 255" }));
            Assert.That(stage.Point(110f, 60f).Boxes, Has.Length.EqualTo(1));
            list.Rows[2].IsDim = true;
            Assert.That(stage.Point(110f, 70f).Boxes, Has.Length.EqualTo(1));
            Assert.That(stage.Point(110f, 90f).Boxes, Has.Length.EqualTo(1), "below the last row");
        }

        [Test]
        public void FillsEndAtTheBarAndGoWithTheRows()
        {
            ListBox list = stage.ListBox(9);
            (list.Chosen, list.Top) = (4, 3);
            stage.Board.Bars = BoardStage.Look();
            Assert.That(
                stage.Point(110f, 70f).Boxes,
                Is.EqualTo(new[] { "100 59 164 68" + CHOSEN, "100 68 164 77: 0 112 127 255" }));
            list.Chosen = 1;
            Assert.That(stage.Point(200f, 200f).Boxes, Is.Empty);
            list.Chosen = 8;
            Assert.That(stage.Frame().Boxes, Is.Empty);
        }

        [Test]
        public void TextsShowWhatTheirRowsAre()
        {
            PickList list = stage.Pick(4);
            list.Chosen = 1;
            list.Rows[2].IsDim = true;
            Assert.That(Colors(), Is.EqualTo(
                "255 255 255 255, 255 216.8 102 255, 255 255 255 76.5, 255 255 255 255"));
            list.TextColor = new Vector4(0f, 240f, 255f, 255f) / 255f;
            Assert.That(Colors(), Is.EqualTo("0 240 255 255, 255 255 255 255, 0 240 255 76.5, 0 240 255 255"));
            list.Rows[1].IsDim = true;
            Assert.That(Colors(), Does.Contain("255 255 255 76.5"));
            (list.IsDim, list.TextColor) = (true, null);
            Assert.That(Colors(), Is.EqualTo(
                "255 255 255 76.5, 255 216.8 102 76.5, 255 255 255 76.5, 255 255 255 76.5"));
        }

        [Test]
        public void AListBoxWithAFrameHasATitle()
        {
            ListBox list = stage.ListBox(1);
            list.Title = "Things to choose from";
            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "105,51 a" }));
            list.Frame = "game/frame.tga";
            Painted painted = stage.Frame();

            // 76 are left for it, and blanks go 8.
            Assert.That(painted.Rows, Is.EqualTo(new[] { "102,39 Thingstoch", "105,51 a" }));
            Assert.That(painted.Order, Is.EqualTo("text frame.tga text"));
            Assert.That(painted.Things, Has.Member("frame.tga 84 34 100 50").And.Member("frame.tga 180 95 196 111"));
        }

        [Test]
        public void ATitleIsBrightWithTheList()
        {
            ListBox list = stage.ListBox(1);
            (list.Title, list.Frame) = ("T", "game/frame.tga");
            list.TextColor = new Vector4(0f, 1f, 1f, 1f);
            Assert.That(Painted.ColorOf(stage.Frame().Letter('T').First), Is.EqualTo("255 255 255 255"));
            Assert.That(Painted.ColorOf(stage.Point(110f, 90f).Letter('T').First), Is.EqualTo("255 216.8 102 255"));
            stage.Board.WithKeys = list;
            Assert.That(Painted.ColorOf(stage.Point(0f, 0f).Letter('T').First), Is.EqualTo("255 216.8 102 255"));
        }

        [Test]
        public void AnUnseenListPaintsNothing()
        {
            PickList list = stage.Pick(9);
            list.IsUnseen = true;
            Assert.That(stage.Point(110f, 60f).Cutouts, Is.Empty);
            Assert.That(list.Chosen, Is.EqualTo(1));
        }

        [TestCase(-1, 0)]
        [TestCase(20, 0)]
        [TestCase(2, 20)]
        [TestCase(2, -3)]
        public void NumbersWithoutARowBreakNothing(int chosen, int top)
        {
            PickList pick = stage.Pick(9);
            ListBox box = stage.ListBox(9);
            (pick.Chosen, pick.Top, box.Chosen, box.Top) = (chosen, top, chosen, top);
            stage.Board.WithKeys = pick;
            Assert.DoesNotThrow(() => stage.Click(110f, 60f));
            Assert.DoesNotThrow(() => stage.Click(170f, 70f));
        }

        [Test]
        public void RowsThatACallTakesAwayAreNotPainted()
        {
            ListBox list = stage.ListBox(4);
            list.HasChosen = () =>
            {
                list.Rows.RemoveRange(1, 3);
                list.Chosen = -1;
            };
            Assert.DoesNotThrow(() => stage.Click(110f, 80f));
            Assert.That(stage.Paint().Rows, Is.EqualTo(new[] { "105,51 a" }));
        }

        private string Colors() => string.Join(", ", stage.Frame().Cutouts.Where(one => one.Picture != null)
            .Select(one => Painted.ColorOf(one.First)));
    }
}
