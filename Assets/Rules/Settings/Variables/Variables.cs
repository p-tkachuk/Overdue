using System;
using System.Collections.Generic;

namespace Overdue.Settings
{
    /// <summary>The variables by their names, whose case does not count.</summary>
    internal sealed class Variables
    {
        private readonly Dictionary<string, Variable> all =
            new Dictionary<string, Variable>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Goes up with every change.</summary>
        public int Changes { get; private set; }

        public bool Has(string name) => all.ContainsKey(name);

        /// <summary>A variable's text; empty when there is none of that name.</summary>
        public string Text(string name) => all.TryGetValue(name, out Variable variable) ? variable.Text : string.Empty;

        /// <summary>The same as a number; 0 when it is none.</summary>
        public double Number(string name) => all.TryGetValue(name, out Variable variable) ? variable.Number : 0;

        /// <summary>Changes a variable, or makes it.</summary>
        public void Set(string name, string text)
        {
            if (!all.TryGetValue(name, out Variable variable) || variable.Text != text)
            {
                all[name] = new Variable(text);
                Changes++;
            }
        }

        // The number is read once, as it is asked for more often than it changes.
        private readonly struct Variable
        {
            public Variable(string text)
            {
                Text = text;
                Number = GameNumber.Read(text);
            }

            public string Text { get; }

            public double Number { get; }
        }
    }
}
