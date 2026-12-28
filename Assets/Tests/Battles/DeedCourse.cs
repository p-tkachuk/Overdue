using System;
using System.Collections.Generic;
using System.Globalization;
using Overdue.Battles;
using Overdue.Dialogs;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>Stands in for the running battle and for the dialogs of its story.</summary>
    internal sealed class DeedCourse : ICourse, IDialogsRun
    {
        private readonly List<string> diary;

        public DeedCourse(List<string> diary) => this.diary = diary;

        public Dictionary<string, double> Numbers { get; } = new Dictionary<string, double>();

        public Dictionary<string, string> Texts { get; } = new Dictionary<string, string>();

        /// <summary>The entries that are not there.</summary>
        public HashSet<string> Missing { get; } = new HashSet<string>();

        /// <summary>What the entry of a spot does; null for nothing.</summary>
        public Action Telling { get; set; }

        public int PointedAt { get; set; }

        public int WindowInTurn => throw new NotSupportedException();

        public void Tell(Block block, string key)
        {
            diary.Add($"tell {block.Number} {key}");
            Telling?.Invoke();
        }

        public void EndStep() => diary.Add("step ended");

        public Fighter Bring(GameRecord record, string spot, string script, Action then)
        {
            diary.Add($"bring {record.Name} to {spot} by {script}");
            then();
            return null;
        }

        public bool Run(string entry)
        {
            diary.Add($"run {entry}");
            return !Missing.Contains(entry);
        }

        /// <summary>That of a variable, or one that is written.</summary>
        public double Number(string name) =>
            Numbers.TryGetValue(name, out double number) ? number
                : double.TryParse(name, NumberStyles.Float, CultureInfo.InvariantCulture, out number) ? number : 0.0;

        public void Set(string name, double number) => Numbers[name] = number;

        public string Text(string name) => Texts.TryGetValue(name, out string text) ? text : string.Empty;

        public void Set(string name, string text) => Texts[name] = text;

        public bool CanChoose(Fighter who) => throw new NotSupportedException();

        public void ChooseFor(Fighter who) => throw new NotSupportedException();

        public void Choose(Turn turn) => throw new NotSupportedException();

        public void EndOpening() => throw new NotSupportedException();

        public void EndTurn() => throw new NotSupportedException();

        public void End(Outcome outcome) => throw new NotSupportedException();

        public void GiveVictory() => throw new NotSupportedException();

        public void Exchange(Spot one, Spot other) => throw new NotSupportedException();

        public void Remove(Fighter who) => throw new NotSupportedException();

        public void Swap(string who, string with) => throw new NotSupportedException();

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
    }
}
