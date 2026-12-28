using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;

namespace Overdue.Screens
{
    /// <summary>All controls of the page: where they are, what they look like, and which are there when.</summary>
    internal sealed class PartyControls
    {
        private const int BAR_WIDTH = 97, BAR_HEIGHT = 16;
        private const int SLOTS_LEFT = 66, SLOTS_TOP = 290, SLOT_STEP = 25, SLOT_WIDTH = 275, SLOT_HEIGHT = 18;

        // The list of things is lower with a member, as the box of the skills is above it then.
        private const int THINGS_TOP = 40, THINGS_HEIGHT = 405, MEMBER_THINGS_TOP = 160, MEMBER_THINGS_HEIGHT = 285;
        private const int LIST_WIDTH = 275, COUNT_WIDTH = 40, NAME_WIDTH = 195;

        private const int LINE_GAP = 2;

        private static readonly Vector4 CHOSEN_COLOR = new Vector4(0f, 88f, 95f, 255f) / 255f;

        private readonly PartyHexagons hexagons;
        private readonly PushButton[] slots;

        // In the order in which the board gets them: the first one lies over all others.
        private readonly Control[] all;

        /// <param name="shields">The row of the shields, which is the sheets'.</param>
        public PartyControls(PartyHexagons hexagons, NumberSlider shields)
        {
            this.hexagons = hexagons;
            Shields = shields;
            slots = new[] { "BeatIcon", "MysTechIcon", "ShieldIcon", "AuxIcon", "AuxIcon" }.Select(NewSlot).ToArray();
            foreach (PushButton bar in new[] { Best, AllOff, Inventory, Gear })
            {
                Dress(bar, false);
            }

            all = hexagons.All.Select(one => (Control)one.Button).Append(Shields).Concat(slots)
                .Concat(new Control[] { Best, AllOff, Choice, Things, Description, Inventory, Gear }).ToArray();
        }

        public NumberSlider Shields { get; }

        /// <summary>By the numbers of the slots.</summary>
        public IReadOnlyList<PushButton> Slots => slots;

        /// <summary>Puts the best on that there is.</summary>
        public PushButton Best { get; } = NewBar(234, 271);

        /// <summary>Takes off all but the weapon.</summary>
        public PushButton AllOff { get; } = NewBar(137, 271);

        /// <summary>The list for a slot.</summary>
        public PickList Choice { get; } = NewList(56, 270, 143);

        /// <summary>The list of things.</summary>
        public PickList Things { get; } = NewList(355, THINGS_TOP, THINGS_HEIGHT, COUNT_WIDTH, NAME_WIDTH);

        /// <summary>What is said of the chosen one of these.</summary>
        public TextBox Description { get; } = new TextBox(61, 305)
        {
            Width = 265,
            Height = 70,
            Font = PartyPen.THIN,
            TextColor = PartyPen.CYAN,
            HasFrame = false,
            HasHangingLines = true,
            Margin = 34,
        };

        /// <summary>Shows what is carried.</summary>
        public PushButton Inventory { get; } = NewBar(105, 210);

        /// <summary>Shows what is worn.</summary>
        public PushButton Gear { get; } = NewBar(105, 226);

