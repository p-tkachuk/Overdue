using Overdue.Holding;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Stories;
using Overdue.Walks;

namespace Overdue.Orders
{
    /// <summary>The parties of the story in one level: the one that is played, and those that wait.</summary>
    internal sealed class LevelParties
    {
        private readonly Level level;
        private readonly PartyRecords records;
        private readonly WalkingBehind walking;
        private readonly PartyNumbers numbers;
        private readonly Arrivals arrivals;

        public LevelParties(
            Level level, Story story, IWalksRun walks, Finder finder, ILevels levels, IMembers members,
            ISettings settings, Holds holds)
        {
            this.level = level;
            Party party = story.Party;
            Characters = new Characters(levels, members, level, party, finder);
            records = new PartyRecords(party, members, Characters);
            walking = new WalkingBehind(walks, settings);
            numbers = new PartyNumbers(story);
            Played = new PlayedParty(level, party, members, holds, Characters, records, walking, numbers);
            Split = new SplitParties(level, party, Characters, records, Played, walking, numbers);
            arrivals = new Arrivals(level, party, Characters, Played, Split, walking);
        }

        public Characters Characters { get; }

        public PlayedParty Played { get; }

        public SplitParties Split { get; }

        /// <summary>The people come into the level, unless it is only looked at.</summary>
        public void Enter(bool isNew)
        {
            if (Characters.ArePlayed)
            {
                arrivals.Enter(isNew);
            }
        }

        /// <summary>The others drop all and stand behind the leader, on a way that is laid anew.</summary>
        public void LineUp()
        {
            if (level.Leader != null)
            {
                walking.LineUpAnew(level.Leader, Played.InOrder());
            }
        }

        /// <summary>
        /// Whoever walks behind somebody is seen, or not, as that one is, but not while he does something else.
        /// </summary>
        public void Frame()
        {
            foreach (Entity who in new Others(level))
            {
                WalkState walk = who.Walk;
                if (walk?.Follows != null && !walk.IsKept && !WalkingBehind.IsBusy(who) && who.Driver == Driver.Walk)
                {
                    Look his = walk.Follows.Look;
                    who.Look.IsHidden = his.IsHidden;
                    who.Look.Blend = his.Blend;
                    who.Look.Alpha = his.Alpha;
                }
            }
        }

        /// <summary>The level is left: the story has its one party again.</summary>
        public void Leave()
        {
            if (records.EndSplit())
            {
                numbers.Clear();
            }
        }
    }
}
