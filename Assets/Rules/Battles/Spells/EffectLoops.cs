using System.Collections.Generic;

namespace Overdue.Battles
{
    /// <summary>
    /// What is seen all the time of the effects that are on the fighters of a battle: one loop on each at most. It does
    /// not follow the effects by itself. Others say when to look.
    /// </summary>
    internal sealed class EffectLoops
    {
        private const string SCRIPT = "amb_";

        private readonly Battle battle;
        private readonly SpellScripts scripts;
        private readonly LoopedEffects kinds = new LoopedEffects();
        private readonly List<EffectLoop> loops = new List<EffectLoop>();

        // For whom it was asked since the last tick, whether anything was seen of him or not.
        private readonly HashSet<Fighter> hidden = new HashSet<Fighter>();

        // Who was in Battle.Busy with the last tick.
        private readonly HashSet<Fighter> busy = new HashSet<Fighter>();

        private bool isStopped;

        public EffectLoops(Battle battle, SpellScripts scripts)
        {
            this.battle = battle;
            this.scripts = scripts;
        }

        /// <summary>The highest effect on him is seen from now on. Without one nothing changes.</summary>
        public void Reveal(Fighter who)
        {
            string effect = isStopped ? null : kinds.Highest(who.Effects);
            if (effect == null)
            {
                return;
            }

            int at = PlaceOf(who);
            if (at >= 0)
            {
                if (loops[at].IsPlaying && loops[at].Effect == effect)
                {
                    return;
                }

                End(at);
            }

            var scene = scripts.PlayLoop(SpellScripts.FolderOf(who) + SCRIPT + effect, who.Body);
            if (scene != null)
            {
                loops.Add(new EffectLoop(who, effect, scene, kinds));
            }
        }

        /// <summary>Nothing is seen on him any more. For one without any effect it does nothing.</summary>
        public void Hide(Fighter who)
        {
            hidden.Add(who);
            int at = PlaceOf(who);
            if (at >= 0 && who.Effects.Count > 0)
            {
                End(at);
            }
        }

        public void Tick()
        {
            EndThoseRunOut();
            foreach (Fighter one in battle.ReachedBeside)
            {
                Hide(one);
            }

            battle.ReachedBeside.Clear();
            FollowBusy();
            hidden.Clear();
        }

        /// <summary>Nothing is seen on anybody any more, and nothing will be.</summary>
        public void Stop()
        {
            isStopped = true;
            for (int at = loops.Count - 1; at >= 0; at--)
            {
                End(at);
            }
        }

        private void EndThoseRunOut()
        {
            for (int at = loops.Count - 1; at >= 0; at--)
            {
                if (loops[at].HasOneRunOut())
                {
                    End(at);
                }
                else
                {
                    loops[at].Note();
                }
            }
        }

        // While something is shown on somebody, what is seen of him all the time waits.
        private void FollowBusy()
        {
            foreach (Fighter one in battle.Fighters)
            {
                bool isBusy = battle.Busy.Contains(one), wasBusy = busy.Contains(one);
                if (isBusy && !wasBusy)
                {
                    Hide(one);
                }
                else if (wasBusy && !isBusy && !hidden.Contains(one))
                {
                    Reveal(one);
                }
            }

            busy.Clear();
            busy.UnionWith(battle.Busy);
        }

        private int PlaceOf(Fighter who) => loops.FindIndex(one => one.On == who);

        private void End(int at)
        {
            loops[at].Stop();
            loops.RemoveAt(at);
        }
    }
}
