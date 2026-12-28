using System;
using System.Globalization;
using Overdue.Files;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>The five slots of a member, and what he wears in each.</summary>
    internal sealed class GearSlots
    {
        public const int COUNT = 5;

        /// <summary>The numbers of the slots. There are two for auxiliary things, one behind the other.</summary>
        public const int WEAPON = 0, DEVICE = 1, CELL = 2, AUXILIARY = 3;

        private const string NAME = "SlotName";

        private readonly IGameTexts texts;
        private readonly PartyRecords records;
        private readonly PartyControls controls;
        private readonly PartyHelp help;
        private readonly Thing[] inside = new Thing[COUNT];

        public GearSlots(IGameTexts texts, PartyRecords records, PartyControls controls, PartyHelp help)
        {
            this.texts = texts;
            this.records = records;
            this.controls = controls;
            this.help = help;
        }

        public static Slot KindOf(int number) => number switch
        {
            WEAPON => Slot.Weapon,
            DEVICE => Slot.Mystech,
            CELL => Slot.Shield,
            _ => Slot.Aux,
        };

        /// <summary>The number of the first slot for a kind of things.</summary>
        public static int FirstOf(Slot kind) => kind switch
        {
            Slot.Weapon => WEAPON,
            Slot.Mystech => DEVICE,
            Slot.Shield => CELL,
            _ => AUXILIARY,
        };

        /// <summary>What is in a slot; null for nothing.</summary>
        public Thing At(int number) => inside[number];

        /// <summary>What the player reads for a slot.</summary>
        public string NameOf(int number) => texts.Text(NAME + number.ToString(CultureInfo.InvariantCulture));

        /// <summary>Looks at what is worn now. Each thing goes into the first slot of its kind that is empty.</summary>
        /// <param name="member">Null for nobody.</param>
        public void Fill(Member member)
        {
            Array.Clear(inside, 0, COUNT);
            if (member != null)
            {
                foreach (Thing thing in member.Worn)
                {
                    PutIn(thing);
                }
            }

            for (int number = 0; number < COUNT; number++)
            {
                controls.Slots[number].Help = help.OfSlot(this, number);
            }
        }

        private void PutIn(Thing thing)
        {
            if (!(records.KindOf(thing) is Slot kind))
            {
                return;
            }

            for (int number = FirstOf(kind); number < COUNT && KindOf(number) == kind; number++)
            {
                if (inside[number] == null)
                {
                    inside[number] = thing;
                    return;
                }
            }
        }
    }
}
