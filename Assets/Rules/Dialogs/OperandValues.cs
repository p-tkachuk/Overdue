using System.Collections.Generic;

namespace Overdue.Dialogs
{
    /// <summary>The parameters that a file has for a text, to fill its places.</summary>
    internal readonly struct OperandValues : IPlaceValues
    {
        private readonly IReadOnlyList<Operand> values;
        private readonly Names names;

        public OperandValues(IReadOnlyList<Operand> values, Names names)
        {
            this.values = values;
            this.names = names;
        }

        public int Count => values.Count;

        public double Number(int index) => values[index].Number(names);

        public string Text(int index) => values[index].Text(names);
    }
}
