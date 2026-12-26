using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>The two lists from which a battle's player takes a spell.</summary>
    internal sealed class SpellLists
    {
        private const char MARK = '^';

        private readonly SpellMaker maker;
        private readonly RowLimits limits;
        private readonly IBugs bugs;

        public SpellLists(SpellMaker maker, RowLimits limits, IBugs bugs)
        {
            this.maker = maker;
            this.limits = limits;
            this.bugs = bugs;
        }

        public IReadOnlyList<SpellRow> Rows(Device device, Member user)
        {
            DeviceRow[] rows = DeviceRow.Of(device).ToArray();

            // Odd, but so is the game: a line goes by the cost of the one at its place from the end.
            return rows.Select((row, line) => new SpellRow(
                row.Number, TextOf(row), rows[rows.Length - 1 - line].Cost <= user.Nrg)).ToArray();
        }

        /// <param name="row">One that has a bug in a slot.</param>
        public IReadOnlyList<SpellPower> Powers(DeviceRow row, Member user)
        {
            var powers = new List<SpellPower>();
            int limit = limits.Of(row, user);
            Spell below = null;
            int marks = 0;
            for (int step = 0; step < RowLimits.MOST; step++)
            {
                int times = 1 << step;
                Spell spell = maker.Make(row, times);
                bool isOnceOnly = spell.Kind == Bug.WILD;
                if (spell.Cost > user.NrgAtOnce || spell.Cost > user.MostNrg || (isOnceOnly && times > 1))
                {
                    break;
                }

                marks = spell.Grade == below?.Grade ? marks + 1 : 0;
                string text = marks == 0 ? spell.Name : $"{spell.Name} {new string(MARK, marks)}";
                SpellLack lack = step >= limit ? SpellLack.Harmony
                    : spell.Cost > user.Nrg ? SpellLack.Nrg : SpellLack.Nothing;
                powers.Add(new SpellPower(times, spell, text, lack));
                below = spell;
            }

            powers.Reverse();
            return powers;
        }

        private string TextOf(DeviceRow row) =>
            $"#{row.Number + 1} {string.Join(" ", row.Bugs.Select(bug => CodeOf(bug.Kind)))}";

        // A broken save can have a kind that there is not.
        private string CodeOf(int kind) =>
            kind >= 0 && kind < bugs.Kinds.Count ? bugs.Kinds[kind].Code : string.Empty;
    }
}
