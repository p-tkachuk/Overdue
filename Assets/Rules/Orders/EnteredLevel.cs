using System;
using Overdue.Asking;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Walks;

namespace Overdue.Orders
{
    /// <summary>The level that the commands go to, and all that they need of it.</summary>
    internal sealed class EnteredLevel : IOrdersRun
    {
        private readonly IRequests requests;

        /// <param name="partiesIn">Makes the parties of the story in this level, whose finder it gets.</param>
        public EnteredLevel(
            Level level, IMoversRun movers, IWalksRun walks, ILeaderViewRun view, IRequests requests,
            Action<string> log, Func<Finder, LevelParties> partiesIn)
        {
            this.requests = requests;
            Level = level;
            Movers = movers;
            Walks = walks;
            View = view;
            Finder = new Finder(level);
            Newcomers = new Newcomers(level);
            Mistakes = new Mistakes(log);
            AfterWalks = new WaitingEntries(level, who => who.Walk?.Finished ?? 0);
            AfterPlays = new WaitingEntries(level, who => who.Animation.Finished);
            Parties = partiesIn(Finder);
        }

        public Level Level { get; }

        public IMoversRun Movers { get; }

        public IWalksRun Walks { get; }

        public ILeaderViewRun View { get; }

        public Finder Finder { get; }

        public Newcomers Newcomers { get; }

        public Mistakes Mistakes { get; }

        /// <summary>The entries that wait for the end of a wait or an errand.</summary>
        public WaitingEntries AfterWalks { get; }

        /// <summary>The entries that wait for the end of what somebody plays.</summary>
        public WaitingEntries AfterPlays { get; }

        public LevelParties Parties { get; }

        public bool IsLeader(Entity who) => who == Level.Leader;

        /// <summary>Whom a word of a line names; null for nobody, which is a mistake of the line then.</summary>
        public Entity Named(ICall call, int index)
        {
            string name = call.Text(index);
            Entity found = Finder.ByName(name);
            if (found == null)
            {
                Mistakes.Tell(call, "finds nobody of the name", name);
            }

            return found;
        }

        /// <summary>A line names a character whom the game does not have.</summary>
        public void TellNoCharacter(ICall call, string name) => Mistakes.Tell(call, "finds no character", name);

        /// <inheritdoc/>
        public void Frame()
        {
            // What one of them brings to its end is for the next frame.
            AfterWalks.FindDue();
            AfterPlays.FindDue();
            AfterWalks.RunDue(requests);
            AfterPlays.RunDue(requests);
            Parties.Frame();
        }

        /// <inheritdoc/>
        public void LineUp() => Parties.LineUp();

        /// <summary>
        /// The level is left. No entry runs any more, also when this is asked by one that runs, and the parties that
        /// waited are no more.
        /// </summary>
        public void End()
        {
            AfterWalks.Clear();
            AfterPlays.Clear();
            Parties.Leave();
        }
    }
}
