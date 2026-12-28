using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Asking;
using Overdue.Files;
using Overdue.Menus;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The page on which the player sees who is in the party and what it carries, uses things and changes the gear.
    /// </summary>
    public sealed class PartyPage : IMenuPage
    {
        // The part of the page that a line of the console can ask for.
        private const int GEAR_ITEM = 1;

        private const string LEFT_BUTTON = "MOUSE1", RIGHT_BUTTON = "MOUSE2", ESCAPE = "ESCAPE", TAB = "TAB";

        private readonly IMemberSheets sheets;
        private readonly IThings rules;
        private readonly IDevices devices;
        private readonly IGameTexts texts;
        private readonly PartyPen pen;
        private readonly PartyState state = new PartyState();
        private readonly PartyHexagons hexagons = new PartyHexagons();
        private readonly PartyControls controls;
        private readonly PartyVoice voice;
        private readonly PartyHelp help;
        private readonly PartyThings things;
        private readonly GearSlots slots;
        private readonly GearChoice choice;
        private readonly GearShields shields;
        private readonly PartyInfo info;
        private readonly PartyPainter painter;

        // The left button has gone down since the last frame, and whether the list for a slot was open then.
        private bool isClick;
        private bool wasChoiceOpen;

        /// <param name="sheets">Paints the figures, the skills and the rows of the party.</param>
        public PartyPage(
            IPainter painter, IPanels panels, IMemberSheets sheets, IThings things, IDevices devices, ISpells spells,
            IGameRecords records, IGameTexts texts, IMachine machine, IRequests requests)
        {
            this.sheets = sheets;
            this.devices = devices;
            this.texts = texts;
            rules = things;
            pen = new PartyPen(painter, panels);
            controls = new PartyControls(hexagons, sheets.Shields);
            voice = new PartyVoice(state, machine);
            var facts = new PartyRecords(records, things);
            help = new PartyHelp(texts, facts);
            this.things = new PartyThings(state, controls, facts, voice, help, things, devices, requests, texts);
            slots = new GearSlots(texts, facts, controls, help);
            choice = new GearChoice(state, controls, slots, facts, voice, help, sheets, things, devices, texts);
            shields = new GearShields(state, controls, voice, things);

            // It only waits for the clicks on its two buttons.
            _ = new GearButtons(state, controls, slots, voice, things, devices, spells, texts);
            info = new PartyInfo(pen, texts);
            this.painter = new PartyPainter(
                pen, texts, sheets, state, hexagons, controls, facts, this.things, slots, info);
            SetClicks();
        }

        public string Name => texts.Text("Party");

        public string Help => texts.Text("PartyScreenHelp");

        public bool CanOpen => true;

        public Control First => hexagons.All[state.Hexagon].Button;

        public Control Last => controls.Gear;

        public void Open(IMenuDesk desk)
        {
            state.Open(desk);
            choice.Drop();
            info.Open(state.Story);
            controls.Open(texts, pen.HeightOf(PartyPen.THIN));
            things.Fill();
        }

        public void Show(int item)
        {
            state.IsGear |= item == GEAR_ITEM;
            isClick = false;
            shields.Begin();
            Begin();
            controls.PutOn(state.Board);
        }

        public void Hide()
        {
            choice.Drop();
            controls.TakeFrom(state.Board);
            sheets.Show(state.Story, null);
        }

        public void Close()
        {
            foreach (Member member in state.Party.Everybody.ToArray())
            {
                foreach (Thing worn in member.Worn.ToArray())
                {
                    if (devices.Look(worn) is Device inside && inside.State != DeviceState.Ready)
                    {
                        rules.TakeOff(state.Party, member, worn);
                    }
                }
            }
        }

        public void Frame()
        {
            if (isClick)
            {
                isClick = false;
                Click(state.Board.PointedAt);
            }

            hexagons.Dress(state.Party, help);
            if (state.IsGear && state.Member != null)
            {
                sheets.Frame();
            }
        }

        public bool Press(string key, HeldKeys held)
        {
            switch (key)
            {
                case LEFT_BUTTON:
                    isClick = true;
                    wasChoiceOpen = choice.IsOpen;
                    return false;
                case RIGHT_BUTTON:
                    return GiveUp(choice.IsOpen);
                case ESCAPE:
                    return GiveUp(choice.HasKeys);
                case TAB:
                    return controls.HoldsTab(state.Board.WithKeys);
                default:
                    return (held & HeldKeys.Control) != 0 && IsDigit(key) && things.PressDigit();
            }
        }

        public bool MayLeave(bool closes, Action go) => true;

        public void PaintUnder(List<Cutout> to) => painter.PaintUnder(to, choice.IsOpen);

        public void PaintOver(List<Cutout> to) => painter.PaintOver(to);

        private static bool IsDigit(string key) => key.Length == 1 && key[0] >= '0' && key[0] <= '9';

        private void SetClicks()
        {
            for (int number = 0; number < hexagons.All.Count; number++)
            {
                int hexagon = number;
                hexagons.All[number].Button.Clicked = () => ChooseHexagon(hexagon);
            }

            for (int number = 0; number < GearSlots.COUNT; number++)
            {
                int slot = number;
                controls.Slots[number].Clicked = () => choice.Open(slot);
            }

            controls.Inventory.Clicked = () => ChooseMode(false);
            controls.Gear.Clicked = () => ChooseMode(true);
        }

        private void ChooseHexagon(int number)
        {
            Member member = hexagons.MemberOf(number, state.Party);
            if (number != state.Hexagon && (member != null || number == PartyHexagons.PARTY))
            {
                voice.Play(PartyVoice.SELECT);
                state.Choose(number, member);
                Begin();
            }
        }

        private void ChooseMode(bool isGear)
        {
            if (isGear != state.IsGear)
            {
                voice.Play(PartyVoice.SELECT);
                state.IsGear = isGear;
                Begin();
            }
        }

        // Shows what is chosen now from its beginning.
        private void Begin()
        {
            choice.Drop();
            hexagons.Dress(state.Party, help);
            controls.Lay(state);
            sheets.Show(state.Story, state.Member);
            slots.Fill(state.Member);
            if (state.IsGear)
            {
                things.Empty();
            }
            else
            {
                things.Fill();
            }
        }

        // Behind the frame of the board in which the click counts.
        private void Click(Control pointedAt)
        {
            shields.Click(pointedAt == controls.Shields);
            if (pointedAt == null)
            {
                GiveUp(wasChoiceOpen && choice.IsOpen);
            }
        }

        private bool GiveUp(bool canGiveUp)
        {
            if (canGiveUp)
            {
                choice.GiveUp();
            }

            return canGiveUp;
        }
    }
}
