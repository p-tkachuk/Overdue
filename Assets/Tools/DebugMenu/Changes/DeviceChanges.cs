using System.Collections.Generic;
using System.Linq;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>A MysTech device of the party.</summary>
    internal sealed class OwnedDevice
    {
        public OwnedDevice(Thing thing, Member wearer, bool isFixed)
        {
            Thing = thing;
            Wearer = wearer;
            IsFixed = isFixed;
        }

        public Thing Thing { get; }

        /// <summary>Null for one that is carried.</summary>
        public Member Wearer { get; }

        /// <summary>Whether it came with bugs that stay in it.</summary>
        public bool IsFixed { get; }
    }

    /// <summary>The MysTech devices of the party, and what is inside them.</summary>
    internal sealed class DeviceChanges
    {
        // The least and the most times that a row can be used at once.
        private const int ONCE = 1, MOST_TIMES = 8;

        private const string STAYS = "This device came with its bugs, and they stay in it.";

        private readonly PlayedStory play;

        public DeviceChanges(PlayedStory play) => this.play = play;

        /// <summary>Why no MysTech can change now; null when it can.</summary>
        public string WhyFixed => play.Bugs.Kinds.Count == 0 ? "This copy of the game has no tables of MysTech."
            : play.IsInBattle ? "MysTech cannot change in a battle."
            : null;

        /// <summary>Those carried, then those worn; the ones that nobody can change come behind all others.</summary>
        public IReadOnlyList<OwnedDevice> All() =>
            play.Party.Things.Select(thing => (Thing: thing, Wearer: (Member)null))
                .Concat(play.Party.Everybody.SelectMany(
                    member => member.Worn.Select(thing => (Thing: thing, Wearer: member))))
                .Where(one => play.Devices.Look(one.Thing) != null)
                .Select(one => new OwnedDevice(one.Thing, one.Wearer, play.Devices.IsFixed(one.Thing)))
                .OrderBy(one => one.IsFixed).ToArray();

        /// <summary>How many slots are open and have a bug, and how many nodes do.</summary>
        public string Describe(Thing thing)
        {
            Device inside = play.Devices.Look(thing);
            DeviceSlot[] slots = Enumerable.Range(0, Device.ROWS * Device.COLUMNS)
                .Select(slot => inside.Slot(slot / Device.COLUMNS, slot % Device.COLUMNS)).ToArray();
            int open = slots.Count(slot => slot.IsOpen);
            int nodes = Enumerable.Range(0, Bug.NODES).Count(node => inside.OnNode(node) != null);
            return $"{slots.Count(slot => slot.Bug != null)} of {open} {(open == 1 ? "slot" : "slots")}, "
                + $"{nodes} of {Bug.NODES} nodes";
        }

        /// <summary>What a row does: the names of its weakest and its strongest spell, and what one use takes and gives.</summary>
        public string DescribeRow(Thing thing, int row)
        {
            Device inside = play.Devices.Look(thing);
            DeviceSlot[] slots =
                Enumerable.Range(0, Device.COLUMNS).Select(column => inside.Slot(row, column)).ToArray();
            if (slots.All(slot => slot.Bug == null))
            {
                return slots.Any(slot => slot.IsOpen) ? "No bug" : string.Empty;
            }

            Spell weakest = play.Spells.Look(inside, row, ONCE);
            Spell strongest = play.Spells.Look(inside, row, MOST_TIMES);
            if (weakest == null || strongest == null)
            {
                return string.Empty;
            }

            string names = weakest.Name == strongest.Name ? weakest.Name : $"{weakest.Name} to {strongest.Name}";
            return weakest.Strength == 0 ? "Puts nothing out: it needs bugs on the nodes that it covers"
                : $"{names}\n{weakest.Cost} NRG, output {weakest.Strength}";
        }

        /// <summary>Makes a new device, which the party carries.</summary>
        /// <param name="made">Null when there is none.</param>
        public string Add(GameRecord record, out Thing made)
        {
            made = null;
            if (WhyFixed is string reason)
            {
                return reason;
            }

            made = play.Goods.Make(record);
            return made == null ? $"There is no {record.Name}." : null;
        }

        /// <summary>Takes a device away for good, off whoever wears it. The box keeps its bugs.</summary>
        public string Remove(Thing thing)
        {
            if (WhyFixed is string reason)
            {
                return reason;
            }

            Member wearer = play.Party.Everybody.FirstOrDefault(member => member.Worn.Contains(thing));
            if (wearer != null)
            {
                play.Things.TakeOff(play.Party, wearer, thing);
            }

            play.Devices.Empty(play.Story, thing);
            play.Goods.TakeFrom(thing, thing.Count);
            return null;
        }

        /// <summary>Opens or closes a slot. A closed one has no bug.</summary>
        public string SetOpen(Thing thing, int row, int column, bool isOpen)
        {
            if (WhyNot(thing) is string reason)
            {
                return reason;
            }

            play.Devices.SetOpen(play.Story, thing, row, column, isOpen);
            return null;
        }

        public string OpenAll(Thing thing)
        {
            string problem = null;
            for (int slot = 0; slot < Device.ROWS * Device.COLUMNS; slot++)
            {
                problem ??= SetOpen(thing, slot / Device.COLUMNS, slot % Device.COLUMNS, true);
            }

            return problem;
        }

        /// <summary>Takes all bugs out of a device.</summary>
        public string Empty(Thing thing)
        {
            if (WhyNot(thing) is string reason)
            {
                return reason;
            }

            play.Devices.Empty(play.Story, thing);
            return null;
        }

        /// <summary>Moves a bug to a seat, from wherever it is.</summary>
        public string Put(Thing thing, Seat seat, BoxedBug bug) =>
            WhyNot(thing) ?? play.Devices.Put(play.Story, thing, seat, bug) switch
            {
                Seating.Done => null,
                Seating.Closed => "This slot is closed. Open it first.",
                Seating.NotCovered => "No bug in a slot covers this node. Put one there first.",
                Seating.Opposed => "A bug of the opposite kind is on another node.",
                _ => "This is no device.",
            };

        public string TakeOut(Thing thing, Seat seat)
        {
            if (WhyNot(thing) is string reason)
            {
                return reason;
            }

            play.Devices.TakeOut(play.Story, thing, seat);
            return null;
        }

        private string WhyNot(Thing thing) => WhyFixed ?? (play.Devices.IsFixed(thing) ? STAYS : null);
    }
}
