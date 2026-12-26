using System.Linq;
using Overdue.Levels;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What the tests of the party in a save have in common.</summary>
    internal abstract class SavedPartyTestBase : StoryTestBase
    {
        /// <summary>What is in the only block of a kind of the party's.</summary>
        protected static byte[] Only(UnpackedSave save, uint kind) => Of(save, PARTY, kind).Single();

        /// <summary>The story of a save whose party has this block.</summary>
        protected Story ReadParty(params object[] all) => Read(PartyBlocks.Party(all));

        /// <summary>A block is read, and written again from the records.</summary>
        protected byte[] Again((uint Module, uint Kind, byte[] Bytes) block) => Only(WriteAgain(block), block.Kind);

        /// <summary>The save of a story in the level of a save with these entities beside the leader, who stands at 1 2 3.</summary>
        protected UnpackedSave Write(Story story, Level level) =>
            new UnpackedSave(SavesUnderTest.Create(Parts).Write(story, level, "At sea"));

        protected Level LevelWith(params WrittenEntity[] entities)
        {
            WrittenSave save = SaveOf().With(entities);
            save.Leader.At(1f, 2f, 3f);
            return Read(save).Level(MAP);
        }
    }
}
