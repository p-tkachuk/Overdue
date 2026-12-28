using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The devices that the player can work on, and the one of them that is on the bench: its name, its slots, and the
    /// one of these that he watches.
    /// </summary>
    internal sealed class BenchDevices
    {
        private readonly BenchState state;
        private readonly BenchControls controls;
        private readonly BenchPlaces places;
        private readonly BenchWays ways;
        private readonly BenchVoice voice;
        private readonly IDevices devices;
        private readonly IThings things;

        // As they were when the menu opened.
        private IReadOnlyList<Thing> all = Array.Empty<Thing>();
        private int current;

        public BenchDevices(
            BenchState state, BenchControls controls, BenchPlaces places, BenchVoice voice, IDevices devices,
            IThings things)
        {
            this.state = state;
            this.controls = controls;
            this.places = places;
            this.voice = voice;
            this.devices = devices;
            this.things = things;
            ways = new BenchWays(controls);
        }

        public bool HasAny => all.Count > 0;

        /// <summary>A menu opens. The first device that does something comes first.</summary>
        public void Open()
        {
            all = devices.ForBench(state.Story.Party).ToArray();
            current = 0;
            for (int at = all.Count - 1; at >= 0; at--)
            {
                current = FirstFilled(devices.Look(all[at])) != null ? at : current;
            }

            state.Device = HasAny ? all[current] : null;
            controls.Next.IsDim = controls.Previous.IsDim = all.Count < 2;
        }

        /// <summary>Puts the device on the bench, also when it is there already.</summary>
        public void Place()
        {
            controls.Field.Text = things.ShownName(state.Device);
            controls.Field.Mark = 0;
            controls.Field.First = 0;
            Device inside = devices.Look(state.Device);
            for (int row = 0; row < Device.ROWS; row++)
            {
                controls.Spread(row, BenchWays.OpenIn(inside, row));
            }

            WatchFirst();
            LeadTo(places.BoxPlaceOf(state.Chosen));
        }

        /// <summary>Another device comes on the bench.</summary>
        /// <param name="step">1 for the next one, -1 for the one before.</param>
        public void Turn(int step)
        {
            voice.Select();
            current = (current + step + all.Count) % all.Count;
            state.Device = all[current];
            Place();
        }

        /// <summary>The device gets the name that stands in the field.</summary>
        public void TakeName() => state.Device.Set(new OwnValue(OwnValue.GIVEN_NAME, controls.Field.Text));

        /// <summary>Takes all bugs out of the device.</summary>
        public void Empty()
        {
            devices.Empty(state.Story, state.Device);
            voice.Eat();
            if (state.Watched is Seat seat && devices.Look(state.Device).At(seat) == null)
            {
                state.Watched = null;
            }

            LeadTo(places.BoxPlaceOf(state.Chosen));
        }

        /// <summary>
        /// The player watches the first slot with a bug, column by column; none when no slot has one.
        /// </summary>
        public void WatchFirst() => state.Watched = FirstFilled(devices.Look(state.Device));

        /// <summary>
        /// Lays the ways between the slots. In a device with open ones in one row alone they lead out of it.
        /// </summary>
        /// <param name="outside">Where they lead then, until this is asked again; null for nowhere.</param>
        public void LeadTo(Control outside) => ways.Lay(devices.Look(state.Device), outside);

        private static Seat? FirstFilled(Device inside)
        {
            for (int column = 0; column < Device.COLUMNS; column++)
            {
                for (int row = 0; row < Device.ROWS; row++)
                {
                    if (inside.Slot(row, column).Bug != null)
                    {
                        return Seat.InSlot(row, column);
                    }
                }
            }

            return null;
        }
    }
}
