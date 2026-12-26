using System;
using System.Linq;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>Finds the character that a word of a dialog means.</summary>
    internal sealed class Whom
    {
        // The class of a character in a level is this and then the character's name.
        private const string CLASS = "character_";

        // By their places from the leader on.
        private static readonly string[] PLACES = { "playerchar0", "playerchar1", "playerchar2" };

        private readonly Func<Level> level;

        /// <param name="level">Gives the level being played; null while there is none.</param>
        public Whom(Func<Level> level) => this.level = level;

        /// <summary>
        /// The member at a place, or the character of a name, who need not be in the party. Null for nobody.
        /// </summary>
        public static Member ByName(Party party, string name)
        {
            int place = Array.FindIndex(PLACES, one => StoryWords.IsSame(one, name));
            return place >= 0 ? party.At(place) : party.Find(name);
        }

        /// <summary>
        /// The same for a word that can also be the number of somebody in the level. Such a one has to be in the party.
        /// </summary>
        public Member ByNameOrNumber(Party party, ICall call, int index) =>
            ByName(party, call.Text(index)) ?? ByNumber(party, WholeNumber.Of(call.Number(index)));

        private Member ByNumber(Party party, int number)
        {
            string name = level()?.Find(number)?.Kind?.Name;
            return name != null && name.StartsWith(CLASS, StringComparison.OrdinalIgnoreCase)
                ? party.Members.FirstOrDefault(one => StoryWords.IsSame(one.Name, name.Substring(CLASS.Length)))
                : null;
        }
    }
}
