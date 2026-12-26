using Overdue.Chance;
using Overdue.Files;
using Overdue.Parties;

namespace Overdue.Mystech
{
    /// <summary>
    /// The rules of the game's magic. It keeps nothing of a story: that is in the records which are handed in.
    /// </summary>
    public sealed class MystechSystem
    {
        /// <param name="things">Gives and takes the petals.</param>
        public MystechSystem(IGameTexts texts, IGameRecords records, IThings things, Dice dice)
        {
            var facts = new BugFacts(texts);
            var devices = new DeviceRules(facts, new PartyDevices(facts, records));
            Devices = devices;
            Bugs = new BugRules(facts, devices, things, dice);
        }

        public IBugs Bugs { get; }

        public IDevices Devices { get; }
    }
}
