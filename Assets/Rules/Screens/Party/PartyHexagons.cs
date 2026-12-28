using System.Collections.Generic;
using Overdue.Painting;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>The eight hexagons: one for each who can be in the party, and that of the party.</summary>
    internal sealed class PartyHexagons
    {
        /// <summary>The number of the hexagon of the party, which is the last one.</summary>
        public const int PARTY = 7;

        // How far a button is below the top of its picture.
        private const int DOWN = 18, PARTY_DOWN = 14;

        // In the ways: nowhere.
        private const int NONE = -1;

        private readonly PartyHexagon[] all =
        {
            new PartyHexagon("Boots", 192, 25, DOWN, "cyan", "boots"),
            new PartyHexagon("Stiletto", 256, 25, DOWN, "blue", "still"),
            new PartyHexagon("Rho", 160, 73, DOWN, "grn", "rho"),
            new PartyHexagon("Grumpos", 224, 73, DOWN, "white", "grump"),
            new PartyHexagon("Democratus", 288, 73, DOWN, "purp", "democ"),
            new PartyHexagon("PAL", 192, 121, DOWN, "yel", "pal"),
            new PartyHexagon("Paco", 256, 121, DOWN, "red", "paco"),
            new PartyHexagon(null, 224, 169, PARTY_DOWN, null, null),
        };

        public PartyHexagons()
        {
            Lead(0, NONE, 1, NONE, 2);
            Lead(1, 0, 2, NONE, 3);
            Lead(2, 1, 3, 0, 5);
            Lead(3, 2, 4, 1, 5);
            Lead(4, 3, 5, 1, 6);
            Lead(5, 4, 6, 3, PARTY);
            Lead(6, 5, PARTY, 4, PARTY);
            Lead(PARTY, 6, NONE, 6, NONE);
            PushButton party = all[PARTY].Button;
            party.Picture = party.DimPicture = PartyPictures.PARTY;
            party.BrightPicture = party.PressedPicture = PartyPictures.BRIGHT_PARTY;
        }

        /// <summary>By their numbers. Those before <see cref="PARTY"/> are somebody's.</summary>
        public IReadOnlyList<PartyHexagon> All => all;

        /// <summary>Who has a hexagon; null where nobody is, and for that of the party.</summary>
        public Member MemberOf(int number, Party party) =>
            number == PARTY ? null : party.Find(all[number].Name);

        /// <summary>
        /// Has the buttons show who is there. That can change while the menu is open, as an entry of a dialog can run.
        /// </summary>
        public void Dress(Party party, PartyHelp help)
        {
            for (int number = 0; number < PARTY; number++)
            {
                Member member = MemberOf(number, party);
                all[number].Dress(member != null, member != null && party.Members.Contains(member));
                all[number].Button.Help = help.OfMember(member);
            }

            all[PARTY].Button.Help = help.OfParty();
        }

        /// <summary>Says where Tab leads from each.</summary>
        public void LeadTo(Control next)
        {
            foreach (PartyHexagon one in all)
            {
                one.Button.Ways.Next = next;
            }
        }

        private void Lead(int from, int left, int right, int up, int down)
        {
            Ways ways = all[from].Button.Ways;
            ways.Left = ButtonOf(left);
            ways.Right = ButtonOf(right);
            ways.Up = ButtonOf(up);
            ways.Down = ButtonOf(down);
        }

        private PushButton ButtonOf(int number) => number == NONE ? null : all[number].Button;
    }
}
