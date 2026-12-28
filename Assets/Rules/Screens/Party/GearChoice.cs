using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The list for a slot: what the member can have there instead of what he wears. The sheets show what each row
    /// would change.
    /// </summary>
    internal sealed class GearChoice
    {
        private readonly PartyState state;
        private readonly PartyControls controls;
        private readonly GearSlots slots;
        private readonly PartyRecords records;
        private readonly PartyVoice voice;
        private readonly PartyHelp help;
        private readonly IMemberSheets sheets;
        private readonly IThings things;
        private readonly IDevices devices;
        private readonly IGameTexts texts;
        private readonly PickList list;

        // One for each row.
        private readonly List<GearOption> options = new List<GearOption>();

        // The number of the slot that it is for.
        private int slot;

        public GearChoice(
            PartyState state, PartyControls controls, GearSlots slots, PartyRecords records, PartyVoice voice,
            PartyHelp help, IMemberSheets sheets, IThings things, IDevices devices, IGameTexts texts)
        {
            this.state = state;
            this.controls = controls;
            this.slots = slots;
            this.records = records;
            this.voice = voice;
            this.help = help;
            this.sheets = sheets;
            this.things = things;
            this.devices = devices;
            this.texts = texts;
            list = controls.Choice;
            list.HasChosen = Come;
            list.Started = Start;
        }

        public bool IsOpen { get; private set; }

        public bool HasKeys => IsOpen && state.Board.WithKeys == list;

        // What is in the slot.
        private Thing Worn => slots.At(slot);

        /// <summary>Opens the list, or says that there is nothing to choose from.</summary>
        /// <param name="number">The number of the slot.</param>
        public void Open(int number)
        {
            slot = number;
            things.Sort(state.Party);
            Thing[] carried = (number == GearSlots.DEVICE ? Devices() : Others()).ToArray();
            bool isWeapon = number == GearSlots.WEAPON;
            if (carried.Length == 0 && (isWeapon || Worn == null))
            {
                voice.Say(texts.Text("NoAvailableSubstitutionsInPartyInventory"));
                return;
            }

            options.Clear();
            list.Rows.Clear();
            if (!isWeapon)
            {
                Add(GearOption.TakeOff, texts.Text("NoGear"));
            }

            if (Worn != null)
            {
                Add(GearOption.Keep, texts.Text("KeepGear", records.NameOf(Worn)));
            }

            foreach (Thing thing in carried)
            {
                Add(GearOption.PutOn(thing), records.NameOf(thing));
            }

            list.Top = 0;
            list.Chosen = 0;
            list.Help = help.OfChoice();
            IsOpen = true;
            controls.ShowChoice(true);
            state.Board.WithKeys = list;
        }

        /// <summary>The player does not want to choose.</summary>
        public void GiveUp()
        {
            voice.Play(PartyVoice.ERROR);
            Close();
        }

        /// <summary>
        /// The list is gone, as the page shows something else from now on. Whoever asks this sees to the other
        /// controls.
        /// </summary>
        public void Drop() => IsOpen = false;

        private void Add(GearOption option, string text)
        {
            options.Add(option);
            list.Rows.Add(new ListRow(text));
        }

        // Those that the player has put together, as far as they can be used, and then one of each fixed one.
        private IEnumerable<Thing> Devices()
        {
            Thing[] all = state.Party.Things.Where(one => records.KindOf(one) == Slot.Mystech).ToArray();
            string before = null;
            foreach (Thing own in all.Where(one => !devices.IsFixed(one)))
            {
                if (devices.Look(own)?.State == DeviceState.Ready)
                {
                    before = records.NameOf(own);
                    yield return own;
                }
            }

            foreach (Thing made in all.Where(devices.IsFixed))
            {
                string name = records.NameOf(made);
                if (!PartyRecords.IsSame(name, before))
                {
                    before = name;
                    yield return made;
                }
            }
        }

        private IEnumerable<Thing> Others() => state.Party.Things.Where(
            one => records.KindOf(one) == GearSlots.KindOf(slot) && things.CanWear(state.Member, records.Of(one)));

        private void Come()
        {
            GearOption option = options[list.Chosen];
            voice.TakeBack();
            voice.Play(PartyVoice.MOVE);
            sheets.Compare(MemberWith(option), GearSlots.KindOf(slot));
            list.Help = option.Deed switch
            {
                GearDeed.TakeOff => help.OfTakingOff(Worn),
                GearDeed.Keep => help.OfKeeping(Worn),
                _ => help.OfPuttingOn(option.Thing),
            };
        }

        // Null when nothing would change.
        private Member MemberWith(GearOption option) =>
            option.Deed == GearDeed.Keep || (option.Deed == GearDeed.TakeOff && Worn == null)
                ? null : things.With(state.Member, Worn, option.Thing);

        private void Start()
        {
            GearOption option = options[list.Chosen];
            voice.TakeBack();
            voice.Play(PartyVoice.GOOD);
            if (option.Deed == GearDeed.TakeOff && Worn != null)
            {
                TakeOff();
            }
            else if (option.Deed == GearDeed.PutOn)
            {
                PutOn(option.Thing);
            }

            Close();
        }

        private void TakeOff()
        {
            bool leavesDevice = slot == GearSlots.CELL && slots.At(GearSlots.DEVICE) != null;
            string notice = leavesDevice ? texts.Text("DeviceNeedsShieldCell")
                : texts.Text("Unequipped", slots.NameOf(slot), records.NameOf(Worn));
            things.TakeOff(state.Party, state.Member, Worn);
            voice.Say(notice);
        }

        private void PutOn(Thing thing)
        {
            bool lacksCell = slot == GearSlots.DEVICE && slots.At(GearSlots.CELL) == null;
            string notice = lacksCell ? texts.Text("NeedsShieldCell")
                : texts.Text("Equipped", slots.NameOf(slot), records.NameOf(thing));

            // Nobody else knows which of the two is meant.
            if (GearSlots.KindOf(slot) == Slot.Aux && Worn != null)
            {
                things.TakeOff(state.Party, state.Member, Worn);
            }

            things.PutOn(state.Party, state.Member, thing);
            voice.Say(notice);
        }

        // The slots have to be there again before the player can be led to one.
        private void Close()
        {
            IsOpen = false;
            sheets.Compare(null, GearSlots.KindOf(slot));
            slots.Fill(state.Member);
            controls.ShowChoice(false);
            state.Board.GoTo(controls.Slots[slot]);
        }
    }
}
