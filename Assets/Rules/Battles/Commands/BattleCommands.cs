using System;
using Overdue.Asking;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>The commands by which dialogs and lines of the console ask about a battle and change it.</summary>
    public sealed class BattleCommands : IBattleCommands
    {
        private readonly Action<string> log;

        // Null while none goes on.
        private FoughtBattle now;

        /// <param name="dialogs">Gets the commands of the dialogs.</param>
        /// <param name="console">Gets the lines of the console.</param>
        /// <param name="requests">Begins a battle.</param>
        /// <param name="records">Has the monsters that can come into one.</param>
        /// <param name="things">Reads texts of effects.</param>
        /// <param name="effects">Puts effects on somebody and takes them off.</param>
        /// <param name="view">From where the battle is seen.</param>
        /// <param name="marks">Shows the net of ways.</param>
        /// <param name="log">Takes a line for whoever looks for a mistake in the data.</param>
        public BattleCommands(
            ICommands dialogs, ICommands console, IRequests requests, IGameRecords records, IThings things,
            IFighterEffects effects, IBattleView view, IBattleMarks marks, Action<string> log)
        {
            this.log = log;
            var course = new CourseCommands();
            var spots = new SpotCommands(things, effects, view);
            var newcomers = new NewcomerCommand(records);
            var ways = new WayCommands();
            var answers = new BattleAnswers();
            var lines = new BattleLines(requests, view, marks);

            course.AddTo(Add);
            spots.AddTo(Add);
            newcomers.AddTo(Add);
            ways.AddTo(Add);
            answers.AddTo((name, command) => dialogs.Add(name, call => command(call, now)));
            lines.AddTo(console);
            console.Add("battlewin", call => now?.Course.GiveVictory());

            void Add(string name, Action<ICall, FoughtBattle> command) => dialogs.Add(name, call =>
            {
                if (now != null)
                {
                    command(call, now);
                }
            });
        }

        public void Take(Battle battle, ICourse course)
        {
            if (now != null)
            {
                now.IsOver = true;
            }

            now = battle == null ? null : new FoughtBattle(battle, course, log);
        }
    }

    /// <summary>Adds a command of the dialogs, which gets the battle that goes on as it is called.</summary>
    internal delegate void AddBattleCommand(string name, Action<ICall, FoughtBattle> command);
}
