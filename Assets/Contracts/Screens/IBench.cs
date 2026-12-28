using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Mystech;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The bench for MysTech devices as it is now: all that follows from what the player has done there. Kept by the
    /// page of the bench; read by <see cref="IBenchPainter"/>, which changes nothing in it. What is not in here the
    /// records and the part MysTech tell: the bugs of the box, what is inside the device, and what its bugs do.
    /// </summary>
    public interface IBench
    {
        /// <summary>The story whose <see cref="Story.Bugs"/> are in the box.</summary>
        Story Story { get; }

        /// <summary>The device that is on the bench; null for none. The page is never shown without one.</summary>
        Thing Device { get; }

        /// <summary>The bug in the player's hand, which goes along with the pointer; null for none.</summary>
        BoxedBug Carried { get; }

        /// <summary>
        /// The bug that the player looks at, and that <see cref="IsFaint"/> is about; null for none. A bug that he
        /// carries is always this one too.
        /// </summary>
        BoxedBug Chosen { get; }

        /// <summary>
        /// The slot that he watches, whose bug says which nodes have lines between them; null for none. There is
        /// always a bug in it, and it need not be the chosen one.
        /// </summary>
        Seat? Watched { get; }

        /// <summary>The place that he points at now; null for none, and for a control that is no place.</summary>
        BenchSpot? PointedAt { get; }

        /// <summary>
        /// The seat that he has come to with the pointer and not gone away from since. It is the one that he points at,
        /// with one exception: when he left the page by a key while he pointed at a seat it stays that one, until he
        /// comes to another seat, or to this one again and goes from it, or a new menu opens.
        /// </summary>
        Seat? Entered { get; }

        /// <summary>The place that has the keys; null for none, and for a control that is no place.</summary>
        BenchSpot? WithKeys { get; }

        /// <summary>The seat into which a bug was put last; null for none since the menu opened.</summary>
        Seat? Filled { get; }

        /// <summary>
        /// When that was, by <see cref="Timing.Clock.RealNow"/>. It says nothing while <see cref="Filled"/> is null.
        /// </summary>
        double FilledAt { get; }

        /// <summary>
        /// Whether the chosen bug is faint now, wherever it is painted. It goes to and fro each half second, by the
        /// time that really passes while the page is shown.
        /// </summary>
        bool IsFaint { get; }

        /// <summary>
        /// When the menu opened, by <see cref="Timing.Clock.RealNow"/>. The lines between the nodes get bright and dark
        /// from then on, also while another page is shown.
        /// </summary>
        double OpenedAt { get; }

        /// <summary>
        /// The upper left corner of a place, which is 32 wide and high. Not for a slot that is not open: that has none.
        /// </summary>
        Vector2 CornerOf(BenchSpot place);
    }

    /// <summary>
    /// Paints the bench, but for its buttons and the field for a name, which are controls. Kept by the part Screens,
    /// one for the program; asked by the page of the bench while it is shown. In tests it notes what it is given.
    /// </summary>
    public interface IBenchPainter
    {
        /// <summary>Adds what lies under the controls.</summary>
        void PaintUnder(List<Cutout> to, IBench bench);

        /// <summary>Adds what lies over them.</summary>
        void PaintOver(List<Cutout> to, IBench bench);
    }

    /// <summary>
    /// A place of the bench that does something with a bug: one of the box, a seat of the device, the leaf that feeds
    /// bugs or the bin in which the player lets them go.
    /// </summary>
    public readonly struct BenchSpot : IEquatable<BenchSpot>
    {
        private BenchSpot(BenchPart part, int kind, int number, Seat seat)
        {
            Part = part;
            Kind = kind;
            Number = number;
            Seat = seat;
        }

        public static BenchSpot Leaf => new BenchSpot(BenchPart.Leaf, 0, 0, default);

        public static BenchSpot Bin => new BenchSpot(BenchPart.Bin, 0, 0, default);

        public BenchPart Part { get; }

        /// <summary>The kind of the bugs that are in this row of the box; 0 for the other parts.</summary>
        public int Kind { get; }

        /// <summary>
        /// The number of the place in its row, from 0 to 7, and so that of the bug in <see cref="BugBox.Of"/>. There
        /// may be none; 0 for the other parts.
        /// </summary>
        public int Number { get; }

        /// <summary>The seat of the device; says nothing for the other parts.</summary>
        public Seat Seat { get; }

        public static BenchSpot InBox(int kind, int number) => new BenchSpot(BenchPart.Box, kind, number, default);

        public static BenchSpot On(Seat seat) => new BenchSpot(BenchPart.Device, 0, 0, seat);

        public bool Equals(BenchSpot other) =>
            Part == other.Part && Kind == other.Kind && Number == other.Number && Seat.Equals(other.Seat);

        public override bool Equals(object other) => other is BenchSpot place && Equals(place);

        public override int GetHashCode() => (Part, Kind, Number, Seat).GetHashCode();

        public override string ToString() => Part switch
        {
            BenchPart.Box => $"box {Kind}, {Number}",
            BenchPart.Device => Seat.ToString(),
            _ => Part.ToString(),
        };
    }

    public enum BenchPart
    {
        Box,
        Device,
        Leaf,
        Bin,
    }
}
