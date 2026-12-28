using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>What the line of help says of each control, by what the player has in his hand.</summary>
    internal sealed class BenchHelp
    {
        private const string CHOOSE = "SelectBugHelp", PICK_UP = "SelectAgainToPickUp";

        private readonly BenchState state;
        private readonly BenchControls controls;
        private readonly BenchPlaces places;
        private readonly BenchWords words;
        private readonly IDevices devices;

        public BenchHelp(
            BenchState state, BenchControls controls, BenchPlaces places, BenchWords words, IDevices devices)
        {
            this.state = state;
            this.controls = controls;
            this.places = places;
            this.words = words;
            this.devices = devices;
        }

        /// <summary>Gives every control the help that fits now.</summary>
        public void Update()
        {
            controls.Field.Help = words.Of("NameTheCurrentHost");
            controls.Clear.Help = words.Of("RemoveAllBugsFromThisHost");
            controls.Next.Help = words.Of("NextHostHelp");
            controls.Previous.Help = words.Of("PreviousHostHelp");

            BoxedBug bug = state.Carried;
            controls.Leaf.Help = bug != null ? words.Of("FeedThisALifeflowerPetal", bug) : words.Of("FeedBugsHere");
            controls.Bin.Help =
                bug != null ? words.Of("ReleaseThis", bug) : words.Of("PlaceBugsHereToReleaseThem");

            Control chosen = places.BoxPlaceOf(state.Chosen);
            string inBox = bug != null ? words.Of("PutThisBackInTheBox", bug) : words.Of(CHOOSE);
            Device inside = devices.Look(state.Device);
            foreach (var place in controls.Spots)
            {
                if (place.Value.Part == BenchPart.Box)
                {
                    place.Key.Help = bug == null && place.Key == chosen ? words.Of(PICK_UP, state.Chosen) : inBox;
                }
                else if (place.Value.Part == BenchPart.Device)
                {
                    Seat seat = place.Value.Seat;
                    place.Key.Help = bug != null ? OfSeat(seat, bug) : OfSeat(inside.At(seat));
                }
            }
        }

        // Whether the bug in his hand can be put there.
        private string OfSeat(Seat seat, BoxedBug bug)
        {
            if (!seat.IsNode)
            {
                return words.Of("PlaceOnFunctionNode", bug);
            }

            Seating answer = devices.CanPut(state.Device, seat, bug);
            return answer == Seating.Done ? words.Of("PlaceThisOnThisInfoNode", bug) : words.Refusal(answer, bug);
        }

        // With an empty hand: whether there is a bug to look at or to take.
        private string OfSeat(Bug? there) => there == null ? null
            : state.Chosen != null && there.Value.Equals(state.Chosen.Bug) ? words.Of(PICK_UP, state.Chosen)
            : words.Of(CHOOSE);
    }
}
