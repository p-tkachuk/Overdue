using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Movers
{
    /// <summary>
    /// What moves by itself in one level, and what sets it off. What it is doing stands in the level's record alone.
    /// </summary>
    internal sealed class MoversRun : IMoversRun
    {
        private readonly Surroundings around;

        public MoversRun(Level level, IRequests requests, IMachine machine, Choices choices)
        {
            around = new Surroundings(level, requests, machine, choices);
            IReadOnlyList<Thing> things = new Workshop(around).MakeAll();
            foreach (Thing thing in things)
            {
                thing.Enter();
            }
        }

        public void Tick(Entity entity) => around.Roster.Find(entity)?.Tick();

        public void Use(Entity used, Entity user) => FindThere(used)?.Use(user);

        public void UseNamed(string name) => around.Names.Use(name, null);

        public void Touch(Entity met, Entity mover)
        {
            if (mover != null)
            {
                FindThere(met)?.Touch(mover);
            }
        }

        // What was touched or used just before can have taken it out of the level.
        private Thing FindThere(Entity entity)
        {
            Thing thing = around.Roster.Find(entity);
            return thing != null && around.IsThere(entity) ? thing : null;
        }
    }
}
