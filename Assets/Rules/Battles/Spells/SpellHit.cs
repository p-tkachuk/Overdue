using System;
using System.Collections.Generic;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>What a spell has done to one of those whom it has reached.</summary>
    internal sealed class SpellHit
    {
        /// <summary>It has missed him, and has done nothing.</summary>
        public SpellHit(Fighter who)
            : this(who, false, Array.Empty<Effect>(), Array.Empty<Effect>()) => HasMissed = true;

        /// <param name="given">What it puts on him.</param>
        /// <param name="done">What of it counts as done.</param>
        public SpellHit(
            Fighter who, bool isFriendly, IReadOnlyList<Effect> given, IReadOnlyList<Effect> done)
        {
            Who = who;
            IsFriendly = isFriendly;
            Given = given;
            Done = done;
        }

        public Fighter Who { get; }

        public bool HasMissed { get; }

        /// <summary>Whether it was cast among friends, so that it helps and does no harm.</summary>
        public bool IsFriendly { get; }

        public IReadOnlyList<Effect> Given { get; }

        public IReadOnlyList<Effect> Done { get; }

        /// <summary>The health that it takes; 0 until that has happened.</summary>
        public int Harm { get; set; }
    }
}
