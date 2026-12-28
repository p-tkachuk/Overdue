using System;
using System.Collections.Generic;
using Overdue.Scenes;

namespace Overdue.Battles
{
    /// <summary>
    /// A spell that has happened and is being shown. First its main script plays, which has the view, and then a second
    /// one on each of those whom it has reached. Kept by <see cref="SpellCasts"/>.
    /// </summary>
    internal sealed class SpellCast
    {
        /// <param name="hits">The one at whom it is aimed is the first.</param>
        /// <param name="scripts">With what the names of its scripts begin, but for their folder.</param>
        /// <param name="then">Is run when it is over.</param>
        public SpellCast(
            Fighter by, IReadOnlyList<SpellHit> hits, IReadOnlyList<Rising> numbers, string scripts, Action then)
        {
            By = by;
            Hits = hits;
            Numbers = numbers;
            Scripts = scripts;
            Then = then;
            Awaited = hits.Count;
        }

        public Fighter By { get; }

        public IReadOnlyList<SpellHit> Hits { get; }

        /// <summary>The one at whom it is aimed.</summary>
        public SpellHit Aimed => Hits[0];

        public IReadOnlyList<Rising> Numbers { get; }

        public string Scripts { get; }

        public Action Then { get; }

        /// <summary>Its main script; null until that is known, and when there is none.</summary>
        public IScene Main { get; set; }

        /// <summary>Whether its main script has ended, or there was none. Nothing calls it off after that.</summary>
        public bool IsMainOver { get; set; }

        /// <summary>Whether somebody has stopped its main script, of which nobody is told.</summary>
        public bool IsStopped => !IsMainOver && Main != null && !Main.IsPlaying;

        /// <summary>How many of its second scripts have not ended yet.</summary>
        public int Awaited { get; set; }

        /// <summary>Whether the moment to show its numbers has come already.</summary>
        public bool HasShownNumbers { get; set; }

        /// <summary>Whether something spreads from who casts it, and the numbers wait for that.</summary>
        public bool IsRingOn { get; set; }
    }
}
