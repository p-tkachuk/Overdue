using System;
using System.Diagnostics;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>
    /// What reading and frames cost. The spec has less than is allowed here, as the computer can be busy.
    /// </summary>
    public sealed class DialogCostTests
    {
        private const int TRIES = 8;
        private const int FRAMES = 1000;
        private const double MOST_FOR_A_FILE = 250.0;
        private const double MOST_FOR_A_FRAME = 0.5;

        private DialogStage stage;

        [SetUp]
        public void SetUp() => stage = new DialogStage();

        [Test]
        public void ALargeFileIsReadQuickly()
        {
            for (int number = 1; number <= 900; number++)
            {
                string next = $"3:{number}";
                stage.Level
                    .Window(
                        $"2:{number}", Record.Title("Somebody"), Record.Body(new string('x', 200)),
                        Record.Choice("Yes", next, new Sum("asked", "==", number)), Record.Choice("No", next),
                        Record.Style("wood"), Record.Font("large"), Record.Place(null, null, 400, null))
                    .Switch(
                        $"3:{number}", Command.Set("asked", new Sum("asked", "+", 1)),
                        Command.If(new Sum("asked", ">", 3), Command.Line("wave bob 3"), Command.Goto(next)),
                        Command.Line("walk ann \"the far corner\""), Command.Goto("0:0"));
            }

            Assert.That(stage.Level.Bytes(), Has.Length.InRange(400_000, 800_000));
            stage.Enter();

            Assert.That(Best(1, () => stage.Run.Enter(DialogStage.LEVEL)), Is.LessThan(MOST_FOR_A_FILE));
        }

        [Test]
        public void AFrameWithoutWindowsLeavesNothingBehind()
        {
            stage.Enter();
            stage.Frame();
            stage.Run.Frame();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int frame = 0; frame < FRAMES; frame++)
            {
                stage.Run.Frame();
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(FRAMES));
        }

        [Test]
        public void AFrameWithAWindowIsQuick()
        {
            stage.Level
                .Window(
                    "1:1", Record.Title("Somebody"), Record.Body("%s has %d of them.", null, "who$", "many"),
                    Record.Choice("Yes", "1:2", new Sum(new Sum("many", ">", 3), "&&", new Sum("done", "==", 0))),
                    Record.Choice("No", "1:2"), Record.Picture("faces/$many$", new object[] { 10, 10, 64, 64 }),
                    Record.Always("1:2"))
                .Switch(
                    "1:2", Command.If(new Sum("func_maptime", ">", 100000), Command.Close("1:1")),
                    Command.Set("many", new Sum("many", "+", 1)));
            stage.Enter().Do("1:1");
            stage.Frame();

            double took = Best(FRAMES, () =>
            {
                stage.Run.Frame();
                stage.Run.Pages();
            });

            Assert.That(took, Is.LessThan(MOST_FOR_A_FRAME));
        }

        // The milliseconds of one, in the best of some tries.
        private static double Best(int times, Action action)
        {
            double best = double.MaxValue;
            for (int attempt = 0; attempt < TRIES; attempt++)
            {
                var watch = Stopwatch.StartNew();
                for (int time = 0; time < times; time++)
                {
                    action();
                }

                best = Math.Min(best, watch.Elapsed.TotalMilliseconds / times);
            }

            Console.WriteLine($"{best:0.0000} ms");
            return best;
        }
    }
}
