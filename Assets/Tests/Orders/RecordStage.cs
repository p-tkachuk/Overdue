using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Orders;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// A story whose party are Ada, Bo and Cy, who joined in this order. Bo leads. Dee has a record and is not in the
    /// party. In the level are Bo, Ada and Dee, whose variables "bo_handle", "ada_handle" and "dee_handle" are.
    /// </summary>
    internal sealed class RecordStage
    {
        private readonly Dictionary<string, double> numbers = new Dictionary<string, double>();
        private readonly Dictionary<string, string> texts = new Dictionary<string, string>();

        public RecordStage(bool hasBegun = true)
        {
            Things = new RecordThings(Said);
            Shops = new RecordShops(Said);
            Requests = new RecordRequests(Said);
            Orders = StoryOrdersUnderTest.Create(
                new RecordData(), new RecordMembers(Said), Things, new RecordQuests(Said), Shops, Requests,
                () => Level, Dialogs, Console, line => Logged.Add(line));
            foreach (string name in new[] { "Ada", "Bo", "Cy" })
            {
                Story.Party.Members.Add(new Member(name));
            }

            Story.Party.Others.Add(new Member("Dee"));
            Story.Party.Leader = Bo;
            Level = new Level(null);
            Level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn" });
            foreach (string name in new[] { "bo", "ada", "dee" })
            {
                string kind = "character_" + name;
                numbers[name + "_handle"] = Level.Add(
                    new Dictionary<string, string> { ["classname"] = kind },
                    new EntityKind(kind, Nature.Member)).Number;
            }

            if (hasBegun)
            {
                Orders.Begin(Story);
            }
        }

        public IStoryOrders Orders { get; }

        public Story Story { get; } = new Story();

        /// <summary>The level being played; null for none.</summary>
        public Level Level { get; set; }

        /// <summary>All that was asked of other parts, in its order.</summary>
        public List<string> Said { get; } = new List<string>();

        public List<string> Logged { get; } = new List<string>();

        public ICommands Dialogs { get; } = new RecordTable();

        public ICommands Console { get; } = new RecordTable();

        public RecordThings Things { get; }

        public RecordShops Shops { get; }

        public RecordRequests Requests { get; }

        public Party Party => Story.Party;

        public Member Ada => Party.Members[0];

        public Member Bo => Party.Members[1];

        public Member Cy => Party.Members[2];

        public Member Dee => Party.Others[0];

        /// <summary>Runs a line of a dialog.</summary>
        public RecordStage Say(string line)
        {
            Dialogs.Run(new RecordCall(line, numbers, texts));
            return this;
        }

        /// <summary>Runs a line of the console.</summary>
        public void Tell(string line) => Console.Run(new RecordCall(line, numbers, texts));

        /// <summary>Runs a line whose answer goes to "v".</summary>
        /// <returns>The answer; null when none came.</returns>
        public double? Ask(string line)
        {
            numbers.Remove("v");
            Say(line);
            return numbers.TryGetValue("v", out double answer) ? answer : (double?)null;
        }

        public void SetNumber(string name, double value) => numbers[name] = value;

        public void SetText(string name, string value) => texts[name] = value;

        /// <summary>A text that was set or answered; null for none.</summary>
        public string Text(string name) => texts.GetValueOrDefault(name);

        public void Carry(string name, int count = 1) => Party.Things.Add(new Thing(name, count));

        /// <summary>What was asked of other parts since the last time, one after another.</summary>
        public string TakeSaid()
        {
            string all = string.Join("; ", Said);
            Said.Clear();
            return all;
        }
    }
}
