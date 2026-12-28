using System;
using System.Collections.Generic;
using Overdue.Dialogs;
using Overdue.Orders;

namespace Overdue.Tests
{
    /// <summary>Stands in for the dialogs and for the orders, and writes down what is asked of them.</summary>
    internal sealed class BoutTalk : IDialogsRun, IOrdersRun
    {
        private readonly List<string> diary;

        public BoutTalk(List<string> diary) => this.diary = diary;

        /// <summary>What entries do, by their names.</summary>
        public Dictionary<string, Action> Doing { get; } = new Dictionary<string, Action>();

        public Dictionary<string, string> Texts { get; } = new Dictionary<string, string>();

        public Dictionary<string, double> Numbers { get; } = new Dictionary<string, double>();

        public bool Run(string entry)
        {
            diary.Add("run " + entry);
            if (Doing.TryGetValue(entry, out Action what))
            {
                what();
            }

            return true;
        }

        public void Read(string name) => diary.Add("read " + name);

        public string Text(string name) => Texts.TryGetValue(name, out string text) ? text : string.Empty;

        public void Set(string name, double number) => Numbers[name] = number;

        public void LineUp() => diary.Add("line up");

        // Nobody asks for the rest.
        public int PointedAt { get; set; }

        public int WindowInTurn => 0;

        public void SetUp() => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();

        public void Enter(string mapName) => throw new NotSupportedException();

        public void Continue(string mapName) => throw new NotSupportedException();

        public void Frame() => throw new NotSupportedException();

        public IReadOnlyList<WindowPage> Pages() => throw new NotSupportedException();

        public void Choose(int window, int choice) => throw new NotSupportedException();

        public void GoOn(int window) => throw new NotSupportedException();

        public void Close(int window) => throw new NotSupportedException();

        public void CloseAll() => throw new NotSupportedException();

        public double Number(string name) => throw new NotSupportedException();

        public void Set(string name, string text) => throw new NotSupportedException();
    }
}
