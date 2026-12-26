using System;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Dialogs
{
    /// <summary>What dialogs can ask of who is in the party.</summary>
    internal sealed class PartyNames
    {
        // For who leads it, is in it, or has a record beside.
        private const int LEADS = 3;
        private const int IS_IN_IT = 2;
        private const int IS_KNOWN = 1;

        private const string NOBODY = "none";

        // By their numbers.
        private static readonly string[] CHARACTERS =
        {
            "Boots", "Grumpos", "PAL", "Rho", "Democratus", "Stiletto", "Paco",
        };

        // For the places of the party, counted from the leader.
        private static readonly string[] MEMBERS = { "playerchar0$", "playerchar1$", "playerchar2$" };

        private readonly Party party;

        public PartyNames(Party party)
        {
            this.party = party;
        }

        /// <returns>False when the name of the text does not stand for a member.</returns>
        public bool TryText(string name, out string member)
        {
            int place = Array.FindIndex(MEMBERS, one => IsSame(one, name));
            member = place < 0 ? null : party.At(place)?.Name ?? NOBODY;
            return place >= 0;
        }

        /// <summary>Of a character with this name.</summary>
        public int Of(string character)
        {
            if (party.Leader != null && IsSame(party.Leader.Name, character))
            {
                return LEADS;
            }

            return party.Has(character) ? IS_IN_IT
                : party.Others.Any(one => IsSame(one.Name, character)) ? IS_KNOWN : 0;
        }

        /// <summary>Of the character with this number.</summary>
        public int Of(int character) =>
            character >= 0 && character < CHARACTERS.Length ? Of(CHARACTERS[character]) : 0;

        private static bool IsSame(string one, string other) =>
            string.Equals(one, other, StringComparison.OrdinalIgnoreCase);
    }
}
