using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Battles;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for the running battle. Whoever is alive and has a full gauge can choose, whatever goes on.
    /// </summary>
    internal sealed class ChoiceCourse : ICourse
    {
        private readonly Battle battle;

        public ChoiceCourse(Battle battle) => this.battle = battle;

        /// <summary>What was asked for.</summary>
        public List<string> Asked { get; } = new List<string>();

        public bool CanChoose(Fighter who) => !who.IsDead && who.Gauge >= 1f;

        public void ChooseFor(Fighter who)
        {
            battle.Choosing = who;
            Asked.Add($"for {who?.Member.Name ?? "nobody"}");
        }

        public void Choose(Turn turn)
        {
            battle.Choosing = null;
            turn.Who.Gauge = 0f;
            string row = turn.Deed == Deed.Mystech ? $" row {turn.Row} times {turn.Times}" : string.Empty;
            string[] parts =
            {
                turn.Deed.ToString(), turn.Who.Member.Name, turn.At?.Member.Name, turn.To?.Block.Number.ToString(),
                turn.Record?.Name,
            };
            Asked.Add(string.Join(" ", parts.Where(one => one != null)) + row);
        }

        public void EndOpening() => throw new NotSupportedException();

        public void EndStep() => throw new NotSupportedException();

        public void EndTurn() => throw new NotSupportedException();

        public void End(Outcome outcome) => throw new NotSupportedException();

        public void GiveVictory() => throw new NotSupportedException();

        public Fighter Bring(GameRecord record, string spot, string script, Action then) =>
            throw new NotSupportedException();

        public void Exchange(Spot one, Spot other) => throw new NotSupportedException();

        public void Remove(Fighter who) => throw new NotSupportedException();

        public void Swap(string who, string with) => throw new NotSupportedException();

        public void Tell(Block block, string key) => throw new NotSupportedException();
    }
}
