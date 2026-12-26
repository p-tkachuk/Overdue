using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>
    /// The seven numbers of the dialogs that say who is in the party. Dialogs write them too, so they are written only
    /// when the party changes.
    /// </summary>
    internal sealed class PartyNumbers
    {
        private const string IN_PARTY = "_in_party";

        // In small letters, as the numbers' names are written.
        private static readonly string[] NAMES =
        {
            "boots", "grumpos", "pal", "rho", "democratus", "stiletto", "paco",
        };

        private readonly Story story;

        public PartyNumbers(Story story) => this.story = story;

        /// <summary>Says who is in the party now.</summary>
        public void Write()
        {
            foreach (string name in NAMES)
            {
                story.Variables.Set(name + IN_PARTY, story.Party.Has(name) ? 1.0 : 0.0);
            }
        }

        /// <summary>Says that nobody is in it, as after going over to another party, whoever is in that.</summary>
        public void Clear()
        {
            foreach (string name in NAMES)
            {
                story.Variables.Set(name + IN_PARTY, 0.0);
            }
        }
    }
}
