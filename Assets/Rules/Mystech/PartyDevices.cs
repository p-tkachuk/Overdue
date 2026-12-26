using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>
    /// The devices among a party's things: finds them, opens them, and keeps what was changed inside.
    /// </summary>
    internal sealed class PartyDevices
    {
        private const string TYPE = "type";
        private const string DEVICE = "mystech";
        private const string IS_FIXED = "hardcoded";

        private readonly BugFacts facts;
        private readonly IGameRecords records;
        private readonly NewInside fresh;
        private readonly DeviceFigures figures;

        public PartyDevices(BugFacts facts, IGameRecords records)
        {
            this.facts = facts;
            this.records = records;
            fresh = new NewInside(facts);
            figures = new DeviceFigures(facts);
        }

        /// <summary>All things of a party: those carried, those the members wear, and those of the others.</summary>
        public static IEnumerable<Thing> ThingsOf(Party party)
        {
            foreach (Thing thing in party.Things)
            {
                yield return thing;
            }

            foreach (Member member in party.Everybody)
            {
                foreach (Thing thing in member.Worn)
                {
                    yield return thing;
                }
            }
        }

        /// <summary>Without the tables nothing is a device.</summary>
        /// <param name="thing">Null for none.</param>
        public bool IsDevice(Thing thing) => RecordOf(thing) != null;

        public bool IsFixed(Thing thing) => RecordOf(thing)?.Whole(IS_FIXED) > 0;

        /// <summary>What is inside a device; for a new one, what its record says.</summary>
        /// <returns>Null for what is no device.</returns>
        public Inside Open(Thing thing) => RecordOf(thing) is GameRecord record
            ? SavedInside.Read(thing.Find(OwnValue.INSIDE)) ?? fresh.Of(record) : null;

        public Device Look(Thing thing) => Open(thing) is Inside inside ? figures.Of(inside) : null;

        /// <summary>
        /// Gives a device what is inside it now, and a number if it has none. The bugs of the box that named it and do
        /// not sit there any more are free.
        /// </summary>
        public void Keep(Story story, Thing device, Inside inside)
        {
            if (inside.Number == 0)
            {
                inside.Number = NewNumber(story);
            }

            device.Set(SavedInside.Write(inside, figures.Of(inside), facts));
            foreach (BoxedBug bug in BugsOf(story.Bugs))
            {
                if (bug.Device == inside.Number && inside.PlaceOf(bug) == Inside.NOWHERE)
                {
                    bug.Device = 0;
                }
            }
        }

        /// <summary>The device in which a bug sits; null for a free one.</summary>
        public Thing HolderOf(Party party, BoxedBug bug)
        {
            if (bug.Device == 0)
            {
                return null;
            }

            foreach (Thing thing in ThingsOf(party))
            {
                if (IsNamed(thing, bug.Device) && Open(thing) is Inside inside
                    && inside.PlaceOf(bug) != Inside.NOWHERE)
                {
                    return thing;
                }
            }

            return null;
        }

        /// <summary>All bugs of a box, whatever their kind.</summary>
        public static IEnumerable<BoxedBug> BugsOf(BugBox box) => Enumerable.Range(0, Bug.KINDS).SelectMany(box.Of);

        // Quicker than to open each.
        private static bool IsNamed(Thing thing, int number)
        {
            for (int value = 0; value < thing.Own.Count; value++)
            {
                if (thing.Own[value].Whole == number && thing.Own[value].Kind == OwnKind.Bytes)
                {
                    return true;
                }
            }

            return false;
        }

        private GameRecord RecordOf(Thing thing) =>
            thing != null && facts.Exist && records.Find(thing.Name) is GameRecord record && record.Is(TYPE, DEVICE)
                ? record : null;

        // The lowest that no device of the party has and no bug names.
        private static int NewNumber(Story story)
        {
            var taken = new HashSet<int>(BugsOf(story.Bugs).Select(bug => bug.Device));
            taken.UnionWith(ThingsOf(story.Party).Select(one => one.Find(OwnValue.INSIDE)?.Whole ?? 0));
            int number = 1;
            while (taken.Contains(number))
            {
                number++;
            }

            return number;
        }
    }
}
