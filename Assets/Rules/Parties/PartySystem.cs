using Overdue.Files;

namespace Overdue.Parties
{
    /// <summary>
    /// The rules of the party: who is in it, their figures, and what they carry, wear and use. The facts of a story are
    /// in the records that the caller hands in.
    /// </summary>
    public sealed class PartySystem
    {
        public PartySystem(IGameFiles files, IGameTexts texts)
        {
            Records = new GameRecords(files);
            var attributes = new AttributeTable(texts);
            var effects = new EffectTexts(Records);
            var figures = new MemberFigures(Records, attributes, effects);
            Members = new MemberRules(Records, attributes, figures);
            Things = new ThingRules(Records, effects, figures);
        }

        public IGameRecords Records { get; }

        public IMembers Members { get; }

        public IThings Things { get; }
    }
}
