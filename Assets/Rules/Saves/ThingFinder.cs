using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Saves
{
    /// <summary>
    /// Finds out which thing of the map each entity of a save is, as no save says it. One is made for each time.
    /// </summary>
    /// <remarks>
    /// When a level is entered its things get their numbers in the order of the map, but for those that are not there
    /// at that point of the story. So the number of a thing is the highest that it can have, less as many as were left
    /// out before it, and for a later thing that count is never lower. This alone says which entities can be which
    /// things at the same time. The search goes through the entities by their numbers, and knows for each count of
    /// those left out how good the best way is up to there.
    /// </remarks>
    internal sealed class ThingFinder
    {
        // That of the first thing behind the world.
        private const int FIRST_NUMBER = 2;

        // The thing with the index 0 is the world, which is never looked for.
        private const int NONE = 0;

        private readonly ThingMark[] marks;

        // The highest number that each thing can have; and the other way round, from FIRST_NUMBER on, the thing and its
        // sort. The second number of a lift is no thing's.
        private readonly int[] highest;
        private readonly int[] things;
        private readonly int[] sorts;

        private readonly Dictionary<string, int> texts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        /// <param name="map">What the map writes about each thing.</param>
        public ThingFinder(IReadOnlyList<IReadOnlyDictionary<string, string>> map)
        {
            marks = new ThingMark[map.Count];
            highest = new int[map.Count];
            var byHighest = new List<int>();
            for (int thing = 1; thing < map.Count; thing++)
            {
                marks[thing] = ThingMark.Of(map[thing], texts);
                highest[thing] = FIRST_NUMBER + byHighest.Count;
                byHighest.Add(thing);
                if (Classes.Is(map[thing].Find(WordKeys.CLASS), Classes.LIFT))
                {
                    byHighest.Add(NONE);
                }
            }

            things = byHighest.ToArray();
            sorts = byHighest.Select(thing => thing == NONE ? ThingMark.NO_SORT : marks[thing].Sort).ToArray();
        }

        /// <summary>
        /// As many of the entities as possible get a thing, and among those ways it is one in which the most names and
        /// places are those of the map.
        /// </summary>
        /// <param name="entities">In the order of their numbers.</param>
        /// <returns>The index of its thing by the number of the entity, for those that have one.</returns>
        public IReadOnlyDictionary<int, int> Find(IReadOnlyList<SavedEntity> entities)
        {
            List<Candidate> candidates = CandidatesOf(entities);

            // To have a thing counts more than the names and places of all of them together.
            int worth = 2 * candidates.Count + 1;

            // How good the best way is in which at most so many things are left out before the last that was found.
            var best = new long[things.Length];
            foreach (Candidate candidate in candidates)
            {
                Improve(best, candidate, worth);
            }

            return Follow(candidates);
        }

        // Those who can have a thing as far as their number and their sort say.
        private List<Candidate> CandidatesOf(IReadOnlyList<SavedEntity> entities)
        {
            var known = new HashSet<int>(sorts);
            var candidates = new List<Candidate>();
            foreach (SavedEntity entity in entities)
            {
                if (entity.Number >= FIRST_NUMBER && entity.Number - FIRST_NUMBER < things.Length)
                {
                    ThingMark mark = ThingMark.Of(entity, texts);
                    if (known.Contains(mark.Sort))
                    {
                        candidates.Add(new Candidate(entity.Number, mark, new int[things.Length]));
                    }
                }
            }

            return candidates;
        }

        // Takes one more into account, who gets a thing wherever that is better than to get none.
        private void Improve(long[] best, in Candidate candidate, int worth)
        {
            // This runs for each of them with each thing.
            ThingMark mark = candidate.Mark;
            int sort = mark.Sort;
            int[] itsThings = candidate.Things;
            long bestWithIt = 0;
            int thingThen = NONE;
            int index = candidate.Number - FIRST_NUMBER;
            for (int leftOut = 0; leftOut < best.Length; leftOut++, index++)
            {
                if (index < sorts.Length && sorts[index] == sort)
                {
                    long withIt = best[leftOut] + worth + mark.LikenessTo(marks[things[index]]);
                    if (withIt > bestWithIt)
                    {
                        bestWithIt = withIt;
                        thingThen = things[index];
                    }
                }

                if (bestWithIt > best[leftOut])
                {
                    best[leftOut] = bestWithIt;
                    itsThings[leftOut] = thingThen;
                }
            }
        }

        // Goes back along the best way.
        private IReadOnlyDictionary<int, int> Follow(List<Candidate> candidates)
        {
            var found = new Dictionary<int, int>();
            int leftOut = things.Length - 1;
            for (int index = candidates.Count - 1; index >= 0; index--)
            {
                Candidate candidate = candidates[index];
                int thing = candidate.Things[leftOut];
                if (thing != NONE)
                {
                    found.Add(candidate.Number, thing);
                    leftOut = highest[thing] - candidate.Number;
                }
            }

            return found;
        }

        private readonly struct Candidate
        {
            public Candidate(int number, in ThingMark mark, int[] things)
            {
                Number = number;
                Mark = mark;
                Things = things;
            }

            public int Number { get; }

            public ThingMark Mark { get; }

            /// <summary>
            /// The thing that it has in the best way of those up to it, by how many are left out at most; NONE where it
            /// is better without.
            /// </summary>
            public int[] Things { get; }
        }
    }
}
