using System.Collections.Generic;
using System.Linq;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// What somebody has to fight with: his weapon, his device, his skills, and what the party carries.
    /// </summary>
    internal sealed class ChoiceGear
    {
        private readonly IGameRecords records;
        private readonly IThings things;
        private readonly IDevices devices;

        public ChoiceGear(IGameRecords records, IThings things, IDevices devices)
        {
            this.records = records;
            this.things = things;
            this.devices = devices;
        }

        /// <summary>The bouge that a skill costs.</summary>
        public static int CostOf(GameRecord skill) => skill.Whole("bouge_cost");

        /// <summary>Null for none.</summary>
        public GameRecord WeaponOf(Fighter one) =>
            RecordsOf(one.Member.Worn.Select(thing => thing.Name))
                .FirstOrDefault(record => things.SlotOf(record) == Slot.Weapon);

        /// <summary>What is inside the MysTech device that he wears; null for none.</summary>
        public Device DeviceOf(Fighter one) =>
            one.Member.Worn.Select(devices.Look).FirstOrDefault(device => device != null);

        /// <summary>The name of that device as the player sees it.</summary>
        public string NameOfDevice(Fighter one) =>
            things.ShownName(one.Member.Worn.First(thing => devices.Look(thing) != null));

        public IReadOnlyList<GameRecord> SkillsOf(Fighter one) => RecordsOf(one.Member.Skills).ToArray();

        /// <summary>Whether any of these things does anything.</summary>
        public bool HasAnyEffect(IEnumerable<Thing> carried) =>
            RecordsOf(carried.Select(thing => thing.Name)).Any(record => record.Has("effect"));

        /// <summary>The record of a thing that can be used in a battle; null for any other thing.</summary>
        public GameRecord ForBattle(Thing thing)
        {
            GameRecord record = records.Find(thing.Name);
            bool isForBattle = record != null && record.Is("type", "item") && record.Has("effect")
                && (!record.Has("use_context") || record.Is("use_context", "battle"));
            return isForBattle ? record : null;
        }

        private IEnumerable<GameRecord> RecordsOf(IEnumerable<string> names) =>
            names.Select(records.Find).Where(record => record != null);
    }
}
