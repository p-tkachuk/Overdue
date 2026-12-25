using System;
using System.Linq;
using Overdue.Chance;

namespace Overdue.Particles
{
    /// <summary>A script as it runs on something in the level.</summary>
    internal sealed class ScriptRun
    {
        private const double SECOND = 1000.0;

        // How long the frames are when time passes at once: a script begins anew only at the end of one.
        private const long HURRIED_FRAME = 16;

        // A script that has begun anew so often will go on with it, and one moment is like another.
        private const int ENOUGH_ROUNDS = 2_000;

        // Longer than any game: in seconds.
        private const double LONGEST = 1_000_000_000.0;

        private readonly Script script;
        private readonly GeneratorRun[] generators;

        // The part of a millisecond that has not counted yet.
        private double rest;

        public ScriptRun(Script script, Paints paints, Launcher launcher, Dice dice)
        {
            this.script = script;
            generators = script.Generators.Select(generator => new GeneratorRun(
                generator, paints.Of(generator.Picture, generator.Blend, generator.Depth, false), launcher,
                dice)).ToArray();
        }

        public int Count => generators.Length;

        /// <summary>Whether nothing comes any more, and nothing of it flies.</summary>
        public bool HasEnded { get; private set; }

        private bool HasFinished
        {
            get
            {
                foreach (GeneratorRun generator in generators)
                {
                    if (!generator.HasFinished)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public GeneratorRun this[int index] => generators[index];

        /// <summary>Lets nothing more come out.</summary>
        public void Finish()
        {
            foreach (GeneratorRun generator in generators)
            {
                generator.Finish();
            }
        }

        /// <summary>One frame, as the emitter has moved in it.</summary>
        public void Pass(float seconds, Emitter emitter)
        {
            if (HasEnded)
            {
                return;
            }

            double length = seconds * SECOND;
            rest += length;
            var full = (int)rest;
            rest -= full;
            Step(full, new EmitterMove(emitter, length, rest));
            HasEnded = !IsSeen() && HasFinished;
        }

        /// <summary>Lets any time pass at once, while the emitter stands still.</summary>
        public void Hurry(double seconds, Emitter emitter)
        {
            rest += Math.Min(seconds, LONGEST) * SECOND;
            var full = (long)rest;
            rest -= full;
            var move = new EmitterMove(emitter, 0.0, 0.0);

            // What comes out before that is over at the end.
            long unseen = Math.Max(0L, full - script.LongestLife);
            for (int round = 0; unseen > 0 && round < ENOUGH_ROUNDS; round++)
            {
                long step = NextStep(unseen, unseen);
                Skip(step, move);
                BeginAnewIfAsked();
                unseen -= step;
            }

            LetAge(unseen);
            long most = script.FlickersAndEnds ? HURRIED_FRAME : long.MaxValue;
            for (long left = Math.Min(full, script.LongestLife); left > 0 && !HasEnded;)
            {
                long step = NextStep(left, most);
                Step((int)step, move);
                HasEnded = HasFinished && !WouldBeSeen();
                left -= step;
            }

            // None of them has begun in a frame.
            LetAge(0);
        }

        // For how long it can go on at once: until a generator may ask at the end of a frame to begin anew.
        private long NextStep(long left, long most)
        {
            long step = Math.Min(left, most);
            foreach (GeneratorRun generator in generators)
            {
                long time = generator.TimeToAsk;
                if (time < step)
                {
                    step = Math.Min(step, Math.Max(1, (time + HURRIED_FRAME - 1) / HURRIED_FRAME) * HURRIED_FRAME);
                }
            }

            return step;
        }

        private void Step(int milliseconds, in EmitterMove move)
        {
            foreach (GeneratorRun generator in generators)
            {
                generator.Pass(milliseconds, move);
            }

            BeginAnewIfAsked();
        }

        // Lets time pass for what flies already.
        private void LetAge(long milliseconds)
        {
            foreach (GeneratorRun generator in generators)
            {
                generator.Swarm.Pass(milliseconds);
            }
        }

        private void Skip(long milliseconds, in EmitterMove move)
        {
            foreach (GeneratorRun generator in generators)
            {
                generator.Skip(milliseconds, move);
            }
        }

        private void BeginAnewIfAsked()
        {
            bool isAsked = false;
            foreach (GeneratorRun generator in generators)
            {
                isAsked |= generator.AsksToBegin;
            }

            if (!isAsked)
            {
                return;
            }

            foreach (GeneratorRun generator in generators)
            {
                generator.Begin();
            }
        }

        // Whether anything would be seen in a frame. It throws for that, but hides nothing.
        private bool WouldBeSeen()
        {
            foreach (GeneratorRun generator in generators)
            {
                if (generator.WouldBeSeen())
                {
                    return true;
                }
            }

            return false;
        }

        // Throws for all that flicker. Whether anything can be seen then.
        private bool IsSeen()
        {
            bool isSeen = false;
            foreach (GeneratorRun generator in generators)
            {
                isSeen |= generator.Flicker();
            }

            return isSeen;
        }
    }
}
