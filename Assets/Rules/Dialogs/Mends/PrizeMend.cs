using System.Collections.Generic;
using System.Linq;
using static Overdue.Dialogs.Written;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Mends messages that tell of something else than what was got: after a drink, and for the prizes of two small
    /// games.
    /// </summary>
    internal static class PrizeMend
    {
        // What is done at the water: 1 to drink, 2 to soak a berry.
        private const string AT_THE_WATER = "@RhoWaterAction";

        private const string FOUND = "mburger_prize_found";
        private const string PRIZE = "@prize_desc$";
        private const string PRIZE_GIVEN = "@prize_given", CRATES = "@Bonus";

        // The entries that are mended, each by its bank and its number in it.
        private const int WATER = 89, ITS_END = 1718;
        private const int BURGERS = 126914, PRIZES_FOUND = 28;
        private const int CRATE_GAME = 666, ITS_SUMMARY = 223, ITS_PRIZES = 225;

        public static void Apply(MendedFile file)
        {
            if (file.Is("tensil"))
            {
                TellOfBerries(file);
            }
            else if (file.Is("mburger"))
            {
                PutPrizesAway(file);
            }
            else if (file.Is("sewagic1a"))
            {
                NamePrizes(file);
            }
        }

        // The same entry ends both, and tells of a berry also after a drink.
        private static void TellOfBerries(MendedFile file)
        {
            SwitchEntry end = file.Switch(WATER, ITS_END);
            CommandKind[] message = { CommandKind.Set, CommandKind.SetText, CommandKind.Gosub };
            if (end != null && end.Commands.Skip(1).Take(message.Length).Select(one => one.Kind).SequenceEqual(message))
            {
                SwitchCommand told = If(
                    Is(AT_THE_WATER, Operator.Equal, 2), end.Commands.Skip(1).Take(message.Length).ToArray());
                file.Put(WATER, ITS_END, end.Commands.Take(1).Append(told)
                    .Concat(end.Commands.Skip(1 + message.Length)).ToArray());
            }
        }

        // Each prize of this time is to be one of before. All thirteen questions write the first one.
        private static void PutPrizesAway(MendedFile file) => file.Change(BURGERS, PRIZES_FOUND, one =>
        {
            if (one.Kind != CommandKind.If || !(one.Expression is Sum sum) || !(sum.Left is NumberName asked)
                || !asked.Name.Trim().StartsWith(FOUND, System.StringComparison.OrdinalIgnoreCase))
            {
                return Just(one);
            }

            return Just(If(one.Expression, one.Held.Select(held =>
                held.Kind == CommandKind.Set ? held.With(asked.Name.Trim(), held.Expression) : held).ToArray()));
        });

        private static void NamePrizes(MendedFile file)
        {
            SwitchEntry prizes = file.Switch(CRATE_GAME, ITS_PRIZES);
            WindowEntry summary = file.Window(CRATE_GAME, ITS_SUMMARY);
            if (prizes == null || summary == null)
            {
                return;
            }

            file.Change(CRATE_GAME, ITS_PRIZES, one => Just(one.WithRows(Named)));

            // It says that something was received also when nothing was.
            foreach (WindowPrint print in summary.Prints.Where(
                one => one.Text?.Condition.Compares(PRIZE_GIVEN, Operator.More, 0) == true))
            {
                print.Text = new WindowText(
                    Both(print.Text.Condition, Is(CRATES, Operator.More, 0)), print.Text.Text, print.Text.Values);
            }
        }

        // The commands that hang on one condition: their gifts are told, whatever they said.
        private static IEnumerable<SwitchCommand> Named(IList<SwitchCommand> row)
        {
            string gifts = Gifts.In(row);
            return gifts == null
                ? row : row.Where(one => !one.Sets(PRIZE)).Append(SetText(PRIZE, gifts));
        }
    }
}
