using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What a frame costs. The spec has less than is allowed here, as the computer can be busy.</summary>
    public sealed class WindowCostTests
    {
        private const int TRIES = 8;
        private const int FRAMES = 100;
        private const double MOST_FOR_A_FRAME = 4.0;

        [Test]
        public void ManyLongWindowsArePaintedQuickly()
        {
            var stage = new WindowStage();
            string text = string.Join(" ", Enumerable.Repeat("window", 40));
            for (int number = 1; number <= 3; number++)
            {
                stage.Add(number, text, text, text).Style = WindowStage.FRAME;
            }

            var to = new List<Cutout>();
            double best = double.MaxValue;
            for (int attempt = 0; attempt < TRIES; attempt++)
            {
                var watch = Stopwatch.StartNew();
                for (int frame = 0; frame < FRAMES; frame++)
                {
                    to.Clear();
                    stage.Windows.Frame();
                    stage.Windows.Paint(to);
                }

                best = Math.Min(best, watch.Elapsed.TotalMilliseconds / FRAMES);
            }

            Assert.That(to, Has.Count.GreaterThan(2000));
            Assert.That(best, Is.LessThan(MOST_FOR_A_FRAME));
        }
    }
}
