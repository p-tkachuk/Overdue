using System;
using Overdue.Asking;

namespace Overdue.Orders
{
    /// <summary>The commands that say who is in the party that is played, and who leads it.</summary>
    internal static class MemberOrders
    {
        private const string NEXT = "next";

        public static void AddTo(OrderBook book)
        {
            book.AddForParties("add_npc_to_party", (level, call) =>
            {
                if (IsNamed(level, call))
                {
                    level.Parties.Played.Join(call.Text(0));
                }
            });
            book.AddForParties("remove_npc_from_party", (level, call) =>
                level.Parties.Played.Leave(call.Text(0), goesOut: call.IsYes(1)));
            book.AddForParties("set_party_leader", Lead);
        }

        private static void Lead(EnteredLevel level, ICall call)
        {
            if (string.Equals(call.Text(0), NEXT, StringComparison.OrdinalIgnoreCase))
            {
                level.Parties.Played.LeadNext();
            }
            else if (IsNamed(level, call))
            {
                level.Parties.Played.Lead(call.Text(0));
            }
        }

        // Whether the line names a character of the game. For whom nothing would happen he is not looked up, as that
        // alone gives him a record.
        private static bool IsNamed(EnteredLevel level, ICall call)
        {
            string name = call.Text(0);
            PlayedParty played = level.Parties.Played;
            if (name.Length > 0 && (played.Has(name) || played.IsFull))
            {
                return true;
            }

            bool isKnown = level.Parties.Characters.Meet(name) != null;
            if (!isKnown)
            {
                level.TellNoCharacter(call, name);
            }

            return isKnown;
        }
    }
}
