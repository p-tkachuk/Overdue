using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Movers
{
    /// <summary>What moves by itself in one level. What it is doing stands in the level's record alone.</summary>
    internal sealed class MoversRun : IMoversRun
    {
        private readonly Surroundings around;

        // By the numbers of their entities; null for those that are for others.
        private readonly Thing[] things;

        public MoversRun(Level level, IRequests requests, IMachine machine, Choices choices)
        {
            var workshop = new Workshop(level, requests, machine, choices);
            around = workshop.Around;
            IReadOnlyList<Thing> made = workshop.Things;
            things = new Thing[made.Count == 0 ? 0 : made[made.Count - 1].Entity.Number + 1];
            foreach (Thing thing in made)
            {
                things[thing.Entity.Number] = thing;
            }

            foreach (Thing thing in made)
            {
                thing.Enter();
            }
        }

        public void Tick(Entity entity) => Find(entity)?.Tick();

        public void Use(Entity used, Entity user) => Find(used)?.Use();

        public void UseNamed(string name) => around.Names.Use(name);

        public void Touch(Entity met, Entity mover)
        {
        }

        private Thing Find(Entity entity) =>
            entity != null && entity.Number >= 0 && entity.Number < things.Length ? things[entity.Number] : null;
    }
}
