using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>What the things of the game's data are, as the menu sorts them.</summary>
    internal enum Category
    {
        All,
        Items,
        KeyItems,
        Weapons,
        Shields,
        Auxiliary,
        Devices,
    }

    /// <summary>The party's money and the things that it carries.</summary>
    internal sealed class GoodsChanges
    {
        /// <summary>How many of one thing the menu gives. The game has no such end.</summary>
        public const int MOST_OF_ONE = 999;

        private const string TYPE = "type", DESCRIPTION = "desc", EFFECT = "effect";

        private readonly PlayedStory play;

        public GoodsChanges(PlayedStory play)
        {
            this.play = play;
            Everything = play.Records.All.Where(record => CategoryOf(record) != null)
                .OrderBy(ShownName, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        /// <summary>All of the game's data that a party can carry, by the names that the player sees.</summary>
        public IReadOnlyList<GameRecord> Everything { get; }

        /// <summary>Those of a category whose name or text has these words.</summary>
        public IReadOnlyList<GameRecord> Find(Category category, string words) => Everything
            .Where(record => (category == Category.All || CategoryOf(record) == category) && Says(record, null, words))
            .ToArray();

        /// <summary>Whether the name or the text of a thing has these words, whatever their case. No words are in all.</summary>
        /// <param name="thing">The one carried, which can have a name of its own; null for none in particular.</param>
        public bool Says(GameRecord record, Thing thing, string words)
        {
            words = words.Trim();
            string shown = thing == null ? ShownName(record) : play.Things.ShownName(thing);
            return new[] { shown, record?.Name ?? string.Empty, record?.Text(DESCRIPTION) ?? string.Empty }
                .Any(text => text.IndexOf(words, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        public string ShownName(GameRecord record) => play.Things.ShownName(new Thing(record.Name));

        /// <summary>What a thing is for: its text, and its effects as the data writes them.</summary>
        public static string Describe(GameRecord record)
        {
            if (record == null)
            {
                return "The game's data does not have it.";
            }

            string text = record.Text(DESCRIPTION);
            string effects = record.Text(EFFECT).Trim(';').Replace(";", ", ").Replace('_', ' ').Replace('=', ' ');
            return text.Length > 0 && effects.Length > 0 ? $"{text} ({effects})" : text + effects;
        }

        public string SetMoney(long amount)
        {
            play.Party.Money = PlayedStory.Between(amount, 0, Party.MOST_MONEY);
            return null;
        }

        /// <summary>Gives the party so many of a thing, or fewer when that would be too many.</summary>
        public string Give(GameRecord record, int count)
        {
            int more = Math.Min(count, MOST_OF_ONE - play.Party.Count(record.Name));
            if (more <= 0)
            {
                return $"The menu gives no more than {MOST_OF_ONE} of one thing.";
            }

            bool isGiven = play.Things.Give(play.Party, record.Name, more);
            CountPetals(record.Name);
            return isGiven ? null : $"There is no {record.Name}.";
        }

        /// <summary>Gives the party a thing.</summary>
        /// <returns>What it carries now of it; the new one itself when it is a device. Null when there is none.</returns>
        public Thing Make(GameRecord record)
        {
            // What has values of its own is not put to others, and a new thing has none.
            return play.Things.Give(play.Party, record.Name)
                ? play.Party.Things.Last(one => PlayedStory.IsSame(one.Name, record.Name) && one.Own.Count == 0) : null;
        }

        /// <summary>Takes some of the things of one entry, or all when there are fewer.</summary>
        public string Take(Thing carried, int count)
        {
            if (play.Devices.Look(carried) != null)
            {
                return play.Bench.Remove(carried);
            }

            TakeFrom(carried, count);
            CountPetals(carried.Name);
            return null;
        }

        /// <summary>Takes one of the party's things and no other, also where there are several entries of its name.</summary>
        public void TakeFrom(Thing carried, int count)
        {
            // The rules take the first one of a name.
            count = Math.Min(count, carried.Count);
            if (play.Party.Carried(carried.Name) == carried && count > 0)
            {
                play.Things.Take(play.Party, carried.Name, count);
                return;
            }

            carried.Count -= count;
            if (carried.Count <= 0)
            {
                play.Party.Things.Remove(carried);
            }
        }

        /// <summary>Gives or takes petals until the party has so many.</summary>
        public string SetPetals(long wanted)
        {
            int more = PlayedStory.Between(wanted, 0, MOST_OF_ONE) - play.Party.Count(BugBox.PETAL);
            bool isDone = more <= 0 || play.Things.Give(play.Party, BugBox.PETAL, more);
            play.Things.Take(play.Party, BugBox.PETAL, Math.Max(0, -more));
            CountPetals(BugBox.PETAL);
            return isDone ? null : "The game's data has no petals.";
        }

        // The box has their number too, and both have to agree.
        private void CountPetals(string name)
        {
            if (PlayedStory.IsSame(name, BugBox.PETAL))
            {
                play.Story.Bugs.Petals = play.Party.Count(BugBox.PETAL);
            }
        }

        private static Category? CategoryOf(GameRecord record) => record.Text(TYPE).ToLowerInvariant() switch
        {
            "item" => Category.Items,
            "special" => Category.KeyItems,
            "weapon" => Category.Weapons,
            "shield" => Category.Shields,
            "aux" => Category.Auxiliary,
            "mystech" => Category.Devices,
            _ => null,
        };
    }
}
