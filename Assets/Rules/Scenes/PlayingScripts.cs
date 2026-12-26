using System.Collections.Generic;
using System.Linq;
using Overdue.Holding;
using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>
    /// All scripts that play, in the order in which they began. What follows from that is kept right here: what scenes
    /// hold of the player's things, and the names in the level's record.
    /// </summary>
    internal sealed class PlayingScripts
    {
        private readonly List<ScriptRun> all = new List<ScriptRun>();
        private readonly Level level;
        private readonly SceneHold hold;

        public PlayingScripts(Level level, SceneHold hold)
        {
            this.level = level;
            this.hold = hold;
        }

        /// <summary>Whether a scene is on its way back to the player's view.</summary>
        public bool HasGlides => all.Exists(run => run.IsGliding);

        public bool CanSkip => all.Exists(run => run.CanBeSkipped);

        /// <summary>The scene that is shown; null for none.</summary>
        public ScriptRun Shown => all.FindLast(run => run.IsShown);

        /// <summary>Those that play now, for who goes through them while some begin and end.</summary>
        public IReadOnlyList<ScriptRun> Now() => all.ToArray();

        /// <summary>
        /// Whether a script of this name can begin: when none of it plays, or each one between two bodies.
        /// </summary>
        public bool CanBegin(string name) => all.TrueForAll(run => !run.IsNamed(name) || run.IsBetweenTwo);

        /// <summary>Whether a script has somebody, however it got him.</summary>
        public bool Has(Entity entity) => all.Exists(run => run.Cast.Has(entity));

        /// <summary>Whether a script has somebody so that no other can have him.</summary>
        /// <param name="but">One that is not asked; null to ask all.</param>
        public bool HasForItself(Entity entity, ScriptRun but = null) =>
            all.Exists(run => run != but && run.Cast.FindForItself(entity) != null);

        public void Add(ScriptRun run)
        {
            all.Add(run);
            Update();
        }

        public void Replace(ScriptRun run, ScriptRun next)
        {
            all[all.IndexOf(run)] = next;
            Update();
        }

        public void Remove(ScriptRun run)
        {
            all.Remove(run);
            Update();
        }

        /// <summary>Forgets all, and writes nothing.</summary>
        public void Clear() => all.Clear();

        /// <summary>
        /// Something else has changed about a script than whether it plays, such as whether it is shown.
        /// </summary>
        public void Update()
        {
            hold.Keep(
                !all.Exists(run => !run.Order.IsAmbient) ? Things.None
                    : Shown == null ? Things.Leader | Things.Pointer
                    : Things.Leader | Things.Pointer | Things.View);

            level.AmbientScenes.Clear();
            foreach (ScriptRun run in Enumerable.Reverse(all).Where(run => run.Order.IsAmbient))
            {
                level.AmbientScenes.Add(run.Name);
            }
        }
    }
}
