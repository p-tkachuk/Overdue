using System;
using Overdue.Chance;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Orders;
using Overdue.Parties;
using Overdue.Scenes;
using Overdue.Showing;
using Overdue.Sounds;
using Overdue.Stories;
using Overdue.Timing;
using Overdue.Walks;

namespace Overdue.Battles
{
    /// <summary>
    /// The battles of the game: how each begins and ends, and who comes into it and leaves it meanwhile. What happens
    /// in between, and all that is seen of it, is for the pieces.
    /// </summary>
    public sealed class BattleSystem : IBattles
    {
        private readonly BattlePieces pieces;
        private readonly IMembers members;
        private readonly IGameRecords records;
        private readonly IScenes scenes;
        private readonly IMusic levelMusic;
        private readonly IMusic battleMusic;
        private readonly Holds holds;
        private readonly Views views;
        private readonly Clock clock;
        private readonly Dice dice;
        private readonly Action<string> log;

        /// <param name="levelMusic">Pauses while a battle has its own.</param>
        /// <param name="log">Gets a line for whatever is missing in the data of a battle.</param>
        public BattleSystem(
            BattlePieces pieces, IMembers members, IGameRecords records, IScenes scenes, IMusic levelMusic,
            IMusic battleMusic, Holds holds, Views views, Clock clock, Dice dice, Action<string> log)
        {
            this.pieces = pieces;
            this.members = members;
            this.records = records;
            this.scenes = scenes;
            this.levelMusic = levelMusic;
            this.battleMusic = battleMusic;
            this.holds = holds;
            this.views = views;
            this.clock = clock;
            this.dice = dice;
            this.log = log;
        }

        /// <inheritdoc/>
        public IBattlesRun Enter(
            Level level, Story story, IDialogsRun dialogs, IWalksRun walks, IOrdersRun orders) =>
            new LevelBattles(new CourseNeighbours
            {
                Pieces = pieces,
                Members = members,
                Records = records,
                Scenes = scenes,
                LevelMusic = levelMusic,
                BattleMusic = battleMusic,
                Holds = holds,
                Views = views,
                Clock = clock,
                Dice = dice,
                Log = log,
                Level = level,
                Story = story,
                Dialogs = dialogs,
                Walks = walks,
                Orders = orders,
            });
    }
}
