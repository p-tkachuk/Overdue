using System;
using System.Collections.Generic;
using System.Globalization;
using Overdue.Dialogs;
using Overdue.Levels;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Skills
{
    /// <summary>What the party gets with a thing that is picked up, and out of a chest.</summary>
    internal sealed class Contents
    {
        private const string DIFFICULTY = "anox_game_difficulty";
        private const string COUNT = "count";
        private const string TYPE = "type";
        private const string BUG = "bug";

        private readonly IDrops drops;
        private readonly IBugs bugs;
        private readonly Story story;
        private readonly IDialogsRun dialogs;

        public Contents(IDrops drops, IBugs bugs, Story story, IDialogsRun dialogs)
        {
            this.drops = drops;
            this.bugs = bugs;
            this.story = story;
            this.dialogs = dialogs;
        }

        /// <summary>Gives the party what is in a thing.</summary>
        /// <param name="record">The thing's own.</param>
        /// <returns>The lines that say what was found, from the lowest one up; none for an empty chest.</returns>
        public IReadOnlyList<string> Give(Entity thing, GameRecord record)
        {
            if (thing.Kind.Nature == Nature.Chest)
            {
                return GiveChest(record);
            }

            if (record.Text(TYPE).StartsWith(BUG, StringComparison.OrdinalIgnoreCase))
            {
                int? kind = bugs.KindOf(record.Name);
                if (kind != null)
                {
                    // One that the box does not take is lost.
                    bugs.Catch(story, kind.Value, (int)thing.Number(COUNT), 0f);
                }
            }
            else
            {
                drops.Give(story.Party, new Drop(0, new[] { new DroppedThings(record.Name) }));
            }

            return new[] { "Found " + record.Name };
        }

        private IReadOnlyList<string> GiveChest(GameRecord record)
        {
            double difficulty = dialogs.Number(DIFFICULTY);
            Drop given = drops.Draw(record, difficulty);
            Drop named = drops.Draw(record, difficulty);
            int money = given.Money + named.Money;
            drops.Give(story.Party, new Drop(money, given.Things));

            var lines = new List<string>();
            if (money > 0)
            {
                lines.Add(Written(money) + " bucks");
            }

            foreach (DroppedThings things in named.Things)
            {
                lines.Add(things.Count > 1 ? Written(things.Count) + " x " + things.Name : things.Name);
            }

            if (named.Things.Count > 0)
            {
                lines.Add("Found:");
            }

            return lines;
        }

        private static string Written(int number) => number.ToString(CultureInfo.InvariantCulture);
    }
}
