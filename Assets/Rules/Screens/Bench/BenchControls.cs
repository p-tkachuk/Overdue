using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The controls of the bench, and which of them stands for which place. They are the same ones as long as the
    /// program runs.
    /// </summary>
    internal sealed class BenchControls
    {
        /// <summary>The rows of the box: one for each usual kind, and the last one for the wild bugs.</summary>
        public const int BOX_ROWS = USUAL_KINDS + 1;

        private const int USUAL_KINDS = 8;

        private const string FOLDER = "graphics/interface/fatstat/", END = ".tga", THIN_FONT = "_standardthin";
        private const int PLACE = 32, ARROW = 16;
        private const int BOX_LEFT = 175, BOX_TOP = 160;
        private const int SLOT_TOP = 205, SLOT_ROW_HEIGHT = 33;
        private const int LETTERS = 64;

        private static readonly IReadOnlyList<(int Left, int Top)> NODES = new[]
        {
            (528, 108), (551, 162), (503, 162), (478, 108), (503, 61), (551, 61), (577, 108),
        };

        // Where the open slots of a row are, when one, two or three are open.
        private static readonly IReadOnlyList<IReadOnlyList<int>> SLOT_LEFTS = new[]
        {
            new[] { 528 }, new[] { 512, 544 }, new[] { 490, 528, 566 },
        };

        private readonly PushButton[,] box = new PushButton[BOX_ROWS, BugBox.PLACES];
        private readonly PushButton[] nodes = new PushButton[Bug.NODES];
        private readonly PushButton[,] slots = new PushButton[Device.ROWS, Device.COLUMNS];

        // In the order in which they are put on the board. Two neighbours share a line of pixels, and the first has it.
        private readonly List<Control> all = new List<Control>();
        private readonly Dictionary<Control, BenchSpot> spots = new Dictionary<Control, BenchSpot>();

        public BenchControls()
        {
            Clear.Font = THIN_FONT;
            all.Add(Field);
            all.Add(Clear);
            all.Add(Next);
            all.Add(Previous);
            MakeBox();
            MakeSeats();
            Add(Leaf, BenchSpot.Leaf);
            Add(Bin, BenchSpot.Bin);
        }

        /// <summary>For the name of the device.</summary>
        public EditField Field { get; } = new EditField(434, 368)
        {
            Width = 161, Height = ARROW, Font = THIN_FONT, MostLetters = LETTERS,
        };

        /// <summary>Empties the device.</summary>
        public PushButton Clear { get; } =
            NewButton(434, 431, 96, ARROW, "fs_bar", "fs_barmo", "fs_bardk", "fs_barhi");

        /// <summary>The arrow to the next device.</summary>
        public PushButton Next { get; } =
            NewButton(613, 368, ARROW, ARROW, "fs_rtar", "fs_rtarmo", "fs_rtar", "fs_rtarhi");

        public PushButton Previous { get; } =
            NewButton(598, 368, ARROW, ARROW, "fs_lftar", "fs_lftarmo", "fs_lftar", "fs_lftarhi");

        public PushButton Leaf { get; } = NewPlace(37, 270, "fs_leaf");

        public PushButton Bin { get; } = NewPlace(5, 270, "fs_bugtrash");

        /// <summary>The places of the box, the seats, the leaf and the bin.</summary>
        public IReadOnlyDictionary<Control, BenchSpot> Spots => spots;

        public PushButton InBox(int row, int column) => box[row, column];

        public PushButton OnNode(int node) => nodes[node];

        public PushButton InSlot(int row, int column) => slots[row, column];

        /// <summary>The control of a place; null for one of a kind that the box does not show.</summary>
        public PushButton At(BenchSpot spot) => spot.Part switch
        {
            BenchPart.Leaf => Leaf,
            BenchPart.Bin => Bin,
            BenchPart.Device when spot.Seat.IsNode => nodes[spot.Seat.Node],
            BenchPart.Device => slots[spot.Seat.Row, spot.Seat.Column],
            _ => spot.Kind == Bug.WILD ? box[USUAL_KINDS, spot.Number]
                : spot.Kind < USUAL_KINDS ? box[spot.Kind, spot.Number] : null,
        };

        /// <summary>The place that a control stands for; null for the other controls and for none.</summary>
        public BenchSpot? SpotOf(Control control) =>
            control != null && spots.TryGetValue(control, out BenchSpot spot) ? spot : (BenchSpot?)null;

        /// <summary>
        /// The slots of a row are as far apart as there is room, and those that are not open are not there.
        /// </summary>
        /// <param name="open">How many are open. They are the first ones.</param>
        public void Spread(int row, int open)
        {
            for (int column = 0; column < Device.COLUMNS; column++)
            {
                PushButton slot = slots[row, column];
                slot.IsHidden = column >= open;
                if (!slot.IsHidden)
                {
                    slot.X = SLOT_LEFTS[open - 1][column];
                }
            }
        }

        public void PutOn(IControlBoard board)
        {
            foreach (Control control in all)
            {
                board.Add(control);
            }
        }

        public void TakeFrom(IControlBoard board)
        {
            foreach (Control control in all)
            {
                board.Remove(control);
            }
        }

        private static PushButton NewButton(
            int left, int top, int width, int height, string usual, string bright, string dim, string pressed) =>
            new PushButton(left, top)
            {
                Width = width,
                Height = height,
                Picture = FOLDER + usual + END,
                BrightPicture = FOLDER + bright + END,
                DimPicture = FOLDER + dim + END,
                PressedPicture = FOLDER + pressed + END,
            };

        private static PushButton NewPlace(int left, int top, string picture) => NewButton(
            left, top, PLACE, PLACE, picture, picture + "_bright", picture + "_dim", picture + "_depressed");

        private static PushButton NewSeat(int left, int top) =>
            new PushButton(left, top) { Width = PLACE, Height = PLACE, IsUnseen = true };

        private void MakeBox()
        {
            for (int column = 0; column < BugBox.PLACES; column++)
            {
                for (int row = 0; row < BOX_ROWS; row++)
                {
                    box[row, column] =
                        NewPlace(BOX_LEFT + PLACE * column, BOX_TOP + PLACE * row, "fs_box_button");
                    Add(box[row, column], BenchSpot.InBox(row < USUAL_KINDS ? row : Bug.WILD, column));
                }
            }
        }

        private void MakeSeats()
        {
            for (int node = 0; node < Bug.NODES; node++)
            {
                nodes[node] = NewSeat(NODES[node].Left, NODES[node].Top);
                Add(nodes[node], BenchSpot.On(Seat.OnNode(node)));
            }

            int left = SLOT_LEFTS[0].Single();
            for (int column = 0; column < Device.COLUMNS; column++)
            {
                for (int row = 0; row < Device.ROWS; row++)
                {
                    slots[row, column] = NewSeat(left, SLOT_TOP + SLOT_ROW_HEIGHT * row);
                    Add(slots[row, column], BenchSpot.On(Seat.InSlot(row, column)));
                }
            }
        }

        private void Add(PushButton button, BenchSpot spot)
        {
            all.Add(button);
            spots.Add(button, spot);
        }
    }
}
