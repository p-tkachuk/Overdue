using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What a page costs. The spec has less than is allowed here, as the computer can be busy.</summary>
    public sealed class PanelCostTests
    {
        private const int TRIES = 8;
        private const int FRAMES = 200;
        private const double MOST_FOR_A_FRAME = 1.0;
        private const long MOST_LEFT_FOR_A_FRAME = 4096;

        [Test]
        public void APageOfBarsIsPaintedQuicklyAndLeavesLittle()
        {
            var stage = new PanelStage();
            FigureBar[] bars = Enumerable.Range(0, 16).Select(at => new FigureBar
            {
                Title = "Bouge", Value = 5f * at, Most = 100f, Before = 40f, Mark = 60f, Colors = (BarColors)(at % 3),
                Figures = at < 12 ? BarFigures.Both : BarFigures.Inside, HasLines = at % 2 == 0,
            }).ToArray();
            PanelColumn[] columns = Enumerable.Range(0, 3).Select(at => new PanelColumn
            {
                From = new Vector2(200f * at, 50f), Size = new Vector2(150f, 300f), Name = "Some\nwhat", Picture = at,
                IsChosen = at == 1,
            }).ToArray();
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
                    foreach (PanelColumn column in columns)
                    {
                        stage.Panels.Column(to, column, true);
                        stage.Panels.ColumnName(to, column);
                    }

                    for (int at = 0; at < bars.Length; at++)
                    {
                        stage.Panels.Bar(to, new Vector2(100f, 20f * at), bars[at]);
                    }

                    stage.Panels.HelpLine(to, "_anox6", "What this is good for", Vector4.One);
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
