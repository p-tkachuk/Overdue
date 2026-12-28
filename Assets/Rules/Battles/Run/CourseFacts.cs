using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>What the steps of one battle's course have in common.</summary>
    internal sealed class CourseFacts
    {
        /// <param name="course">What the other pieces get as the course of this battle.</param>
        public CourseFacts(Battle battle, CourseNeighbours neighbours, TakenFromLevel taken, ICourse course)
        {
            Battle = battle;
            Neighbours = neighbours;
            Taken = taken;
            Course = course;
        }

        public Battle Battle { get; }

        public CourseNeighbours Neighbours { get; }

        public TakenFromLevel Taken { get; }

        public ICourse Course { get; }

        public BattlePieces Pieces => Neighbours.Pieces;

        public Story Story => Neighbours.Story;

        public Block Arena => Battle.Layout.Arena;

        /// <summary>Whether it is decided. Any entry can have done that, so it is asked behind each.</summary>
        public bool HasEnded => Battle.Phase == Phase.Closing;

        /// <summary>Those of the party who fight, in the order of the battle.</summary>
        public IEnumerable<Fighter> Party => Battle.Fighters.Where(one => one.Side == Side.Party);

        /// <summary>Runs the entry that a block has for something, if it has one.</summary>
        /// <returns>Whether the battle goes on behind it.</returns>
        public bool Tell(Block block, string key)
        {
            Pieces.Turns.Tell(block, key);
            return !HasEnded;
        }

        /// <summary>Takes one of the stops away, if there is still one: a dialog can have taken it already.</summary>
        public void LetTimeGoOn() => Battle.Stops = Math.Max(0, Battle.Stops - 1);

        /// <summary>One more fights, behind all others.</summary>
        public void Join(Fighter who, Spot spot)
        {
            who.Spot = spot;
            Battle.Fighters.Add(who);
            Pieces.Effects.Join(Battle, who);
        }

        /// <summary>Somebody is out of the battle, and his spot is free.</summary>
        public void Drop(Fighter who)
        {
            Battle.Fighters.Remove(who);
            who.Spot = null;
        }
    }
}
