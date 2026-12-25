using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>A passage, behind which nothing is seen while it is shut.</summary>
    internal sealed class Passage : Thing
    {
        private const string NUMBER = "style";

        private readonly ISet<int> open;
        private readonly int number;

        public Passage(Entity entity, Surroundings around)
            : base(entity)
        {
            open = around.Level.OpenPassages;
            number = (int)Wording.NumberOf(entity, NUMBER);
        }

        public void Set(bool isOpen)
        {
            if (isOpen)
            {
                open.Add(number);
            }
            else
            {
                open.Remove(number);
            }
        }

        public override void Use(Entity user) => Set(!open.Contains(number));

        /// <summary>Its doors open and shut it as they go.</summary>
        public override void UseByDoor(Entity door)
        {
        }
    }
}
