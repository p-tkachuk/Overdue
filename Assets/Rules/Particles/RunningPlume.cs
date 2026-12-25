using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Particles
{
    /// <summary>A plume of an entity while it streams, and until the last of what flies is gone.</summary>
    internal sealed class RunningPlume
    {
        private readonly Emitter emitter;

        // For how long it has streamed, in seconds.
        private double age;

        // Whether it has streamed for that long only by what the save says.
        private bool isBehind;

        public RunningPlume(Entity entity, Plume plume, ScriptRun run, Emitter emitter)
        {
            Entity = entity;
            Plume = plume;
            Run = run;
            this.emitter = emitter;
            isBehind = plume.Seconds > 0f;
            age = isBehind ? plume.Seconds : 0.0;
        }

        public Entity Entity { get; }

        public Plume Plume { get; }

        /// <summary>
        /// Whether it was stopped, or its entity has left. It stays where it is then, and goes on to its end.
        /// </summary>
        public bool IsCut { get; private set; }

        public ScriptRun Run { get; }

        /// <summary>Whether it stands still, and nothing of it is seen.</summary>
        public bool IsHidden => !IsCut && Entity.Look.IsHidden;

        /// <summary>One frame; one without time changes nothing.</summary>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        public void Pass(float seconds, float share)
        {
            if (IsHidden)
            {
                emitter.Lose();
                return;
            }

            CatchUp(share);
            if (seconds <= 0f)
            {
                return;
            }

            if (!IsCut)
            {
                emitter.Follow(share, seconds);
                Count(seconds);
            }

            Run.Pass(seconds, emitter);
        }

        /// <summary>Lets time pass at once.</summary>
        public void Hurry(float seconds, float share)
        {
            CatchUp(share);
            emitter.Stand(share);
            Run.Hurry(seconds, emitter);
            Count(seconds);
        }

        public void Cut()
        {
            IsCut = true;
            Run.Finish();
        }

        /// <summary>Says what is to be seen of it.</summary>
        public void Show(in Axes eye, ICollection<Patch> patches)
        {
            if (!IsHidden)
            {
                PlumePainter.Show(Run, emitter, eye, patches);
            }
        }

        // Does what it would have done here, had it not been in a save.
        private void CatchUp(float share)
        {
            if (isBehind && !IsCut)
            {
                isBehind = false;
                emitter.Stand(share);
                Run.Hurry(age, emitter);
            }
        }

        private void Count(float seconds)
        {
            age += seconds;
            Plume.Seconds = (float)age;
        }
    }
}
