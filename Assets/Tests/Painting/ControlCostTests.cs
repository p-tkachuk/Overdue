using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What a frame costs. The spec has less than is allowed here, as the computer can be busy.</summary>
    public sealed class ControlCostTests
    {
        private const int TRIES = 8;
        private const int FRAMES = 200;
        private const double MOST_FOR_A_FRAME = 1.0;
        private const long MOST_LEFT_FOR_A_FRAME = 4096;

        [Test]
        public void ManyControlsArePaintedQuicklyAndLeaveNothing()
        {
            var stage = new BoardStage();
            for (int number = 0; number < 58; number++)
            {
                PushButton button = stage.Button("a", number % 10 * 60, number / 10 * 40, 50, 30);
                button.Text = "Go on";
                button.Picture = number % 2 == 0 ? "game/up.tga" : null;
                button.BrightPicture = "game/nowhere.tga";
            }

            stage.Board.Add(new ProgressBar(0, 400) { Percent = 40 });
            stage.Box(0).HasFrame = true;
            var box = new TextBox(300, 300) { Width = 300, Height = 150 };
            stage.Board.Add(box);
            stage.Board.Write(box, string.Join("\n", Enumerable.Repeat("some words in a line", 200)));
            var list = new PickList(20, 200)
            {
                Width = 250, Height = 270, Font = BoardStage.FONT, Columns = new[] { 90, 80 },
            };
            list.Rows.AddRange(Enumerable.Range(0, 500).Select(row => new ListRow($"row {row}", "second", "third")));
            stage.Board.Add(list);
            stage.Board.Add(new EditField(300, 460) { Text = "typed", Font = BoardStage.FONT });
            stage.Pointer.Place = new System.Numerics.Vector2(20f, 20f);

            var to = new List<Cutout>(4096);
            double best = double.MaxValue;
            long left = long.MaxValue;
            for (int attempt = 0; attempt < TRIES; attempt++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                var watch = Stopwatch.StartNew();
                for (int frame = 0; frame < FRAMES; frame++)
                {
                    to.Clear();
                    stage.Board.Frame(true);
                    stage.Board.Paint(to);
                }

                best = Math.Min(best, watch.Elapsed.TotalMilliseconds / FRAMES);
                left = Math.Min(left, (GC.GetAllocatedBytesForCurrentThread() - before) / FRAMES);
            }

            Assert.That(to, Has.Count.GreaterThan(500));
            Console.WriteLine($"{best} ms, {left} bytes");
            Assert.That(best, Is.LessThan(MOST_FOR_A_FRAME));
            Assert.That(left, Is.LessThan(MOST_LEFT_FOR_A_FRAME));
        }
    }
}
