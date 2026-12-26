using Overdue.Chance;
using Overdue.Mystech;

namespace Overdue.Tests
{
    /// <summary>The part with made-up data, and the only place that names its class.</summary>
    internal sealed class MystechUnderTest
    {
        public MystechUnderTest(MadeUpBugs data, Dice dice)
        {
            var made = new MystechSystem(data, data, new MadeUpThings(data), dice);
            Bugs = made.Bugs;
            Devices = made.Devices;
        }

        public IBugs Bugs { get; }

        public IDevices Devices { get; }
    }
}
