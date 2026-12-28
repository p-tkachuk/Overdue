using Overdue.Menus;
using Overdue.Painting;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>What the player has chosen on the page of the party: a mode, and whom it is about.</summary>
    internal sealed class PartyState
    {
        public IMenuDesk Desk { get; private set; }

        public Story Story => Desk.Story;

        public Party Party => Desk.Story.Party;

        public IControlBoard Board => Desk.Board;

        /// <summary>Whether the page is about what is worn. Else it is about what is carried.</summary>
        public bool IsGear { get; set; }

        /// <summary>The number of the chosen hexagon.</summary>
        public int Hexagon { get; private set; } = PartyHexagons.PARTY;

        /// <summary>The member whose hexagon is chosen; null for that of the party.</summary>
        public Member Member { get; private set; }

        /// <summary>The menu opens: what the party carries.</summary>
        public void Open(IMenuDesk desk)
        {
            Desk = desk;
            IsGear = false;
            Choose(PartyHexagons.PARTY, null);
        }

        public void Choose(int hexagon, Member member)
        {
            Hexagon = hexagon;
            Member = member;
        }
    }
}
