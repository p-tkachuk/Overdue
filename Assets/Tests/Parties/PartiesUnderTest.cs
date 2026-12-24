using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>The part with made-up data, and the only place that names its class.</summary>
    internal sealed class PartiesUnderTest
    {
        public PartiesUnderTest(MadeUpData data)
        {
            var made = new PartySystem(data, data);
            Records = made.Records;
            Members = made.Members;
            Things = made.Things;
        }

        public IGameRecords Records { get; }

        public IMembers Members { get; }

        public IThings Things { get; }
    }
}
