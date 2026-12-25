using System;
using Overdue.Chance;
using Overdue.Showing;

namespace Overdue.Particles
{
    /// <summary>A generator as it runs on something in the level: its time, and all that flies of it.</summary>
    internal sealed class GeneratorRun
    {
        // A sum that lacks no more than this is whole: many small steps do not add up to it exactly.
        private const double NEARLY = 0.000001;

        private readonly Launcher launcher;
        private readonly Dice dice;

        // In the cycle, in milliseconds. Before the end of a frame it is always less than the cycle.
        private int time;

        // The first of the bursts that has not come yet in this cycle.
        private int nextBurst;

        // The part of a particle that has flowed out already.
        private double sum;

        // Whether the next frame has the very beginning of a cycle in it.
        private bool isBeginning;
        private int newBeginning;

        /// <param name="paint">What its particles are drawn with; null when they are not seen.</param>
        public GeneratorRun(Generator generator, PatchPaint paint, Launcher launcher, Dice dice)
        {
            Generator = generator;
            Paint = paint;
            this.launcher = launcher;
            this.dice = dice;
            Swarm = new Swarm(generator.Life);
            Begin();
        }

        public Generator Generator { get; }

        public PatchPaint Paint { get; }

        public Swarm Swarm { get; }

        /// <summary>Whether nothing comes out of it any more.</summary>
        public bool HasFinished { get; private set; }

        /// <summary>Whether it asks for the script to begin anew. For the end of a frame.</summary>
        public bool AsksToBegin => Generator.BeginsAnew && !HasFinished && time >= newBeginning;

        /// <summary>In how many milliseconds it may ask for that at the soonest.</summary>
        public long TimeToAsk => Generator.BeginsAnew && !HasFinished && newBeginning < Generator.Cycle
            ? Math.Max(0, newBeginning - time) : long.MaxValue;

        /// <summary>Begins from the beginning with the next frame. What flies goes on.</summary>
        public void Begin()
        {
            time = 0;
            nextBurst = 0;
            isBeginning = true;
            HasFinished = false;
            if (Generator.BeginsAnew)
            {
                int soonest = Generator.SoonestNewBeginning;
                newBeginning = soonest + dice.Below(Math.Max(1, Generator.LatestNewBeginning - soonest + 1));
            }
        }

        public void Finish() => HasFinished = true;

        /// <summary>Lets time pass.</summary>
        public void Pass(int milliseconds, in EmitterMove move)
        {
            Swarm.Pass(milliseconds);
            if (HasFinished || milliseconds == 0)
            {
                return;
            }

            if (isBeginning)
            {
                isBeginning = false;
                LetBurst(milliseconds, move);
            }

            double times = Generator.FlowTimes(move);
            int left = milliseconds;
            while (left > 0 && !HasFinished)
            {
                Rows bursts = Generator.Bursts;
                int next = nextBurst < bursts.Count
                    ? Math.Min(bursts.TimeOf(nextBurst), Generator.Cycle) : Generator.Cycle;
                int stretch = Math.Min(next - time, left);
                left -= stretch;
                LetFlow(stretch, left, times, move);
                time += stretch;
                LetBurst(left, move);
                if (time == Generator.Cycle)
                {
                    EndCycle(left, move);
                }
            }
        }

        /// <summary>Lets time pass of which nothing will be seen, as what comes out in it is over by then.</summary>
        public void Skip(long milliseconds, in EmitterMove move)
        {
            Swarm.Pass(milliseconds);
            if (HasFinished || milliseconds == 0)
            {
                return;
            }

            long end = time + milliseconds;
            HasFinished = Generator.RunsOnce && end >= Generator.Cycle;
            int after = HasFinished ? Generator.Cycle : (int)(end % Generator.Cycle);
            long cycles = HasFinished ? 0 : end / Generator.Cycle;
            double flowed = cycles * Generator.Flow.Between(0, Generator.Cycle) + Generator.Flow.Between(time, after);
            sum += flowed * Generator.FlowTimes(move);
            sum -= Math.Floor(sum);
            time = after;
            nextBurst = Generator.Bursts.After(after);
            isBeginning = false;
        }

        /// <summary>Hides some of the particles in this frame, if they flicker.</summary>
        /// <returns>Whether any is left to be seen.</returns>
        public bool Flicker()
        {
            if (!Generator.Flickers)
            {
                return Swarm.Count > 0;
            }

            bool isAllHidden = Generator.FlickersTogether && dice.Happens(Generator.HiddenPercent);
            bool isAnySeen = false;
            for (int index = 0; index < Swarm.Count; index++)
            {
                bool isHidden = Generator.FlickersTogether ? isAllHidden : dice.Happens(Generator.HiddenPercent);
                Swarm[index].IsHidden = isHidden;
                isAnySeen |= !isHidden;
            }

            return isAnySeen;
        }

        /// <summary>
        /// Whether any of its particles would be seen in a frame. It throws for that, but hides none.
        /// </summary>
        public bool WouldBeSeen()
        {
            if (!Generator.Flickers || Generator.FlickersTogether)
            {
                return Swarm.Count > 0 && !(Generator.Flickers && dice.Happens(Generator.HiddenPercent));
            }

            for (int index = 0; index < Swarm.Count; index++)
            {
                if (!dice.Happens(Generator.HiddenPercent))
                {
                    return true;
                }
            }

            return false;
        }

        private void EndCycle(int left, in EmitterMove move)
        {
            if (Generator.RunsOnce)
            {
                HasFinished = true;
                return;
            }

            time = 0;
            nextBurst = 0;
            LetBurst(left, move);
        }

        // Lets out what flows in some milliseconds of the cycle from now on. After them some of the frame are left.
        private void LetFlow(int milliseconds, int left, double times, in EmitterMove move)
        {
            double flowed = Generator.Flow.Between(time, time + milliseconds) * times;
            if (sum + flowed < 1.0 - NEARLY)
            {
                sum += flowed;
                return;
            }

            Flow.Walk walk = Generator.Flow.WalkFrom(time);
            for (int passed = 1; passed <= milliseconds; passed++)
            {
                sum += walk.Next() * times;
                if (sum >= 1.0 - NEARLY)
                {
                    double due = Math.Floor(sum + NEARLY);
                    sum -= due;
                    LetOut(due, time + passed, left + milliseconds - passed, move);
                }
            }
        }

        // Lets out all bursts that are due and have not come yet.
        private void LetBurst(int age, in EmitterMove move)
        {
            Rows bursts = Generator.Bursts;
            for (; nextBurst < bursts.Count && bursts.TimeOf(nextBurst) <= time; nextBurst++)
            {
                LetOut(bursts.ValueOf(nextBurst).X, time, age, move);
            }
        }

        private void LetOut(double count, int now, int age, in EmitterMove move)
        {
            // Without haste one is over that is as old as it gets.
            if (age >= Generator.Life && Generator.Haste >= 0f)
            {
                return;
            }

            var most = (int)Math.Min(count, Swarm.MOST);
            for (int index = 0; index < most && !Swarm.IsFull; index++)
            {
                Swarm.Add(launcher.Launch(Generator, now, age, move), age);
            }
        }
    }
}