        /// <summary>The menu opens. Gives the controls what depends on the texts and fonts of the game.</summary>
        /// <param name="fontHeight">How high the font of the description is.</param>
        public void Open(IGameTexts texts, int fontHeight)
        {
            Description.LineHeight = fontHeight + LINE_GAP;
            Name(Best, texts, "EquipBest", "EquipBestHelp");
            Name(AllOff, texts, "UnequipAll", "UnequipAllOfThisCharactersEquipment");
            Name(Inventory, texts, "InventoryMode", "SelectInventoryMode");
            Name(Gear, texts, "EquipmentMode", "SelectStatusEquipmentMode");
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

        /// <summary>
        /// Shows the controls for the mode and the hexagon that are chosen, and leads the keys between them. There is
        /// no list for a slot then.
        /// </summary>
        public void Lay(PartyState state)
        {
            bool isGear = state.IsGear, hasMember = state.Member != null;
            Dress(Inventory, !isGear);
            Dress(Gear, isGear);
            Things.IsHidden = Description.IsHidden = isGear;
            Things.Y = hasMember ? MEMBER_THINGS_TOP : THINGS_TOP;
            Things.Height = hasMember ? MEMBER_THINGS_HEIGHT : THINGS_HEIGHT;
            Shields.IsHidden = !isGear || !hasMember;
            ShowSlots(isGear && hasMember);
            Choice.IsHidden = true;
            Lead(isGear, hasMember, hexagons.All[state.Hexagon].Button);
        }

        /// <summary>Puts the list for a slot in place of the slots and the two buttons above them.</summary>
        /// <param name="isOpen">False to put these there again.</param>
        public void ShowChoice(bool isOpen)
        {
            Choice.IsHidden = !isOpen;
            ShowSlots(!isOpen);
        }

        /// <summary>
        /// Whether Tab does nothing in a control. It has no ways, and the menu would lead him out of the page there.
        /// </summary>
        public bool HoldsTab(Control control) =>
            control != null
            && (control == Best || control == AllOff || control == Choice || control == Description);

        private static PushButton NewBar(int x, int y) =>
            new PushButton(x, y) { Width = BAR_WIDTH, Height = BAR_HEIGHT, Font = PartyPen.THIN };

        private static PushButton NewSlot(string word, int number) =>
            new PushButton(SLOTS_LEFT, SLOTS_TOP + SLOT_STEP * number)
            {
                Width = SLOT_WIDTH,
                Height = SLOT_HEIGHT,
                Picture = PartyPictures.Slot(word),
                BrightPicture = PartyPictures.BrightSlot(word),
                PressedPicture = PartyPictures.BrightSlot(word),
            };

        private static PickList NewList(int x, int y, int height, params int[] columns) => new PickList(x, y)
        {
            Width = LIST_WIDTH,
            Height = height,
            Columns = columns,
            Font = PartyPen.THIN,
            TextColor = PartyPen.CYAN,
            ChosenColor = CHOSEN_COLOR,
        };

        private static void Name(PushButton bar, IGameTexts texts, string text, string help)
        {
            bar.Text = texts.Text(text);
            bar.Help = texts.Text(help);
        }

        // The button of the current mode always looks pressed.
        private static void Dress(PushButton bar, bool isPressed)
        {
            bar.Picture = isPressed ? PartyPictures.PRESSED_BAR : PartyPictures.BAR;
            bar.BrightPicture = isPressed ? PartyPictures.PRESSED_BAR : PartyPictures.BRIGHT_BAR;
            bar.DimPicture = isPressed ? PartyPictures.PRESSED_BAR : PartyPictures.DIM_BAR;
            bar.PressedPicture = PartyPictures.PRESSED_BAR;
        }

        private void ShowSlots(bool isShown)
        {
            foreach (PushButton slot in slots)
            {
                slot.IsHidden = !isShown;
            }

            Best.IsHidden = AllOff.IsHidden = !isShown;
        }

        // The slots have their ways also while the list for one is open: the board goes on from one that is hidden.
        private void Lead(bool isGear, bool hasMember, Control chosen)
        {
            hexagons.LeadTo(!isGear ? Things : hasMember ? slots[0] : (Control)Inventory);
            Things.Ways = new Ways { Next = Inventory, Before = chosen };
            for (int number = 0; number < slots.Length; number++)
            {
                slots[number].Ways = new Ways
                {
                    Next = Shields,
                    Before = chosen,
                    Up = slots[(number + slots.Length - 1) % slots.Length],
                    Down = slots[(number + 1) % slots.Length],
                };
            }

            Shields.Ways = new Ways { Next = Inventory, Before = slots[0] };
            Inventory.Ways = new Ways
            {
                Next = Gear, Before = !isGear ? Things : hasMember ? Shields : chosen, Down = Gear,
            };
            Gear.Ways = new Ways { Before = Inventory, Up = Inventory };
        }
    }
}
