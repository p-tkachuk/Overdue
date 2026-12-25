using System;
using System.Diagnostics;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>That a level full of people costs next to nothing.</summary>
    public sealed class AnimationCostTests
    {
        private const int PEOPLE = 300;
        private const int FRAMES = 300;

        // Five times what the spec allows: other programs take their time too.
        private const double MOST_MILLISECONDS = 1;

        [Test]
        public void AFullLevelIsQuickAndLeavesNothingBehind()
        {
            var stage = new MadeUpStage { Rate = 100 };
            for (int index = 0; index < PEOPLE; index++)
            {
                Entity one = index % 3 == 0 ? stage.Clerk("default_anim", "talk_a") : stage.Clerk();
                if (index % 3 == 1)
                {
                    stage.Move(one, new Vector3(50f, 0f, 0f));
                }

                stage.Add(MadeUpStage.Kind(Nature.Thing), MadeUpStage.CLERK);
            }

            stage.Pass(1f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            double best = double.MaxValue;
            for (int frame = 0; frame < FRAMES; frame++)
            {
                long start = Stopwatch.GetTimestamp();
                stage.Frame(0.01f);
                best = Math.Min(best, (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency);
            }

            long left = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(best, Is.LessThan(MOST_MILLISECONDS));
            Assert.That(left / FRAMES, Is.LessThan(200), "bytes in a frame");
        }
    }
}
