using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Makes the blocks that the file of a level needs which comes from no save, but for those of its entities. What the
    /// level says now is laid over them as over blocks that a save had.
    /// </summary>
    internal sealed class EnteredLevel
    {
        // The block about the leader: a number at its beginning, the numbers of the camera and of the leader, how wide
        // he sees, his yaw, and two of two bytes each. The rest is written like that of any new leader.
        private const int LEADER_SIZE = 724;
        private const int LEADER_MARK = 0;
        private const int THE_LEADER_MARK = 128;
        private const int LEADER_CAMERA = 72;
        private const int LEADER_NUMBER = 76;
        private const int LEADER_VIEW = 84;
        private const float THE_VIEW = 90f;
        private const int LEADER_YAW = 104;
        private const int LEADER_FIRST_SHORT = 140;
        private const int THE_FIRST_SHORT = 4;
        private const int LEADER_FALLS_BY = 154;
        private const int THE_FALL = 800;

        // The block with the time: behind that the title of the level and the name of its map.
        private const int TIME_TITLE = 8;
        private const int TIME_MAP = 264;
        private const int TIME_TEXT_SIZE = 256;
        private const int TIME_IN_USE = 520;

        private readonly IGameTexts texts;

        /// <param name="texts">Of the installed copy.</param>
        public EnteredLevel(IGameTexts texts)
        {
            this.texts = texts;
        }

        /// <param name="ofStory">The blocks that the story has from a save, which go into the same file.</param>
        /// <param name="level">It is only read.</param>
        /// <param name="camera">That of the same level.</param>
        /// <returns>Each with its head.</returns>
        public IEnumerable<byte[]> Make(IEnumerable<byte[]> ofStory, Level level, EnteredCamera camera)
        {
            IEnumerable<byte[]> made = MakeOfLevel(level, camera);

            // Once a save was read this one goes with the story.
            return ofStory.Any(block => new Block(block).Is(BlockKinds.MEETINGS))
                ? made : made.Append(BlockBuilder.Empty(BlockKinds.MEETINGS, Piece.NUMBER_SIZE));
        }

        private IEnumerable<byte[]> MakeOfLevel(Level level, EnteredCamera camera) => new[]
        {
            EnteredTexts.Make(level, EnteredSounds.Of(level.Map)),
            BlockBuilder.Empty(BlockKinds.KEYS, 0),
            BlockBuilder.Empty(BlockKinds.END_OF_ENTITIES, Piece.NUMBER_SIZE),
            MakeLeader(level.Leader, camera),
            MakeTime(level),
            new BlockBuilder().Whole(MapNumber.Of(level.Map.ThingsText)).ToBlock(BlockKinds.MAP_NUMBER),
            BlockBuilder.Empty(BlockKinds.PLUMES, 0),
            EnteredActions.Make(texts.Table(EnteredActions.TABLE)),
            new EnteredCorners(level).Make(),
            camera.MakeView(),
            BlockBuilder.Empty(BlockKinds.BEHIND_CAMERA, Piece.NUMBER_SIZE),
        };

        private static byte[] MakeLeader(Entity leader, EnteredCamera camera)
        {
            byte[] block = BlockBuilder.Empty(BlockKinds.LEADER, LEADER_SIZE);
            var draft = new Draft(block, Block.HEAD_SIZE);
            draft.Whole(LEADER_MARK, THE_LEADER_MARK);
            draft.Whole(LEADER_CAMERA, camera.Number);
            draft.Whole(LEADER_NUMBER, leader?.Number ?? 0);
            draft.Number(LEADER_VIEW, THE_VIEW);
            draft.Number(LEADER_YAW, leader?.Angles.Y ?? 0f);
            draft.Short(LEADER_FIRST_SHORT, THE_FIRST_SHORT);
            draft.Short(LEADER_FALLS_BY, THE_FALL);
            return block;
        }

        private static byte[] MakeTime(Level level)
        {
            byte[] block = BlockBuilder.Empty(BlockKinds.TIME, SaveContents.TIME_SIZE);
            var draft = new Draft(block, Block.HEAD_SIZE);
            string title = level.Find(SaveContents.WORLD)?.Words.Find(WordKeys.MESSAGE);
            LevelWriter.WriteTicks(level, draft);
            draft.Field(TIME_TITLE, TIME_TEXT_SIZE, string.IsNullOrEmpty(title) ? level.Map.Name : title);
            draft.Field(TIME_MAP, TIME_TEXT_SIZE, level.Map.Name);
            draft.Whole(TIME_IN_USE, 1);
            return block;
        }
    }
}
