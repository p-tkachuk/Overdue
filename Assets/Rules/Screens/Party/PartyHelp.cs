using Overdue.Files;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>What the line of help says of the controls of the page.</summary>
    internal sealed class PartyHelp
    {
        /// <summary>What stands for the name of a thing where there is none.</summary>
        public const string NO_NAME = "--";

        private readonly IGameTexts texts;
        private readonly PartyRecords records;

        public PartyHelp(IGameTexts texts, PartyRecords records)
        {
            this.texts = texts;
            this.records = records;
        }

        /// <summary>That of somebody's hexagon.</summary>
        /// <param name="member">Null where nobody is.</param>
        /// <returns>Null for none.</returns>
        public string OfMember(Member member) => member == null ? null : texts.Text("SelectShopItem", member.Name);

        /// <summary>That of the hexagon of the party.</summary>
        public string OfParty() => texts.Text("SelectTheParty");

        public string OfSlot(GearSlots slots, int number)
        {
            Thing thing = slots.At(number);
            if (thing == null && number == GearSlots.CELL && slots.At(GearSlots.DEVICE) != null)
            {
                return texts.Text("EquipShieldCellWarning");
            }

            string description = thing == null ? null : records.DescriptionOf(thing);
            string name = slots.NameOf(number);
            return description == null ? texts.Text("SelectToEquip", name)
                : texts.Text("SlotWithDescription", name, description);
        }

        /// <summary>That of the list of things.</summary>
        /// <param name="chosen">The thing of the chosen row; null for none.</param>
        public string OfThings(bool hasMember, Thing chosen)
        {
            bool hasKeys = chosen != null && records.IsItemWithEffect(chosen);
            return texts.Text(hasMember ? hasKeys ? "SelectItemForMemberHotkeys" : "SelectItemForMember"
                : hasKeys ? "BrowseInventoryHotkeys" : "BrowseInventory");
        }

        /// <summary>That of the list for a slot, until he comes to a row.</summary>
        public string OfChoice() => texts.Text("SelectGear");

        /// <summary>The same, at the row for wearing nothing there.</summary>
        /// <param name="worn">What is in the slot; null for nothing.</param>
        public string OfTakingOff(Thing worn) =>
            texts.Text("UnequipSlot", worn == null ? NO_NAME : records.NameOf(worn));

        /// <summary>The same, at the row for leaving it as it is.</summary>
        public string OfKeeping(Thing worn) => texts.Text("KeepEquipped", records.NameOf(worn));

        /// <summary>The same, at the row of something that is carried.</summary>
        public string OfPuttingOn(Thing thing)
        {
            string name = records.NameOf(thing), description = records.DescriptionOf(thing);
            return description == null ? texts.Text("EquipPlain", name)
                : texts.Text("EquipWithDescription", name, description);
        }
    }
}
