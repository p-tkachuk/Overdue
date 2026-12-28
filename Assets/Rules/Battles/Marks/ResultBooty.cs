using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>Makes the pages that tell of what the beaten have left.</summary>
    internal sealed class ResultBooty
    {
        private const int THINGS_ON_A_PAGE = 5;

        private readonly IGameTexts texts;

        public ResultBooty(IGameTexts texts)
        {
            this.texts = texts;
        }

        /// <returns>
        /// None when there are no things, whatever money there is. Behind a last page that is full there is an empty
        /// one.
        /// </returns>
        public IEnumerable<ResultPage> PagesOf(Booty booty)
        {
            IReadOnlyList<string> things = Count(booty.Things);
            string money = booty.Money > 0 ? texts.Text("Bucks", booty.Money) : null;
            for (int first = 0; first < things.Count; first += THINGS_ON_A_PAGE)
            {
                IEnumerable<string> lines = things.Skip(first).Take(THINGS_ON_A_PAGE);
                yield return new ResultPage(
                    texts.Text("ItemsFound"), (money == null ? lines : lines.Prepend(money)).ToArray());
            }

            if (things.Count > 0 && things.Count % THINGS_ON_A_PAGE == 0)
            {
                yield return ResultPage.EMPTY;
            }
        }

        /// <summary>A line for each name, in the order in which the names come first.</summary>
        private static IReadOnlyList<string> Count(IEnumerable<DroppedThings> things)
        {
            var names = new List<string>();
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (DroppedThings one in things)
            {
                if (!counts.TryGetValue(one.Name, out int before))
                {
                    names.Add(one.Name);
                }

                counts[one.Name] = before + one.Count;
            }

            return names.Select(name => FormattableString.Invariant($"{counts[name]} {name}")).ToArray();
        }
    }
}
