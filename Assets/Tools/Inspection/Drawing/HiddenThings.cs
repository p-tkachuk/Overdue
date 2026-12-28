using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// The entities that the inspector has hidden. It hides them in the level itself, as a scene would, so while they
    /// are hidden they are hidden for everybody who asks the level.
    /// </summary>
    internal sealed class HiddenThings
    {
        private readonly HashSet<Entity> hidden = new HashSet<Entity>();

        /// <summary>Hides these, and shows again what it had hidden and is not among them.</summary>
        public void Hide(IEnumerable<Entity> things)
        {
            var wanted = new HashSet<Entity>(things);
            foreach (Entity thing in hidden.Where(thing => !wanted.Contains(thing)).ToList())
            {
                thing.Look.IsHidden = false;
                hidden.Remove(thing);
            }

            foreach (Entity thing in wanted)
            {
                // One that is hidden already is hidden by the game, and stays so afterwards.
                if (!thing.Look.IsHidden)
                {
                    thing.Look.IsHidden = true;
                    hidden.Add(thing);
                }
            }
        }

        public bool Has(Entity thing) => hidden.Contains(thing);
    }
}
