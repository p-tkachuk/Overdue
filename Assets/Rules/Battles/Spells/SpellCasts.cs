using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Scenes;

namespace Overdue.Battles
{
    /// <summary>
    /// The spells of a battle that are being shown. Mostly it is one, but a turn can be ended from outside while its
    /// spell goes on.
    /// </summary>
    internal sealed class SpellCasts
    {
        private readonly Battle battle;
        private readonly IScenes scenes;

        // In the order in which they began.
        private readonly List<SpellCast> all = new List<SpellCast>();

        public SpellCasts(Battle battle, IScenes scenes)
        {
            this.battle = battle;
            this.scenes = scenes;
        }

        /// <summary>The one that began last; null for none.</summary>
        public SpellCast Last => all.Count == 0 ? null : all[all.Count - 1];

        /// <summary>Its two are busy from now on, and its numbers wait for their moment.</summary>
        public void Begin(SpellCast cast)
        {
            all.Add(cast);
            battle.Busy.Add(cast.By);
            battle.Busy.Add(cast.Aimed.Who);
            foreach (Rising number in cast.Numbers)
            {
                battle.ToRise.Add(number);
            }
        }

        public bool GoesOn(SpellCast cast) => all.Contains(cast);

        /// <summary>It was shown to its end.</summary>
        public void End(SpellCast cast)
        {
            all.Remove(cast);
            battle.Busy.Remove(cast.By);
            battle.Busy.Remove(cast.Aimed.Who);
        }

        /// <summary>No scene goes on, and with it each spell is over whose main script was one.</summary>
        public void StopScenes()
        {
            scenes.StopAll();
            CallOff(one => !one.IsMainOver);
        }

        /// <summary>Calls off those whose main script somebody else has stopped.</summary>
        public void NoteStopped() => CallOff(one => one.IsStopped);

        /// <summary>Nothing more comes of any, whatever still plays.</summary>
        public void Forget() => all.Clear();

        // What has not been shown of it never is, and nobody is told of its end.
        private void CallOff(Func<SpellCast, bool> isMeant)
        {
            foreach (SpellCast cast in all.Where(isMeant).ToArray())
            {
                End(cast);
                foreach (Rising number in cast.Numbers)
                {
                    battle.ToRise.Remove(number);
                }
            }
        }
    }
}
