using Overdue.Chance;
using Overdue.Files;
using Overdue.Parties;

namespace Overdue.Mystech
{
    /// <summary>All that answers about spells, on data that is whole.</summary>
    internal sealed class SpellBook
    {
        private SpellBook(
            SpellGrades grades, SpellColours colours, IGameTexts texts, IGameRecords records, IBugs bugs, Dice dice)
        {
            var limits = new RowLimits(colours, records);
            Maker = new SpellMaker(grades, texts, bugs);
            Lists = new SpellLists(Maker, limits, bugs);
            Effects = new SpellEffects(grades, colours, dice);
            Worth = new DeviceWorth(limits, bugs);
        }

        public SpellMaker Maker { get; }

        public SpellLists Lists { get; }

        public SpellEffects Effects { get; }

        public DeviceWorth Worth { get; }

        /// <returns>Null when the copy lacks something of the data. Then there is no MysTech at all.</returns>
        public static SpellBook Read(IGameTexts texts, IGameRecords records, IBugs bugs, Dice dice)
        {
            SpellGrades grades = SpellGrades.Read(records);
            SpellColours colours = SpellColours.Read(texts);
            return bugs.Kinds.Count == 0 || grades == null || colours == null
                ? null : new SpellBook(grades, colours, texts, records, bugs, dice);
        }
    }
}
