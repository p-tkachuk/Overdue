using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>What the party carries at the left, with its money, and all that the game has to give at the right.</summary>
    internal sealed class InventoryPage : DebugPage
    {
        private const float COLUMN = 810f;
        private const float INNER = COLUMN - 2f * PAD;
        private const float PURSE_HEIGHT = 84f;
        private const float CARRIED_TOP = PURSE_HEIGHT + 12f;
        private const int MANY = 10;

        private static readonly (string Label, float Width, Category Category)[] CHIPS =
        {
            ("All", 60f, Category.All), ("Items", 80f, Category.Items), ("Key items", 100f, Category.KeyItems),
            ("Weapons", 100f, Category.Weapons), ("Shields", 90f, Category.Shields),
            ("Belts & trinkets", 150f, Category.Auxiliary), ("MysTech", 95f, Category.Devices),
        };

        private static readonly int[] MONEY_STEPS = { 100, 1000, 10000 };

        private readonly InputField money;
        private readonly Text carriedHeading;
        private readonly InputField carriedSearch;
        private readonly ItemList carriedList;
        private readonly InputField search;
        private readonly ItemList list;
        private readonly DebugButton[] chips;

        private IReadOnlyList<Thing> carried;
        private IReadOnlyList<GameRecord> found;
        private Category category;

        // Whether the list at the right is of another search than it shows, and begins at its top.
        private bool isNewSearch;

        public InventoryPage(DebugDesk desk, DebugKit kit, RectTransform root)
            : base(desk, kit, root)
        {
            money = BuildPurse(kit.Panel(root, 0f, 0f, COLUMN, PURSE_HEIGHT, PANEL));

            RectTransform left = kit.Panel(root, 0f, CARRIED_TOP, COLUMN, HEIGHT - CARRIED_TOP, PANEL);
            carriedHeading = kit.Heading(left, string.Empty, PAD, 10f, 300f);
            carriedSearch = kit.Field(
                left, PAD, 36f, INNER, "Search what is carried", "Shows only what has these words.",
                _ => Desk.Invalidate(), false);
            carriedList = new ItemList(
                kit, left, PAD, 82f, INNER, HEIGHT - CARRIED_TOP - 82f - PAD, 80f, string.Empty, _ => { },
                ("−", 32f, true, "One fewer. The last one goes only with the cross.", at => Change(at, -1)),
                ("+", 32f, true, "One more.", at => Change(at, 1)),
                ("×", 32f, false, "Takes it away, all of it.", Drop));

            RectTransform right = kit.Panel(root, WIDTH - COLUMN, 0f, COLUMN, HEIGHT, PANEL);
            kit.Heading(right, "EVERYTHING IN THE GAME", PAD, 10f, 400f);
            chips = new DebugButton[CHIPS.Length];
            float next = PAD;
            for (int index = 0; index < CHIPS.Length; index++)
            {
                (string label, float width, Category shown) = CHIPS[index];
                chips[index] = kit.Button(right, label, next, 36f, width, "Shows only these.", () => Choose(shown), size: 15);
                next += width + 8f;
            }

            search = kit.Field(
                right, PAD, 82f, INNER, "Search by name or by what it does",
                "Shows only what has these words in its name or its text.", _ => ShowFromTop(), false);
            list = new ItemList(
                kit, right, PAD, 128f, INNER, HEIGHT - 128f - PAD, 80f, "Click to give one.", at => Give(at, 1),
                ($"+{MANY}", 50f, false, "Gives ten.", at => Give(at, MANY)));
        }

        public override void Begin()
        {
            carriedSearch.SetTextWithoutNotify(string.Empty);
            search.SetTextWithoutNotify(string.Empty);
            category = Category.All;
            isNewSearch = true;
        }

        public override void Refresh()
        {
            if (!money.isFocused)
            {
                money.SetTextWithoutNotify(NumberRow.Written(Play.Party.Money));
            }

            ShowCarried();
            found = Play.Goods.Find(category, search.text);
            list.Set(found.Select(record =>
            {
                int held = Play.Party.Count(record.Name);
                return new ItemEntry
                {
                    Name = Play.Goods.ShownName(record), Detail = Play.Describe(new Thing(record.Name)),
                    Tag = held > 0 ? $"have {held}" : string.Empty,
                };
            }).ToArray(), !isNewSearch, "Nothing in the game matches.");
            isNewSearch = false;
            for (int index = 0; index < chips.Length; index++)
            {
                chips[index].IsChosen = CHIPS[index].Category == category;
            }
        }

        public override void Tick()
        {
            carriedList.Tick();
            list.Tick();
        }

        public override bool GoBack() => false;

        private InputField BuildPurse(Transform purse)
        {
            Kit.Heading(purse, "MONEY", PAD, 8f, 200f);
            InputField field = Kit.Field(
                purse, PAD, 34f, 220f, string.Empty,
                "The party's money. Type an amount, or +50 or -50 to add or take.", TypeMoney, true);
            float next = PAD + 232f;
            foreach (int step in MONEY_STEPS)
            {
                string amount = NumberRow.Written(step);
                Kit.Button(
                    purse, $"+{amount}", next, 34f, 104f, $"Adds {amount} to the party's money.",
                    () => SetMoney((long)Play.Party.Money + step));
                next += 112f;
            }

            Kit.Button(purse, "None", next, 34f, 90f, "Takes all of the party's money.", () => SetMoney(0));
            return field;
        }

        // The party's own list stays in its order.
        private void ShowCarried()
        {
            carried = Play.Party.Things
                .Where(thing => Play.Goods.Says(Play.Records.Find(thing.Name), thing, carriedSearch.text))
                .OrderBy(Play.Things.ShownName, System.StringComparer.OrdinalIgnoreCase).ToArray();
            int count = Play.Party.Things.Count;
            carriedHeading.text = $"CARRIED ({count})";
            carriedList.Set(carried.Select(thing => new ItemEntry
            {
                Name = Play.Things.ShownName(thing), Detail = Play.Describe(thing), Tag = $"× {thing.Count}",
            }).ToArray(), true, count == 0 ? "The party carries nothing." : "Nothing carried matches.");
        }

        private void Choose(Category shown)
        {
            category = shown;
            ShowFromTop();
        }

        private void ShowFromTop()
        {
            isNewSearch = true;
            Desk.Invalidate();
        }

        private void TypeMoney(string text)
        {
            if (NumberRow.TryRead(text, Play.Party.Money, out long wanted) && wanted != Play.Party.Money)
            {
                SetMoney(wanted);
            }

            money.SetTextWithoutNotify(NumberRow.Written(Play.Party.Money));
        }

        private void SetMoney(long amount)
        {
            string problem = Play.Goods.SetMoney(amount);
            Desk.Do(problem, $"The party has {NumberRow.Written(Play.Party.Money)}.");
        }

        private void Give(int at, int count)
        {
            GameRecord record = found[at];
            string problem = Play.Goods.Give(record, count);
            Desk.Do(problem, $"{Play.Goods.ShownName(record)}: the party carries {Play.Party.Count(record.Name)}.");
        }

        // Of a device there is one in each entry, so one more is a new entry, and there is none fewer.
        private void Change(int at, int by)
        {
            Thing thing = carried[at];
            GameRecord record = Play.Records.Find(thing.Name);
            string name = Play.Things.ShownName(thing);
            if (by < 0 && thing.Count <= 1)
            {
                return;
            }

            string problem = by < 0 ? Play.Goods.Take(thing, -by)
                : record != null ? Play.Goods.Give(record, by)
                : $"There is no {thing.Name}.";
            Desk.Do(problem, $"{name}: the party carries {Play.Party.Count(thing.Name)}.");
        }

        private void Drop(int at)
        {
            Thing thing = carried[at];
            string name = Play.Things.ShownName(thing);
            Desk.Do(Play.Goods.Take(thing, thing.Count), $"{name} is gone.");
        }
    }
}
