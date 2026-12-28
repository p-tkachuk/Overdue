using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Screens
{
    /// <summary>
    /// What the player does with bugs: he looks at one, takes it into his hand, puts it somewhere, feeds it or lets it
    /// go. Whatever he begins takes back the notice of what he did before.
    /// </summary>
    internal sealed class BenchHand
    {
        private readonly BenchState state;
        private readonly BenchControls controls;
        private readonly BenchPlaces places;
        private readonly BenchDevices bench;
        private readonly BenchWords words;
        private readonly BenchVoice voice;
        private readonly IDevices devices;
        private readonly IBugs bugs;
        private readonly Clock clock;

        public BenchHand(
            BenchState state, BenchControls controls, BenchPlaces places, BenchDevices bench, BenchWords words,
            BenchVoice voice, IDevices devices, IBugs bugs, Clock clock)
        {
            this.state = state;
            this.controls = controls;
            this.places = places;
            this.bench = bench;
            this.words = words;
            this.voice = voice;
            this.devices = devices;
            this.bugs = bugs;
            this.clock = clock;
        }

        /// <summary>
        /// Looks at a place of the box or at a seat: the bug there is chosen, in place of the one in his hand.
        /// </summary>
        public void Look(BenchSpot spot)
        {
            voice.TakeBack();
            BoxedBug bug = places.BugAt(spot);
            if (bug == null)
            {
                return;
            }

            LetGo();
            state.Chosen = bug;
            if (IsSlot(spot))
            {
                state.Watched = spot.Seat;
            }
        }

        /// <summary>
        /// Clicks on such a place: puts there what he has in his hand, or takes the bug that he looks at already.
        /// </summary>
        public void Click(BenchSpot spot)
        {
            if (state.Carried != null)
            {
                Drop(spot);
            }
            else if (state.Chosen != null && places.BugAt(spot) == state.Chosen)
            {
                voice.TakeBack();
                PickUp(state.Chosen);
            }
            else
            {
                Look(spot);
            }
        }

        /// <summary>Puts there what he has in his hand. Not for an empty one.</summary>
        public void Drop(BenchSpot spot)
        {
            voice.TakeBack();
            if (spot.Part == BenchPart.Box)
            {
                state.Carried = null;
                LookAtLeafAndBin();
            }
            else
            {
                Seat(spot);
            }
        }

        /// <summary>
        /// Takes the bug out of a slot at once, whatever he has in his hand. That one stays where it is. Without a bug
        /// in the slot nothing happens.
        /// </summary>
        public void Pull(BenchSpot slot)
        {
            Look(slot);
            BoxedBug bug = places.BugAt(slot);
            if (bug != null)
            {
                PickUp(bug);
            }
        }

        /// <summary>He has no bug in his hand any more, and looks at none. The bug stays in the box.</summary>
        public void LetGo()
        {
            state.Carried = null;
            state.Chosen = null;
            LookAtLeafAndBin();
        }

        /// <summary>Gives the bug in his hand a petal.</summary>
        public void Feed()
        {
            BoxedBug bug = state.Carried;
            if (bug == null || controls.Leaf.IsDim)
            {
                return;
            }

            voice.TakeBack();
            var row = state.Story.Bugs.Of(bug.Bug.Kind);
            int number = row.IndexOf(bug);
            Feeding answer = bugs.Feed(state.Story, bug);
            if (answer != Feeding.Fed)
            {
                voice.Say(words.Of(
                    answer == Feeding.LikeAnother ? "BugWouldNotBeUnique" : "YouDontHaveAnyLifeflowerPetals"));
                voice.Failure();
                return;
            }

            voice.Say(words.Of("BugGrew"));
            voice.Eat();
            bench.LeadTo(places.BoxPlaceOf(bug));

            // By the place that it had: the box may have put another bug there by now, and players know the leaf so.
            bool isFull = number >= 0 && number < row.Count && row[number].Bug.Size >= Bug.NODES;
            SetDim(controls.Leaf, isFull || state.Story.Bugs.Petals <= 0);
        }

        /// <summary>Lets the bug in his hand go for good.</summary>
        public void Release()
        {
            BoxedBug bug = state.Carried;
            if (bug == null || controls.Bin.IsDim)
            {
                return;
            }

            voice.TakeBack();
            Control place = places.BoxPlaceOf(bug);
            bugs.Release(state.Story, bug);
            voice.Say(words.Of("Released", bug));
            LetGo();
            bench.LeadTo(place);
        }

        private static bool IsSlot(BenchSpot spot) => spot.Part == BenchPart.Device && !spot.Seat.IsNode;

        private void PickUp(BoxedBug bug)
        {
            bool isFromSlot = IsInSlot(bug);
            bool wasSeated = devices.Free(state.Story, bug);
            state.Carried = bug;
            state.Chosen = bug;
            LookAtLeafAndBin();
            if (isFromSlot)
            {
                bench.WatchFirst();
            }

            if (wasSeated)
            {
                bench.LeadTo(places.BoxPlaceOf(bug));
            }

            string where = wasSeated ? words.Of("RemovingItFromItsHost") : string.Empty;
            voice.Say(words.Of("PickedUp", bug) + where + ".");
        }

        // Puts the bug in his hand on a seat. One that was there before comes into his hand.
        private void Seat(BenchSpot spot)
        {
            BoxedBug bug = state.Carried, before = places.BugAt(spot);
            Seating answer = devices.Put(state.Story, state.Device, spot.Seat, bug);
            if (answer != Seating.Done)
            {
                voice.Say(words.Refusal(answer, bug));
                voice.Failure();
                return;
            }

            voice.Say(words.Of("PlacedInHost", bug));
            voice.Okay();
            state.Fill(spot.Seat, clock.RealNow);
            if (IsSlot(spot))
            {
                state.Watched = spot.Seat;
            }

            bench.LeadTo(places.BoxPlaceOf(IsSlot(spot) ? before : bug));
            if (before != null)
            {
                PickUp(before);
                return;
            }

            LetGo();
            if (!IsSlot(spot))
            {
                Look(spot);
            }
        }

        // Whether it sits in a slot of the device on the bench.
        private bool IsInSlot(BoxedBug bug)
        {
            Device inside = devices.Look(state.Device);
            for (int row = 0; row < Device.ROWS; row++)
            {
                for (int column = 0; column < Device.COLUMNS; column++)
                {
                    if (inside.Slot(row, column).Bug is Bug there && there.Equals(bug.Bug))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Whether they can do something for the bug in his hand.
        private void LookAtLeafAndBin()
        {
            BoxedBug bug = state.Carried;
            SetDim(controls.Leaf, bug == null || bug.Bug.Size >= Bug.NODES || state.Story.Bugs.Petals <= 0);
            SetDim(controls.Bin, bug == null || bug.Bug.Kind == Bug.WILD);
        }

        // The board leaves a dim control the keys.
        private void SetDim(Control control, bool isDim)
        {
            control.IsDim = isDim;
            if (isDim && state.Desk.Board.WithKeys == control)
            {
                state.Desk.Board.WithKeys = null;
            }
        }
    }
}
