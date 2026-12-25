using System.Collections.Generic;
using System.Linq;

namespace Overdue.Particles
{
    /// <summary>What a script says: its generators that do anything, as they stand in it. It never changes.</summary>
    internal sealed class Script
    {
        public Script(IEnumerable<Generator> generators)
        {
            Generators = generators.Where(generator => generator.DoesAnything).ToArray();
            LongestLife = Generators.Select(generator => generator.Life).DefaultIfEmpty(0).Max();
            FlickersAndEnds = Generators.Any(generator => generator.Flickers)
                && Generators.All(generator => generator.RunsOnce);
        }

        public IReadOnlyList<Generator> Generators { get; }

        /// <summary>In milliseconds. What is older than this has gone, whichever generator it is from.</summary>
        public int LongestLife { get; }

        /// <summary>Whether any frame can be its last one, as nothing of what still flies is seen in it.</summary>
        public bool FlickersAndEnds { get; }
    }
}
