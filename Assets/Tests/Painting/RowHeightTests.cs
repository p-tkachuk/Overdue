using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>A list box whose rows are not as high as its font, which is 9 high here.</summary>
    public sealed class RowHeightTests
    {
        [Test]
        public void RowsOfAHeightOfTheirOwn()
        {
            var stage = new BoardStage();
            ListBox list = stage.ListBox(12);
            (list.Height, list.RowHeight) = (45, 6);

            string[] rows = stage.Frame().Rows;
            Assert.That(rows, Has.Length.EqualTo(7), "whole rows only");
            Assert.That((rows[0], rows[1]), Is.EqualTo(("105,50 a", "105,56 b")), "the text goes up by half of what lacks");
            stage.Point(110f, 63f);
            Assert.That(list.PointedAt, Is.EqualTo(2));

            list.RowHeight = 12;
            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "105,52 a", "105,64 b", "105,76 c" }));
        }
    }
}
