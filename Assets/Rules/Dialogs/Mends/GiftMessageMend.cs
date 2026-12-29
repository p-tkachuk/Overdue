using System.Collections.Generic;
using System.Linq;
using static Overdue.Dialogs.Written;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Has the game's own message tell of what the party gets where nothing tells it. What gives something in a shop or
    /// a small game, puts it on at once or leaves the level, also by a scene, is not among these entries.
    /// </summary>
    internal static class GiftMessageMend
    {
        // The bank of our entries, in which the game has none, and where the entry of a scene stands in its line.
        private const int OURS = 9990;
        private const string PLAYS = "playscene";
        private const string THEN = " 0 ";

        private static readonly string[] NOTHING = { };

        // The entries that give something without a word, by their files, each with its bank and its number in it.
        private static readonly IReadOnlyDictionary<string, (int Bank, int Number)[]> UNTOLD =
            new Dictionary<string, (int, int)[]>(System.StringComparer.OrdinalIgnoreCase)
            {
                ["bricksc"] = new[] { (127121, 37) },
                ["bricksd"] = new[] { (9, 3240), (127122, 31) },
                ["chamber"] = new[] { (139966, 15) },
                ["crevice"] = new[] { (100331, 19) },
                ["hephtower1"] = new[] { (5002, 20) },
                ["hovel"] = new[] { (13, 6051) },
                ["kraptonjail"] = new[] { (152407, 17) },
                ["limbus"] = new[] { (192560, 56), (192560, 62) },
                ["mmuseum"] = new[] { (175935, 7) },
                ["redlight"] = new[] { (116869, 3), (57, 1910), (57, 1911), (57, 1912), (57, 1913) },
                ["scommons"] = new[] { (197429, 1), (197429, 35) },
                ["senderss"] = new[] { (179093, 156) },
                ["starport"] = new[] { (160723, 17), (160723, 18), (160723, 126) },
                ["tenements"] = new[] { (104525, 80) },
                ["tensil"] = new[]
                {
                    (89, 1510), (89, 1511), (89, 1512), (89, 1513), (89, 1514), (89, 1560), (89, 1561), (89, 1563),
                    (89, 1564), (89, 1610), (89, 1611), (89, 1612), (89, 1613), (89, 1614), (177433, 86),
                },
                ["tours"] = new[] { (18, 101) },
                ["tours2"] = new[] { (120503, 13) },
                ["votowne"] = new[] { (63, 1109) },
            };

        public static void Apply(MendedFile file)
        {
            if (!UNTOLD.TryGetValue(file.Name, out (int Bank, int Number)[] entries))
            {
                return;
            }

            for (int index = 0; index < entries.Length; index++)
            {
                (int bank, int number) = entries[index];
                IList<SwitchCommand> row = file.Switch(bank, number)?.Commands;
                if (row == null)
                {
                    continue;
                }

                SwitchCommand scene = row.FirstOrDefault(one => one.Says(PLAYS));
                if (scene == null)
                {
                    // What hangs on a condition gives more of the same in places. Nobody is told twice of one thing.
                    string[] here = Gifts.ThingsIn(row);
                    file.Put(bank, number, Told(
                        row.Select(one => one.WithRows(held => Told(held, here))).ToList(), NOTHING).ToArray());
                }
                else if (scene.Word(2).Length == 0 && Gifts.In(row) is string gifts)
                {
                    // Over the scene nobody would see it.
                    file.Put(OURS, index + 1, Message(gifts));
                    file.Put(bank, number, row.Select(
                        one => one == scene ? Line($"{one.Text}{THEN}{OURS}:{index + 1}") : one).ToArray());
                }
            }
        }

        // The message comes behind the last gift of the row that it tells of.
        private static IEnumerable<SwitchCommand> Told(IList<SwitchCommand> row, string[] toldBefore)
        {
            SwitchCommand[] untold = row.Where(one => IsUntold(one, toldBefore)).ToArray();
            string gifts = Gifts.In(untold);
            if (gifts == null)
            {
                return row;
            }

            int last = row.IndexOf(untold.Last());
            return row.Take(last + 1).Concat(Message(gifts)).Concat(row.Skip(last + 1));
        }

        private static bool IsUntold(SwitchCommand command, string[] toldBefore) =>
            command.Gift()?.Thing is string thing
            && !toldBefore.Contains(thing, System.StringComparer.OrdinalIgnoreCase);
    }
}
