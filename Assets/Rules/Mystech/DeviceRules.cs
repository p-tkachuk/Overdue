using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>Answers what is asked about devices, and puts bugs in and takes them out.</summary>
    internal sealed class DeviceRules : IDevices
    {
        private readonly BugFacts facts;
        private readonly PartyDevices devices;

        public DeviceRules(BugFacts facts, PartyDevices devices)
        {
            this.facts = facts;
            this.devices = devices;
        }

        public Device Look(Thing thing) => devices.Look(thing);

        public bool IsFixed(Thing thing) => devices.IsFixed(thing);

        public IReadOnlyList<Thing> ForBench(Party party) => PartyDevices.ThingsOf(party)
            .Where(thing => devices.IsDevice(thing) && !devices.IsFixed(thing)).ToArray();

        public Thing HolderOf(Party party, BoxedBug bug) => devices.HolderOf(party, bug);

        public Seating CanPut(Thing device, Seat seat, BoxedBug bug) =>
            devices.Open(device) is Inside inside ? CanPut(inside, seat, bug) : Seating.NoDevice;

        public Seating Put(Story story, Thing device, Seat seat, BoxedBug bug)
        {
            Seating answer = CanPut(device, seat, bug);
            if (answer != Seating.Done)
            {
                return answer;
            }

            Inside inside = devices.Open(device);
            int place = Inside.PlaceOf(seat);
            int before = inside.PlaceOf(bug);
            if (place == before)
            {
                return answer;
            }

            if (before == Inside.NOWHERE)
            {
                Free(story, bug);
            }
            else
            {
                inside[before] = null;
            }

            inside[place] = bug.Bug;
            KeepCovered(story, device, inside);
            bug.Device = inside.Number;
            return answer;
        }

        public void TakeOut(Story story, Thing device, Seat seat)
        {
            int place = Inside.PlaceOf(seat);
            if (devices.Open(device) is Inside inside && inside[place] != null)
            {
                inside[place] = null;
                KeepCovered(story, device, inside);
            }
        }

        public bool Free(Story story, BoxedBug bug)
        {
            Thing holder = devices.HolderOf(story.Party, bug);
            if (holder == null)
            {
                return false;
            }

            Inside inside = devices.Open(holder);
            inside[inside.PlaceOf(bug)] = null;
            KeepCovered(story, holder, inside);
            return true;
        }

        public void Empty(Story story, Thing device)
        {
            if (devices.Open(device) is Inside inside)
            {
                for (int place = 0; place < Inside.PLACES; place++)
                {
                    inside[place] = null;
                }

                devices.Keep(story, device, inside);
            }
        }

        public void SetOpen(Story story, Thing device, int row, int column, bool isOpen)
        {
            int slot = row * Device.COLUMNS + column;
            if (devices.Open(device) is Inside inside && inside.IsOpen(slot) != isOpen)
            {
                inside.SetOpen(slot, isOpen);
                KeepCovered(story, device, inside);
            }
        }

        public void AddInsides(Story story)
        {
            foreach (Thing thing in PartyDevices.ThingsOf(story.Party))
            {
                if (devices.Open(thing) is Inside inside && inside.Number == 0)
                {
                    devices.Keep(story, thing, inside);
                }
            }

            foreach (BoxedBug bug in PartyDevices.BugsOf(story.Bugs))
            {
                if (facts.Exist && devices.HolderOf(story.Party, bug) == null)
                {
                    bug.Device = 0;
                }
            }
        }

        /// <summary>Makes another bug of one in the box, which stays on its seat.</summary>
        /// <param name="changed">What it becomes, of the same kind.</param>
        public void Change(Story story, BoxedBug bug, Bug changed)
        {
            Thing holder = devices.HolderOf(story.Party, bug);
            Inside inside = devices.Open(holder);
            if (inside != null)
            {
                inside[inside.PlaceOf(bug)] = changed;
            }

            bug.Bug = changed;
            if (inside != null)
            {
                KeepCovered(story, holder, inside);
            }
        }

        private Seating CanPut(Inside inside, Seat seat, BoxedBug bug)
        {
            // The place that it leaves does not count.
            int before = inside.PlaceOf(bug);
            if (Inside.PlaceOf(seat) == before)
            {
                return Seating.Done;
            }

            if (!seat.IsNode)
            {
                return inside.IsOpen(seat.Row * Device.COLUMNS + seat.Column) ? Seating.Done : Seating.Closed;
            }

            return !inside.Covers(seat.Node, before) ? Seating.NotCovered
                : inside.HasOnNode(facts.Kinds[bug.Bug.Kind].Opposite, seat.Node, before) ? Seating.Opposed
                : Seating.Done;
        }

        private void KeepCovered(Story story, Thing device, Inside inside)
        {
            inside.DropUncovered();
            devices.Keep(story, device, inside);
        }
    }
}
