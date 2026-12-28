using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>Paints the page but for its controls. The sheets paint what is about the figures of members.</summary>
    internal sealed class PartyPainter
    {
        private const int HEADLINE_RIGHT = 630, HEADLINE_TOP = 4;

        // Of the texts for an empty list.
        private const int NO_ITEM_MIDDLE = 193, NO_ITEM_DOWN = 346;
        private const int NO_ITEMS_MIDDLE = 492, NO_ITEMS_DOWN = 245, NO_ITEMS_DOWN_WITH_MEMBER = 305;

        // Of what is said of the chosen thing. The second line is a line and this one below the first.
        private const int THING_LEFT = 61, THING_TOP = 272, WEAR_TOP = 273, THING_WIDTH = 265;

        // Of the names of what is worn, from the top of a slot on.
        private const int WORN_LEFT = 106, WORN_DOWN = 2, WORN_WIDTH = 230;

        // The box at the lower left, which there is in each mode.
        private static readonly Vector2 BOX = new Vector2(56f, 270f), BOX_SIZE = new Vector2(275f, 153f);
        private static readonly Vector2 GAUGES = new Vector2(146f, 383f);

        private readonly PartyPen pen;
        private readonly IGameTexts texts;
        private readonly IMemberSheets sheets;
        private readonly PartyState state;
        private readonly PartyHexagons hexagons;
        private readonly PartyControls controls;
        private readonly PartyRecords records;
        private readonly PartyThings things;
        private readonly GearSlots slots;
        private readonly PartyInfo info;

        public PartyPainter(
            PartyPen pen, IGameTexts texts, IMemberSheets sheets, PartyState state, PartyHexagons hexagons,
            PartyControls controls, PartyRecords records, PartyThings things, GearSlots slots, PartyInfo info)
        {
            this.pen = pen;
            this.texts = texts;
            this.sheets = sheets;
            this.state = state;
            this.hexagons = hexagons;
            this.controls = controls;
            this.records = records;
            this.things = things;
            this.slots = slots;
            this.info = info;
        }

        /// <param name="isChoiceOpen">Whether the list for a slot is there.</param>
        public void PaintUnder(List<Cutout> to, bool isChoiceOpen)
        {
            for (int number = 0; number < hexagons.All.Count; number++)
            {
                string back = number == state.Hexagon ? PartyPictures.CHOSEN_BACK : PartyPictures.BACK;
                pen.Picture(to, back, hexagons.All[number].Place);
            }

            pen.WriteHeadline(to, Headline(), HEADLINE_RIGHT, HEADLINE_TOP, PartyPen.CYAN);
            if (!state.IsGear)
            {
                PaintInventory(to);
            }
            else if (state.Member == null)
            {
                sheets.PaintParty(to, state.Story);
                info.Paint(to, state.Story, BOX, BOX_SIZE);
            }
            else
            {
                PaintGear(to, isChoiceOpen);
            }

            if (state.Member != null)
            {
                sheets.PaintSkills(to);
            }
        }

        /// <summary>The faces on the hexagons.</summary>
        public void PaintOver(List<Cutout> to)
        {
            for (int number = 0; number < PartyHexagons.PARTY; number++)
            {
                PartyHexagon hexagon = hexagons.All[number];
                Member member = hexagons.MemberOf(number, state.Party);
                string face = member == null ? PartyPictures.NO_FACE
                    : state.Party.Members.Contains(member) ? hexagon.Face : hexagon.DimFace;
                pen.Picture(to, face, hexagon.Place);
            }
        }

        private string Headline()
        {
            Member member = state.Member;
            return member == null ? texts.Text("Party") : texts.Text(
                member == state.Party.Leader ? "LeaderTitle"
                    : state.Party.Members.Contains(member) ? "ActiveTitle" : "InactiveTitle",
                member.Name);
        }

        private void PaintInventory(List<Cutout> to)
        {
            PickList list = controls.Things;
            Member member = state.Member;
            string title = member == null ? texts.Text("PartyInventory") : texts.Text("InventoryFor", member.Name);
            pen.Box(
                to, new Vector2(list.X, list.Y), new Vector2(list.Width, list.Height), title,
                state.Board.WithKeys == list);
            pen.Box(to, BOX, BOX_SIZE, texts.Text(member == null ? "ItemInfo" : "UseItem"));
            if (things.IsEmpty)
            {
                int down = member == null ? NO_ITEMS_DOWN : NO_ITEMS_DOWN_WITH_MEMBER;
                pen.WriteAround(to, texts.Text("NoItemSelected"), NO_ITEM_MIDDLE, NO_ITEM_DOWN, PartyPen.WHITE);
                pen.WriteAround(to, texts.Text("NoItems"), NO_ITEMS_MIDDLE, down, PartyPen.WHITE);
                return;
            }

            if (things.Chosen != null)
            {
                PaintThing(to, things.Chosen);
            }

            if (member != null)
            {
                sheets.PaintGauges(to, GAUGES, member);
            }
        }

        private void PaintThing(List<Cutout> to, Thing thing)
        {
            pen.WriteWithin(to, records.NameOf(thing), THING_LEFT, THING_TOP, THING_WIDTH, PartyPen.WHITE);
            if (records.KindOf(thing) is Slot kind)
            {
                string use = texts.Text("EquipToUse", slots.NameOf(GearSlots.FirstOf(kind)));
                int top = WEAR_TOP + pen.HeightOf(PartyPen.SMALL);
                pen.WriteWithin(to, use, THING_LEFT, top, THING_WIDTH, PartyPen.WHITE);
            }
        }

        private void PaintGear(List<Cutout> to, bool isChoiceOpen)
        {
            pen.Box(to, BOX, BOX_SIZE, texts.Text(isChoiceOpen ? "AvailableEquipment" : "CurrentEquipment"));
            for (int number = 0; number < GearSlots.COUNT && !isChoiceOpen; number++)
            {
                Thing worn = slots.At(number);
                string name = worn == null ? PartyHelp.NO_NAME : records.NameOf(worn);
                int top = controls.Slots[number].Y + WORN_DOWN;
                pen.WriteWithin(to, name, WORN_LEFT, top, WORN_WIDTH, PartyPen.CYAN);
            }

            sheets.PaintFigures(to);
        }
    }
}
