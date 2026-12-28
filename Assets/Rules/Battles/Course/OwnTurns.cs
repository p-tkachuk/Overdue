using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>
    /// Those who choose for themselves: all but the party, and those of the party who are out of their minds. It says
    /// when they have a turn, and what they do in it.
    /// </summary>
    internal sealed class OwnTurns
    {
        // The mark of one who never has a turn, and where a record names the tactics.
        private const string WITHOUT_TURNS = "nothink", TACTICS = "aiscript";

        // With one of these on him, one of the party does not do what the player says.
        private static readonly IReadOnlyList<string> OUT_OF_MIND = new[] { "nuts", "psyslave" };

        private readonly CourseState state;
        private readonly WaitingTurns waiting;
        private readonly ITactician tactician;
        private readonly IBattleFiles files;
        private readonly Action<string> log;

        // By their paths; null for those that are not there.
        private readonly Dictionary<string, Tactics> read =
            new Dictionary<string, Tactics>(StringComparer.OrdinalIgnoreCase);

        // What each still has to do. When a turn is over too early some of it is left for his next one.
        private readonly Dictionary<Fighter, Queue<Move>> moves = new Dictionary<Fighter, Queue<Move>>();

        public OwnTurns(
            CourseState state, WaitingTurns waiting, ITactician tactician, IBattleFiles files, Action<string> log)
        {
            this.state = state;
            this.waiting = waiting;
            this.tactician = tactician;
            this.files = files;
            this.log = log;
        }

        /// <summary>Whether somebody lives and has a full gauge.</summary>
        public static bool IsReady(Fighter who) => !who.IsDead && who.Gauge >= 1f;

        /// <summary>Another battle begins.</summary>
        public void Begin()
        {
            read.Clear();
            moves.Clear();
        }

        /// <summary>Whoever is ready gets a turn that waits, whether one of his does already or not.</summary>
        public void Give()
        {
            IList<Fighter> all = state.Battle.Fighters;
            Give(all.Where(one => one.Side != Side.Party && !one.Record.Has(WITHOUT_TURNS)));
            Give(all.Where(one => one.Side == Side.Party && one.Effects.Any(on => OUT_OF_MIND.Contains(on.Name))));
        }

        /// <summary>Somebody chooses what he does, behind what is still left for him to do.</summary>
        public void Choose(Fighter who)
        {
            Tactics tactics = TacticsOf(who);
            if (tactics == null)
            {
                return;
            }

            if (!moves.TryGetValue(who, out Queue<Move> his))
            {
                his = new Queue<Move>();
                moves.Add(who, his);
            }

            foreach (Move move in tactician.Choose(state.Battle, who, tactics))
            {
                his.Enqueue(move);
            }
        }

        /// <summary>Takes the next thing that he has to do.</summary>
        /// <returns>False when there is none.</returns>
        public bool TryTake(Fighter who, out Move move)
        {
            move = null;
            return moves.TryGetValue(who, out Queue<Move> his) && his.TryDequeue(out move);
        }

        private void Give(IEnumerable<Fighter> them)
        {
            foreach (Fighter one in them.Where(IsReady).ToArray())
            {
                waiting.Add(Turn.Own(one));
            }
        }

        private Tactics TacticsOf(Fighter who)
        {
            string path = who.Record.Text(TACTICS);
            if (!read.TryGetValue(path, out Tactics tactics))
            {
                tactics = files.Tactics(path);
                read.Add(path, tactics);
                if (tactics == null)
                {
                    log($"{who.Record.Name} has no tactics in this battle: there is no \"{path}\".");
                }
            }

            return tactics;
        }
    }
}
