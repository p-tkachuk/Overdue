using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Painting;

namespace Overdue.Battles
{
    /// <summary>
    /// The lists of MysTech: one for each of the party who has a device, which shows its rows, or the powers of one of
    /// them. What is asked for does not go by what the list shows: it is the same for the whole party, and is kept from
    /// one battle to the next.
    /// </summary>
    internal sealed class ChoiceDevices : ChoiceRows
    {
        private readonly ChoiceState state;
        private readonly ChoiceGear gear;
        private readonly ChoiceSight sight;
        private readonly ISpells spells;
        private readonly IGameTexts texts;
        private readonly Dictionary<Fighter, ChoiceList> lists = new Dictionary<Fighter, ChoiceList>();

        // For each the row of whose powers it is spoken.
        private readonly Dictionary<Fighter, int> spokenOf = new Dictionary<Fighter, int>();

        // Those of the device for which a list was made last, whosever that is.
        private IReadOnlyList<SpellRow> lastRows = Array.Empty<SpellRow>();

        // Whether the player is to take a row; else he is to take a power.
        private bool isRowAsked;

        // The number of the row that the player has taken, for whomever that was; null for none. Kept too.
        private int? chosen;

        // Kept from one battle to the next.
        private ChoiceCost cost;

        public ChoiceDevices(
            ChoiceState state, ChoiceGear gear, ChoiceSight sight, ISpells spells, ChoiceWords words,
            IGameTexts texts)
            : base(words)
        {
            this.state = state;
            this.gear = gear;
            this.sight = sight;
            this.spells = spells;
            this.texts = texts;
        }

        /// <summary>
        /// For the power of which something was said last, if nothing keeps him from it, also while the list has rows.
        /// </summary>
        public override ChoiceCost Cost => cost;

        public void Begin()
        {
            lists.Clear();
            spokenOf.Clear();
            foreach (Fighter one in state.Party)
            {
                Make(one);
            }
        }

        /// <summary>The player has clicked on the command: he begins with the rows.</summary>
        public void Start(Fighter user)
        {
            isRowAsked = false;
            Make(user);
        }

        /// <summary>The player goes back: no row is asked for, and none is chosen.</summary>
        public void Forget()
        {
            isRowAsked = false;
            chosen = null;
        }

        /// <summary>The spell that has a place among the powers now; null for none. Then no row is chosen.</summary>
        public Turn Cast(Fighter user, Fighter target, int power)
        {
            int row = RowFor(user);
            spokenOf[user] = row;
            IReadOnlyList<SpellPower> powers = PowersOf(user, row);
            if (power >= powers.Count)
            {
                return null;
            }

            chosen = null;
            return Turn.Spell(user, target, row, powers[power].Times);
        }

        public override ChoiceList ListOf(Fighter one) =>
            lists.TryGetValue(one, out ChoiceList list) ? list : null;

        /// <summary>
        /// A power needs no list: whoever has a device but none that has shown anything yet can take one by its number.
        /// </summary>
        public override ChoicePlanOfList Take(Fighter user, int place)
        {
            if (gear.DeviceOf(user) == null)
            {
                return null;
            }

            if (isRowAsked)
            {
                TakeRow(user, place);
                return null;
            }

            int powers = PowersOf(user, RowFor(user)).Count;
            return powers > 0 && place >= powers ? null : new ChoiceSpell(gear.NameOfDevice(user), sight, this, place);
        }

        protected override bool HasRow(Fighter user, int row) => isRowAsked || row < SpokenPowers(user).Count;

        protected override void SayRow(Fighter user, int row)
        {
            if (isRowAsked)
            {
                Words.Say("ClickToChooseMystechFunction", user.Member.Name);
                return;
            }

            IReadOnlyList<SpellPower> powers = SpokenPowers(user);
            SpellLack lack = powers[row].Lack;
            cost = lack == SpellLack.Nothing
                ? new ChoiceCost(0, powers[row].Spell.Cost, powers[0].Spell.Cost)
                : default;
            Words.Say(
                lack == SpellLack.Nothing ? "ClickToUseMystechDevice"
                    : lack == SpellLack.Harmony ? "InsufficientHarmonyForMystechDevice"
                    : "InsufficientCurrentNrgForMystechDevice",
                user.Member.Name, gear.NameOfDevice(user));
        }

        protected override void SayNone(Fighter user)
        {
            if (isRowAsked)
            {
                Words.Say("SelectMystechFunction", user.Member.Name);
                return;
            }

            cost = default;
            Words.Say("SelectMystechLevel", user.Member.Name);
        }

        // Makes somebody's list anew. When there is nothing for it, it stays as it was.
        private void Make(Fighter one)
        {
            lastRows = RowsOf(one).ToArray();
            if (lastRows.Count > 1 && !isRowAsked)
            {
                lists[one] = new ChoiceList(
                    texts.Text("MystechFunctionList"),
                    lastRows.Select(line => new ListRow(line.Text) { IsDim = !line.CanChoose }));
                isRowAsked = true;
                return;
            }

            int row = RowFor(one);
            spokenOf[one] = row;
            IReadOnlyList<SpellPower> powers = PowersOf(one, row);
            if (powers.Count > 0)
            {
                lists[one] = new ChoiceList(
                    texts.Text("MystechLevelList"),
                    powers.Select(power => new ListRow(power.Text) { IsDim = power.Lack != SpellLack.Nothing }));
                isRowAsked = false;
            }
        }

        // The list can be older than the last rows, which can also be somebody else's. The row has to be among them by
        // its text, wherever that is, and there have to be enough of them; then it is the one of his that is clicked.
        private void TakeRow(Fighter user, int place)
        {
            IReadOnlyList<ListRow> shown = ListOf(user)?.Box.Rows ?? (IReadOnlyList<ListRow>)Array.Empty<ListRow>();
            if (place >= shown.Count || shown[place].IsDim || chosen != null || place >= lastRows.Count)
            {
                return;
            }

            IReadOnlyList<SpellRow> his = RowsOf(user);
            if (place < his.Count && lastRows.Any(row => row.Text == shown[place].Cells[0]))
            {
                chosen = his[place].Row;
                Make(user);
            }
        }

        // The row whose powers somebody can take now. The one that was chosen can be left from another one of the
        // party, and he need not have it: then it is the first of his own.
        private int RowFor(Fighter user)
        {
            int[] his = RowsOf(user).Select(one => one.Row).ToArray();
            return chosen is int row && his.Contains(row) ? row : his.FirstOrDefault();
        }

        private IReadOnlyList<SpellRow> RowsOf(Fighter user)
        {
            Device device = gear.DeviceOf(user);
            return device == null ? Array.Empty<SpellRow>() : spells.Rows(device, user.Member);
        }

        private IReadOnlyList<SpellPower> SpokenPowers(Fighter user) =>
            PowersOf(user, spokenOf.TryGetValue(user, out int row) ? row : RowsOf(user).FirstOrDefault().Row);

        private IReadOnlyList<SpellPower> PowersOf(Fighter user, int row)
        {
            Device device = gear.DeviceOf(user);
            return device == null ? Array.Empty<SpellPower>() : spells.Powers(device, row, user.Member);
        }
    }
}
