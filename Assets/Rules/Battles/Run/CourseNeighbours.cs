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
    /// <summary>All that the battles of one level ask and write. Filled as the level is entered.</summary>
    internal sealed class CourseNeighbours
    {
        public BattlePieces Pieces { get; set; }

        public IMembers Members { get; set; }

        public IGameRecords Records { get; set; }

        public IScenes Scenes { get; set; }

        public IMusic LevelMusic { get; set; }

        public IMusic BattleMusic { get; set; }

        public Holds Holds { get; set; }

        public Views Views { get; set; }

        public Clock Clock { get; set; }

        public Dice Dice { get; set; }

        public Action<string> Log { get; set; }

        public Level Level { get; set; }

        public Story Story { get; set; }

        public IDialogsRun Dialogs { get; set; }

        public IWalksRun Walks { get; set; }

        public IOrdersRun Orders { get; set; }
    }
}
