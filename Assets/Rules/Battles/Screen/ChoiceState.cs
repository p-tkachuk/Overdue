using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// What is being chosen, for whom, and in which battle. One for the program; all that belongs to the choosing goes
    /// by it.
    /// </summary>
    internal sealed class ChoiceState
    {
        /// <summary>Null before the first one.</summary>
        public Battle Battle { get; private set; }

        public ICourse Course { get; private set; }

        /// <summary>What the party carries.</summary>
        public IList<Thing> Carried { get; private set; } = Array.Empty<Thing>();

        /// <summary>Those who have a plaque, from the left.</summary>
        public IReadOnlyList<Fighter> Party { get; private set; } = Array.Empty<Fighter>();

        /// <summary>
        /// Those who had a plaque as this battle began, from the left. Some of them can have left it since.
        /// </summary>
        public IReadOnlyList<Fighter> PartyAtStart { get; private set; } = Array.Empty<Fighter>();

        /// <summary>Null for nobody.</summary>
        public Fighter Asked { get; set; }

        public ChoosingOf Stage { get; set; }

        /// <summary>The kind of list from which a row is chosen, or was last.</summary>
        public ChoiceRows Rows { get; set; }

        /// <summary>What is to be done to a target. Whether it can be is not for it alone to say.</summary>
        public ChoicePlan Plan { get; set; }

        /// <summary>Whether bars run and keys are taken. Nobody is ready before all are in their places.</summary>
        public bool IsFight => Battle?.Phase == Phase.Arriving || Battle?.Phase == Phase.Fighting;

        public void Begin(Battle battle, ICourse course, Party party)
        {
            bool isNew = battle != Battle;
            Battle = battle;
            battle.IsStepping = false;
            battle.StepClicks = 0;
            Course = course;
            Carried = party.Things;
            Party = Enumerable.Range(0, Stories.Party.MOST)
                .Select(party.At)
                .Where(member => member != null)
                .Select(member => battle.Fighters.FirstOrDefault(one => one.Member == member))
                .Where(one => one != null)
                .ToArray();
            if (isNew)
            {
                PartyAtStart = Party;
            }
        }

        /// <summary>
        /// Writes into the battle whether places to step to are asked for, so that the ways can be seen in the level.
        /// </summary>
        public void Tell() => Battle.IsStepping = IsFight && Stage == ChoosingOf.Place;

        /// <summary>Whoever has a place in the party, from 0; null for nobody.</summary>
        public Fighter InParty(int place) => place < Party.Count ? Party[place] : null;
    }

    /// <summary>What the player says next about the one who is asked.</summary>
    internal enum ChoosingOf
    {
        Command,
        Target,

        /// <summary>A spot to which he steps.</summary>
        Place,

        /// <summary>One of a list.</summary>
        Row,
    }
}
