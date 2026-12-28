using System;
using System.Collections.Generic;
using Overdue.Battles;
using Overdue.Dialogs;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for the dialogs, of which each entry is written down as "run ...", and for the running battle: when it
    /// is told of the end, the battle is over.
    /// </summary>
    internal sealed class TurnTalk : IDialogsRun, ICourse
    {
        private readonly List<string> diary;

        public TurnTalk(List<string> diary) => this.diary = diary;

        public Battle Battle { get; set; }

        /// <summary>What entries do, by their names.</summary>
        public Dictionary<string, Action> Doing { get; } = new Dictionary<string, Action>();

        public bool Run(string entry)
        {
            diary.Add("run " + entry);
            if (Doing.TryGetValue(entry, out Action what))
            {
                what();
            }

            return true;
        }

        public void End(Outcome outcome)
        {
            diary.Add("end " + outcome);
            Battle.Phase = Phase.Closing;
        }

        // Nobody asks for the rest.
        public int PointedAt { get; set; }

        public int WindowInTurn => 0;

        public void SetUp() => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();

        public void Read(string name) => throw new NotSupportedException();

        public void Enter(string mapName) => throw new NotSupportedException();

        public void Continue(string mapName) => throw new NotSupportedException();

        public void Frame() => throw new NotSupportedException();

        public IReadOnlyList<WindowPage> Pages() => throw new NotSupportedException();

        public void Choose(int window, int choice) => throw new NotSupportedException();

        public void GoOn(int window) => throw new NotSupportedException();

        public void Close(int window) => throw new NotSupportedException();

        public void CloseAll() => throw new NotSupportedException();

        public double Number(string name) => throw new NotSupportedException();

        public void Set(string name, double number) => throw new NotSupportedException();

        public string Text(string name) => throw new NotSupportedException();

        public void Set(string name, string text) => throw new NotSupportedException();

        public bool CanChoose(Fighter who) => throw new NotSupportedException();

        public void ChooseFor(Fighter who) => throw new NotSupportedException();

        public void Choose(Turn turn) => throw new NotSupportedException();

        public void EndOpening() => throw new NotSupportedException();

        public void EndStep() => throw new NotSupportedException();

        public void EndTurn() => throw new NotSupportedException();

        public void GiveVictory() => throw new NotSupportedException();

        public Fighter Bring(GameRecord record, string spot, string script, Action then) =>
            throw new NotSupportedException();

        public void Exchange(Spot one, Spot other) => throw new NotSupportedException();

        public void Remove(Fighter who) => throw new NotSupportedException();

        public void Swap(string who, string with) => throw new NotSupportedException();

        public void Tell(Block block, string key) => throw new NotSupportedException();
    }
}
