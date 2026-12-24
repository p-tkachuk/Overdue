using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>What a party carries.</summary>
    internal sealed class Goods
    {
        private readonly IGameRecords records;

        public Goods(IGameRecords records)
        {
            this.records = records;
        }

        /// <summary>Gives new things of a record.</summary>
        public void Give(Party party, GameRecord record, int count)
        {
            if (Slots.Of(record) != Slot.Mystech)
            {
                if (count > 0)
                {
                    Put(party, new Thing(record.Name, count));
                }

                return;
            }

            for (int number = 0; number < count; number++)
            {
                Put(party, new Thing(record.Name));
            }
        }

        /// <summary>
        /// Puts things to those of their name, or at the end when they are devices or have values of their own.
        /// </summary>
        public void Put(Party party, Thing things)
        {
            Thing alike = things.Own.Count > 0 || Slots.Of(records.Find(things.Name)) == Slot.Mystech
                ? null
                : party.Things.FirstOrDefault(one => one.Own.Count == 0 && IsOf(one, things.Name));
            if (alike == null)
            {
                party.Things.Add(things);
            }
            else
            {
                alike.Count = Limits.Sum(Math.Max(0, alike.Count), things.Count);
            }
        }

        /// <summary>Takes things of a name, from the first entry on.</summary>
        /// <returns>How many there were to take.</returns>
        public int Take(Party party, string name, int count)
        {
            int left = Math.Max(0, count);
            for (int index = 0; index < party.Things.Count && left > 0;)
            {
                Thing thing = party.Things[index];
                if (!IsOf(thing, name))
                {
                    index++;
                    continue;
                }

                int taken = Limits.Between(thing.Count, left);
                left -= taken;
                thing.Count -= taken;
                if (thing.Count > 0)
                {
                    index++;
                }
                else
                {
                    party.Things.RemoveAt(index);
                }
            }

            return Math.Max(0, count) - left;
        }

        /// <summary>Takes one of an entry, with the values that it has.</summary>
        public static Thing TakeOne(Party party, Thing carried)
        {
            if (carried.Count > 1)
            {
                carried.Count--;
                return carried.Copy(1);
            }

            party.Things.Remove(carried);
            return carried;
        }

        /// <summary>Whether there is still something of an entry of the party's.</summary>
        public static bool IsCarried(Party party, Thing thing) => thing.Count > 0 && party.Things.Contains(thing);

        /// <summary>Whether something of a name is carried.</summary>
        public static bool IsCarried(Party party, string name) =>
            party.Things.Any(one => one.Count > 0 && IsOf(one, name));

        public void Sort(Party party)
        {
            Thing[] sorted = Sorted(party.Things).ToArray();
            for (int index = 0; index < sorted.Length; index++)
            {
                party.Things[index] = sorted[index];
            }
        }

        /// <summary>
        /// Things by their shown names, as if these were written in capitals. Those of one shown name stay in their
        /// order.
        /// </summary>
        public IEnumerable<Thing> Sorted(IEnumerable<Thing> things) =>
            things.OrderBy(ShownName, StringComparer.OrdinalIgnoreCase);

        public string ShownName(Thing thing)
        {
            // The player can take the whole name away, and then there is none to see.
            string given = thing.Find(OwnValue.GIVEN_NAME)?.Text;
            if (given != null)
            {
                return given;
            }

            GameRecord record = records.Find(thing.Name);
            return record != null && record.Says(RecordWords.SHOWN_NAME)
                ? record.Text(RecordWords.SHOWN_NAME)
                : thing.Name;
        }

        private static bool IsOf(Thing thing, string name) =>
            string.Equals(thing.Name, name, StringComparison.OrdinalIgnoreCase);
    }
}
