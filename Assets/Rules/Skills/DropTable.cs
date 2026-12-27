using System;
using System.Collections.Generic;
using Overdue.Chance;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Skills
{
    /// <summary>Draws what is in a chest and what a monster leaves behind.</summary>
    public sealed class DropTable : IDrops
    {
        // The word of a record that says what it drops.
        private const string DROPS = "battle_drop";

        // How hard the game can be.
        private const double EASY = 1.0;
        private const double USUAL = 2.0;
        private const double HARD = 3.0;

        // What there is less of when it is harder, what is there instead, and how likely that is.
        private const string BIG_SALVE = "healgrease complete";
        private const string TEAR = "timeminder tear";
        private const string INSTEAD = "healgrease plus";
        private const float SALVE_LOST_AS_USUAL = 0.5f;
        private const float SALVE_LOST_WHEN_HARD = 0.9f;
        private const float TEAR_LOST_WHEN_HARD = 0.5f;

        private readonly IGameRecords records;
        private readonly IThings things;
        private readonly Dice dice;

        public DropTable(IGameRecords records, IThings things, Dice dice)
        {
            this.records = records;
            this.things = things;
            this.dice = dice;
        }

        public Drop Draw(GameRecord record, double difficulty)
        {
            int money = 0;
            var drawn = new List<DroppedThings>();
            string text = record == null ? string.Empty : record.Text(DROPS);
            foreach (IReadOnlyList<DropPart> row in DropText.Rows(MakeHarder(text, difficulty)))
            {
                foreach (DropPart part in row)
                {
                    if (dice.Below(DropPart.CERTAIN) >= part.Percent)
                    {
                        continue;
                    }

                    if (part.IsMoney)
                    {
                        money += DrawAmount(part);
                    }
                    else
                    {
                        Add(drawn, records.Find(part.Name), DrawAmount(part));
                    }

                    break;
                }
            }

            return new Drop(money, drawn);
        }

        public void Give(Party party, Drop drop)
        {
            party.Money += drop.Money;
            foreach (DroppedThings dropped in drop.Things)
            {
                GameRecord record = records.Find(dropped.Name);
                if (record == null || !record.Has(DROPS))
                {
                    things.Give(party, dropped.Name, dropped.Count);
                    continue;
                }

                // An envelope, or a heap of notes: the party has what is in it, and not the thing.
                for (int count = 0; count < dropped.Count; count++)
                {
                    party.Money += Draw(record, EASY).Money;
                }
            }
        }

        private static void Add(List<DroppedThings> drawn, GameRecord record, int count)
        {
            if (record == null || count <= 0)
            {
                return;
            }

            int place = drawn.FindIndex(one => one.Name == record.Name);
            if (place < 0)
            {
                drawn.Add(new DroppedThings(record.Name, count));
            }
            else
            {
                drawn[place] = new DroppedThings(record.Name, drawn[place].Count + count);
            }
        }

        private int DrawAmount(DropPart part) =>
            part.End > part.Least ? part.Least + dice.Below(part.End - part.Least) : part.Least;

        private string MakeHarder(string text, double difficulty)
        {
            if (difficulty == USUAL)
            {
                return Lose(text, BIG_SALVE, SALVE_LOST_AS_USUAL);
            }

            return difficulty == HARD
                ? Lose(Lose(text, BIG_SALVE, SALVE_LOST_WHEN_HARD), TEAR, TEAR_LOST_WHEN_HARD) : text;
        }

        // Only the first one of the text can go.
        private string Lose(string text, string name, float chance)
        {
            int at = text.IndexOf(name, StringComparison.OrdinalIgnoreCase);
            return at >= 0 && dice.Share() < chance
                ? text.Substring(0, at) + INSTEAD + text.Substring(at + name.Length) : text;
        }
    }
}
