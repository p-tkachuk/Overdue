using System.Numerics;
using Overdue.Menus;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>All that the page knows of the bench. What the player does changes it; the painter reads it.</summary>
    internal sealed class BenchState : IBench
    {
        private readonly BenchControls controls;

        public BenchState(BenchControls controls)
        {
            this.controls = controls;
        }

        /// <summary>What the page asks of the menu around it; null before it was opened first.</summary>
        public IMenuDesk Desk { get; private set; }

        public Story Story => Desk?.Story;

        public Thing Device { get; set; }

        public BoxedBug Carried { get; set; }

        public BoxedBug Chosen { get; set; }

        public Seat? Watched { get; set; }

        public BenchSpot? PointedAt => controls.SpotOf(Desk?.Board.PointedAt);

        public Seat? Entered { get; set; }

        public BenchSpot? WithKeys => controls.SpotOf(Desk?.Board.WithKeys);

        public Seat? Filled { get; private set; }

        public double FilledAt { get; private set; }

        public bool IsFaint { get; set; }

        public double OpenedAt { get; private set; }

        public Vector2 CornerOf(BenchSpot place)
        {
            Control control = controls.At(place);
            return new Vector2(control.X, control.Y);
        }

        /// <summary>A menu opens: nothing has been done yet.</summary>
        /// <param name="now">The time that really passes.</param>
        public void Open(IMenuDesk desk, double now)
        {
            Desk = desk;
            Device = null;
            (Carried, Chosen) = (null, null);
            (Watched, Entered, Filled) = (null, null, null);
            IsFaint = false;
            OpenedAt = now;
        }

        /// <summary>A bug was put into a seat.</summary>
        public void Fill(Seat seat, double now)
        {
            Filled = seat;
            FilledAt = now;
        }
    }
}
