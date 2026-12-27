using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Scenes;

namespace Overdue.Battles
{
    /// <summary>
    /// The deeds of a battle that go on. Mostly it is one, but a turn can be over while its deed is still shown. One
    /// that was called off is not here any more, and nobody is told of its end.
    /// </summary>
    internal sealed class RunningDeeds
    {
        private readonly Battle battle;
        private readonly IScenes scenes;

        // In the order in which they began.
        private readonly List<RunningDeed> all = new List<RunningDeed>();

        public RunningDeeds(Battle battle, IScenes scenes)
        {
            this.battle = battle;
            this.scenes = scenes;
        }

        /// <param name="then">Is run when it ends, unless it is called off before.</param>
        public RunningDeed Begin(Action then)
        {
            var deed = new RunningDeed(then);
            all.Add(deed);
            return deed;
        }

        public bool GoesOn(RunningDeed deed) => all.Contains(deed);

        /// <summary>The one that began last of those for which something holds; null for none.</summary>
        public RunningDeed Last(Func<RunningDeed, bool> holds) => all.LastOrDefault(holds);

        /// <summary>The moment to show numbers has come, for all that have some.</summary>
        public void NoteShownNumbers()
        {
            foreach (RunningDeed deed in all.Where(one => one.Numbers != null))
            {
                deed.HasShownNumbers = true;
            }
        }

        /// <summary>Something is shown on these now, until <see cref="Release"/>.</summary>
        public void Occupy(RunningDeed deed, IReadOnlyList<Fighter> them)
        {
            deed.Busy = them;
            battle.Busy.UnionWith(them);
        }

        public void Release(RunningDeed deed) => battle.Busy.ExceptWith(deed.Busy);

        /// <summary>It is over, and who waits for it goes on, unless it was called off or is untold.</summary>
        public void End(RunningDeed deed)
        {
            if (all.Remove(deed) && !deed.IsUntold)
            {
                deed.Then();
            }
        }

        /// <summary>Somebody else tells of its end, so that this is nobody's business any more.</summary>
        public void HandOver(RunningDeed deed) => all.Remove(deed);

        /// <summary>Nothing more comes of it, and nobody is told.</summary>
        public void CallOff(RunningDeed deed)
        {
            all.Remove(deed);
            Release(deed);
        }

        /// <summary>No scene goes on. The deeds that were shown by one are called off with it.</summary>
        public void StopScenes()
        {
            foreach (RunningDeed deed in all.Where(one => one.HasScene).ToArray())
            {
                CallOff(deed);
            }

            scenes.StopAll();
        }

        /// <summary>
        /// The battle is decided, and no scene goes on. What plays beside the game does, so that somebody who is
        /// falling still falls, but nobody is told of its end.
        /// </summary>
        public void Stop()
        {
            foreach (RunningDeed deed in all)
            {
                deed.IsUntold = true;
            }

            StopScenes();
        }

        /// <summary>Everything is called off, whatever still plays of it.</summary>
        public void Forget() => all.Clear();
    }
}
