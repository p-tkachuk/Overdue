using System.Collections.Generic;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// Which bug is where. One that sits in a device has its place in the box all the same, so it can be at two places
    /// of the bench.
    /// </summary>
    internal sealed class BenchPlaces
    {
        private readonly BenchState state;
        private readonly BenchControls controls;
        private readonly IDevices devices;

        public BenchPlaces(BenchState state, BenchControls controls, IDevices devices)
        {
            this.state = state;
            this.controls = controls;
            this.devices = devices;
        }

        /// <summary>The bug at a place of the box or on a seat; null for none.</summary>
        public BoxedBug BugAt(BenchSpot spot)
        {
            if (spot.Part == BenchPart.Device)
            {
                return devices.Look(state.Device).At(spot.Seat) is Bug bug ? Find(bug) : null;
            }

            IList<BoxedBug> row = state.Story.Bugs.Of(spot.Kind);
            return spot.Number < row.Count ? row[spot.Number] : null;
        }

        /// <summary>The control of a bug's place in the box; null for no bug.</summary>
        public Control BoxPlaceOf(BoxedBug bug)
        {
            int number = bug == null ? -1 : state.Story.Bugs.Of(bug.Bug.Kind).IndexOf(bug);
            return number < 0 || number >= BugBox.PLACES ? null : controls.At(BenchSpot.InBox(bug.Bug.Kind, number));
        }

        // No two bugs of the box are alike, so it is known by what it is.
        private BoxedBug Find(Bug bug)
        {
            foreach (BoxedBug boxed in state.Story.Bugs.Of(bug.Kind))
            {
                if (boxed.Bug.Equals(bug))
                {
                    return boxed;
                }
            }

            return null;
        }
    }
}
