using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Overdue.Stories
{
    /// <summary>
    /// Who is in the party and who has been, and what they own together. Written by the parts Parties and Shops, by
    /// Orders, where a dialog gives money or the party splits, by Battles, which give and take money, and by Saves; read
    /// by everybody. New, it is that of a new game: nobody, no money and no things.
    /// </summary>
    public sealed class Party
    {
        /// <summary>How many can be in it.</summary>
        public const int MOST = 3;

        public const int MOST_MONEY = 666_666_666;

        private int money;

        /// <summary>Those in the party, in the order in which they joined.</summary>
        public IList<Member> Members { get; } = new List<Member>();

        /// <summary>
        /// Those who are not in it and have a record: they have been in it, wait in another party, or were asked for.
        /// </summary>
        public IList<Member> Others { get; } = new List<Member>();

        /// <summary>The one of the members whom the player moves; null only when nobody is in the party.</summary>
        public Member Leader { get; set; }

        /// <summary>Never below 0 or above <see cref="MOST_MONEY"/>: what is beyond is cut off.</summary>
        public int Money
        {
            get => money;
            set => money = Math.Max(0, Math.Min(MOST_MONEY, value));
        }

        /// <summary>What the party carries, in its order. What a member wears is with the member.</summary>
        public IList<Thing> Things { get; } = new List<Thing>();

        /// <summary>Which party is played where there are several; 0 for the one there always is.</summary>
        public int Number { get; set; }

        /// <summary>
        /// The parties that stand somewhere else in the level and wait, in the order of their numbers.
        /// </summary>
        public IList<WaitingParty> Waiting { get; } = new List<WaitingParty>();

        /// <summary>What a save had about it that no part understands, written back as it was. Null for none.</summary>
        public byte[] Unread { get; set; }

        /// <summary>Everybody with a record: the members, then the others.</summary>
        public IEnumerable<Member> Everybody => Members.Concat(Others);

        /// <summary>The record of a character, in the party or not; null for none. Names count without case.</summary>
        public Member Find(string name) => Everybody.FirstOrDefault(one => IsSame(one.Name, name));

        /// <summary>Whether a character is in the party.</summary>
        public bool Has(string name) => Members.Any(one => IsSame(one.Name, name));

        /// <summary>
        /// The member at a place counted from the leader, who has 0; the others follow in the order in which they
        /// joined. So dialogs name them, as "playerchar0" to "playerchar2". Null where nobody is.
        /// </summary>
        public Member At(int place) =>
            place == 0 ? Leader : place < 0 ? null : Members.Where(one => one != Leader).ElementAtOrDefault(place - 1);

        /// <summary>The first of the things carried that has this name; null for none.</summary>
        public Thing Carried(string name) => Things.FirstOrDefault(one => IsSame(one.Name, name));

        /// <summary>How many things of a name are carried.</summary>
        public int Count(string name) => Things.Where(one => IsSame(one.Name, name)).Sum(one => one.Count);

        /// <summary>How many are carried and worn, by the members and by the others.</summary>
        public int Owned(string name) =>
            Things.Concat(Everybody.SelectMany(one => one.Worn))
                .Where(one => IsSame(one.Name, name)).Sum(one => one.Count);

        private static bool IsSame(string one, string other) =>
            string.Equals(one, other, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A party that waits while another one is played. Its people's records are among the others.</summary>
    public sealed class WaitingParty
    {
        public WaitingParty(int number) => Number = number;

        public int Number { get; }

        /// <summary>Who is in it, by name.</summary>
        public IList<string> Members { get; } = new List<string>();

        public string Leader { get; set; }

        /// <summary>Where its leader stands; null when nobody has said.</summary>
        public Vector3? Place { get; set; }

        public float Yaw { get; set; }
    }
}
