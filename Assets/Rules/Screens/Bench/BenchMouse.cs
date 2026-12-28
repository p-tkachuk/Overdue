using System;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>Where the player comes to with the pointer, and what he drags with it.</summary>
    internal sealed class BenchMouse
    {
        private const int LEFT_BUTTON = 1;

        private readonly BenchState state;
        private readonly BenchControls controls;
        private readonly BenchHand hand;
        private readonly Pointer pointer;

        // Where he was in the frame before.
        private Control pointedAt;
        private (int X, int Y) pixel;
        private bool wasDown;

        // On what the button went down, as long as a drag can begin there; null for nothing.
        private Control pressedOn;
        private bool isDragging;

        public BenchMouse(BenchState state, BenchControls controls, BenchHand hand, Pointer pointer)
        {
            this.state = state;
            this.controls = controls;
            this.hand = hand;
            this.pointer = pointer;
        }

        private bool IsDown => (pointer.Buttons & LEFT_BUTTON) != 0;

        private (int X, int Y) Pixel => ((int)MathF.Floor(pointer.Place.X), (int)MathF.Floor(pointer.Place.Y));

        /// <summary>
        /// The page is shown. Whatever he points at he comes to, and a button that is down already does not count.
        /// </summary>
        public void Begin()
        {
            pointedAt = null;
            pressedOn = null;
            isDragging = false;
            wasDown = IsDown;
            pixel = Pixel;
        }

        /// <summary>
        /// Sees whether he has come to something else than in the frame before. It counts once in a frame, and before
        /// everything else that he does there, so it is asked in front of each click.
        /// </summary>
        public void Come()
        {
            Control now = state.Desk.Board.PointedAt;
            if (now == pointedAt)
            {
                return;
            }

            bool wasOnSeat = controls.SpotOf(pointedAt)?.Part == BenchPart.Device;
            pointedAt = now;
            BenchSpot? spot = controls.SpotOf(now);
            bool isOnSeat = spot?.Part == BenchPart.Device;
            if (isOnSeat || wasOnSeat)
            {
                state.Entered = isOnSeat ? spot.Value.Seat : (Seat?)null;
            }

            // A slot has to be clicked on.
            bool isSeenAtOnce = spot?.Part == BenchPart.Box || isOnSeat && spot.Value.Seat.IsNode;
            if (state.Carried == null && isSeenAtOnce)
            {
                hand.Look(spot.Value);
            }
        }

        /// <summary>One frame, behind the clicks in it.</summary>
        public void Frame()
        {
            Come();
            bool isDown = IsDown;
            if (isDown && !wasDown)
            {
                pressedOn = pointedAt;
            }
            else if (isDown && !isDragging)
            {
                TryDrag();
            }
            else if (!isDown && wasDown)
            {
                LetButtonGo();
            }

            wasDown = isDown;
            pixel = Pixel;
        }

        // He can have left what the button went down on, but only in this frame.
        private void TryDrag()
        {
            if (pressedOn != null && Pixel != pixel)
            {
                isDragging = Pull();
            }

            if (pointedAt != pressedOn)
            {
                pressedOn = null;
            }
        }

        // From a place of the box and from a node the click has taken the bug already.
        private bool Pull()
        {
            BenchSpot? spot = controls.SpotOf(pressedOn);
            if (spot?.Part == BenchPart.Device && !spot.Value.Seat.IsNode)
            {
                hand.Pull(spot.Value);
            }

            return state.Carried != null && (spot?.Part == BenchPart.Device || spot?.Part == BenchPart.Box);
        }

        // His hand can be empty by now, as a key can have put the bug somewhere meanwhile. Then nothing is dropped.
        private void LetButtonGo()
        {
            bool isDropped = isDragging && state.Carried != null;
            pressedOn = null;
            isDragging = false;
            if (!isDropped)
            {
                return;
            }

            switch (controls.SpotOf(pointedAt)?.Part)
            {
                case BenchPart.Leaf:
                    hand.Feed();
                    break;
                case BenchPart.Bin:
                    hand.Release();
                    break;
                case null:
                    hand.LetGo();
                    break;
                default:
                    hand.Drop(controls.SpotOf(pointedAt).Value);
                    break;
            }
        }
    }
}
