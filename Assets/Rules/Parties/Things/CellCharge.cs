using System;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>
    /// The NRG of a shield cell. While the cell is worn it is the member's, and otherwise the cell has it as a value of
    /// its own, unless it has as much as its record says.
    /// </summary>
    internal static class CellCharge
    {
        /// <summary>Gives a member the NRG of a cell that is put on.</summary>
        public static void ToMember(Member member, Thing cell, GameRecord record)
        {
            OwnValue own = cell.Find(OwnValue.CHARGE);
            member.Nrg = own?.Kind switch
            {
                OwnKind.Whole => own.Whole,
                OwnKind.Number => own.Number,
                _ => record.Number(RecordWords.CHARGE),
            };
            Forget(cell);
        }

        /// <summary>Gives a cell that comes off what is left of the member's NRG.</summary>
        public static void ToCell(Member member, Thing cell, GameRecord record)
        {
            int left = Math.Max(0, (int)member.Nrg);
            member.Nrg = 0;
            if (left == record.Whole(RecordWords.CHARGE))
            {
                Forget(cell);
            }
            else
            {
                cell.Set(new OwnValue(OwnValue.CHARGE, left));
            }
        }

        private static void Forget(Thing cell)
        {
            for (OwnValue own = cell.Find(OwnValue.CHARGE); own != null; own = cell.Find(OwnValue.CHARGE))
            {
                cell.Own.Remove(own);
            }
        }
    }
}
