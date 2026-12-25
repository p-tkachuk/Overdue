using System.Collections.Generic;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Showing;

namespace Overdue.Particles
{
    /// <summary>All plumes of a level.</summary>
    internal sealed class Plumes
    {
        private readonly Scripts scripts;
        private readonly Paints paints;
        private readonly IKept<IModel> models;
        private readonly IModels names;
        private readonly Dice dice;
        private readonly Launcher launcher;
        private readonly List<RunningPlume> running = new List<RunningPlume>();

        public Plumes(Scripts scripts, Paints paints, IKept<IModel> models, IModels names, Dice dice)
        {
            this.scripts = scripts;
            this.paints = paints;
            this.models = models;
            this.names = names;
            this.dice = dice;
            launcher = new Launcher(dice);
        }

        /// <summary>
        /// Lets run what the map writes about an entity; for one that has been in a level before, what it had there.
        /// </summary>
        public void TakeUp(Entity entity)
        {
            entity.Plumes ??= PlumeWords.Read(entity);
            for (int index = 0; index < entity.Plumes.Count; index++)
            {
                Run(entity, entity.Plumes[index]);
            }
        }

        public void Start(Entity entity, Plume plume)
        {
            entity.Plumes.Add(plume);
            Run(entity, plume);
        }

        /// <summary>Ends those of an entity that have a number, or with 0 all.</summary>
        public void Stop(Entity entity, int number)
        {
            foreach (RunningPlume plume in running)
            {
                if (IsMeant(plume, entity, number))
                {
                    plume.Cut();
                }
            }

            // There are some whose scripts are broken, and which do not run.
            for (int index = entity.Plumes.Count - 1; index >= 0; index--)
            {
                if (number == 0 || entity.Plumes[index].Number == number)
                {
                    entity.Plumes.RemoveAt(index);
                }
            }
        }

        /// <summary>Lets time pass at once for those of an entity that have a number, or with 0 for all.</summary>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        public void Hurry(Entity entity, int number, float seconds, float share)
        {
            foreach (RunningPlume plume in running)
            {
                if (IsMeant(plume, entity, number))
                {
                    plume.Hurry(seconds, share);
                }
            }
        }

        /// <summary>One frame.</summary>
        public void Pass(Level level, float seconds, float share)
        {
            int kept = 0;
            for (int index = 0; index < running.Count; index++)
            {
                RunningPlume plume = running[index];
                if (!plume.IsCut && level.Find(plume.Entity.Number) != plume.Entity)
                {
                    plume.Cut();
                }

                plume.Pass(seconds, share);
                if (!plume.Run.HasEnded)
                {
                    running[kept] = plume;
                    kept++;
                }
                else if (!plume.IsCut)
                {
                    plume.Entity.Plumes.Remove(plume.Plume);
                }
            }

            running.RemoveRange(kept, running.Count - kept);
        }

        public void Show(in Axes eye, ICollection<Patch> patches)
        {
            foreach (RunningPlume plume in running)
            {
                plume.Show(eye, patches);
            }
        }

        public void Clear() => running.Clear();

        private static bool IsMeant(RunningPlume plume, Entity entity, int number) =>
            plume.Entity == entity && !plume.IsCut && (number == 0 || plume.Plume.Number == number);

        private void Run(Entity entity, Plume plume)
        {
            Script script = scripts.Get(plume.Script);
            if (script != null)
            {
                var emitter = new Emitter(entity, new SpotFinder(models, names, entity, plume.Spot));
                running.Add(new RunningPlume(entity, plume, new ScriptRun(script, paints, launcher, dice), emitter));
            }
        }
    }
}
