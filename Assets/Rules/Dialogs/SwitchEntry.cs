using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Dialogs
{
    /// <summary>A row of commands that run one behind the other.</summary>
    internal sealed class SwitchEntry : Entry
    {
        public SwitchEntry(int number, IList<SwitchCommand> commands)
            : base(number)
        {
            Commands = commands;
        }

        public IList<SwitchCommand> Commands { get; }

        /// <summary>Its commands and all that these hold in turn, whatever their conditions say.</summary>
        public IEnumerable<SwitchCommand> AllCommands() => Commands.SelectMany(one => one.WithAllBelow());
    }

    internal sealed class SwitchCommand
    {
        // While the file is read there come more to the two.
        private readonly List<SwitchCommand> held = new List<SwitchCommand>();
        private readonly List<SwitchCommand> otherwise = new List<SwitchCommand>();

        /// <param name="text">Null when the file has none.</param>
        /// <param name="expression">Null when the file has none.</param>
        public SwitchCommand(CommandKind kind, string text, IReadOnlyList<Operand> values, Operand expression)
        {
            Kind = kind;
            Text = text;
            Values = values;
            Expression = expression;
        }

        public CommandKind Kind { get; }

        public string Text { get; }

        /// <summary>What the places in the text are filled with.</summary>
        public IReadOnlyList<Operand> Values { get; }

        public Operand Expression { get; }

        /// <summary>What a condition or a loop runs.</summary>
        public IList<SwitchCommand> Held => held;

        /// <summary>What a condition runs that does not hold.</summary>
        public IList<SwitchCommand> Otherwise => otherwise;

        /// <summary>This one and all that it holds, for the one case and for the other.</summary>
        public IEnumerable<SwitchCommand> WithAllBelow() =>
            held.Concat(otherwise).SelectMany(one => one.WithAllBelow()).Prepend(this);

        /// <summary>The same with another text and another expression.</summary>
        public SwitchCommand With(string text, Operand expression) => CopyWith(text, Values, expression, one => one);

        /// <summary>The same with other names of numbers, and so all that it holds.</summary>
        /// <param name="rename">Gets each name as the file writes it.</param>
        public SwitchCommand Renamed(Func<string, string> rename)
        {
            var values = new List<Operand>();
            foreach (Operand value in Values)
            {
                values.Add(value.Renamed(rename));
            }

            return CopyWith(Text, values, Expression?.Renamed(rename), one => one.Renamed(rename));
        }

        /// <summary>What stands in place of this one after a change.</summary>
        /// <param name="change">Gets the command once all that it holds is changed.</param>
        public IEnumerable<SwitchCommand> Changed(Func<SwitchCommand, IEnumerable<SwitchCommand>> change)
        {
            var copy = new SwitchCommand(Kind, Text, Values, Expression);
            copy.held.AddRange(held.SelectMany(one => one.Changed(change)));
            copy.otherwise.AddRange(otherwise.SelectMany(one => one.Changed(change)));
            return change(copy);
        }

        /// <summary>The same with other commands in place of each row that hangs on it, at every depth.</summary>
        /// <param name="change">Gets a row once all that hangs on its commands is changed.</param>
        public SwitchCommand WithRows(Func<IList<SwitchCommand>, IEnumerable<SwitchCommand>> change)
        {
            var copy = new SwitchCommand(Kind, Text, Values, Expression);
            copy.held.AddRange(change(held.ConvertAll(one => one.WithRows(change))));
            copy.otherwise.AddRange(change(otherwise.ConvertAll(one => one.WithRows(change))));
            return copy;
        }

        private SwitchCommand CopyWith(
            string text, IReadOnlyList<Operand> values, Operand expression, Func<SwitchCommand, SwitchCommand> below)
        {
            var copy = new SwitchCommand(Kind, text, values, expression);
            held.ForEach(one => copy.held.Add(below(one)));
            otherwise.ForEach(one => copy.otherwise.Add(below(one)));
            return copy;
        }
    }
}
