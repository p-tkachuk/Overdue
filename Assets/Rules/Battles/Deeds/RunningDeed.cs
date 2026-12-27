using System;
using System.Collections.Generic;

namespace Overdue.Battles
{
    /// <summary>
    /// Something that somebody does, from its beginning until it is over. What belongs to it is here, so that nothing
    /// of it is left when it ends. Kept by <see cref="RunningDeeds"/>.
    /// </summary>
    internal sealed class RunningDeed
    {
        public RunningDeed(Action then) => Then = then;

        /// <summary>Is run when it is over.</summary>
        public Action Then { get; set; }

        /// <summary>Those who are in <see cref="Battle.Busy"/> because of it.</summary>
        public IReadOnlyList<Fighter> Busy { get; set; } = Array.Empty<Fighter>();

        /// <summary>What it lets rise; null for a deed that shows no numbers at all.</summary>
        public IReadOnlyList<Rising> Numbers { get; set; }

        /// <summary>Whether the moment to show its numbers has come already.</summary>
        public bool HasShownNumbers { get; set; }

        /// <summary>
        /// Whom a ring that spreads from who strikes has still to come to, in the order in which they were struck.
        /// Empty when it shows nobody, and null for a deed that is no blow, from which nothing spreads.
        /// </summary>
        public IList<RingStop> RingStops { get; set; }

        /// <summary>The one whom it brings into the battle; null for nobody.</summary>
        public Fighter Newcomer { get; set; }

        /// <summary>
        /// Whether a script with the view shows it now, so that it is over when somebody stops the scenes.
        /// </summary>
        public bool HasScene { get; set; }

        /// <summary>
        /// Whether the battle was decided since it began. It is shown to its end, but nobody is told of that.
        /// </summary>
        public bool IsUntold { get; set; }
    }
}
