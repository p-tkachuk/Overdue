using System;
using System.Globalization;
using Overdue.Basics;

namespace Overdue.Dialogs
{
    /// <summary>A value in an expression, or one that a place in a text is filled with. It never changes.</summary>
    internal abstract class Operand
    {
        public virtual bool IsText => false;

        /// <summary>It as a number; for a text the one that it begins with.</summary>
        public abstract double Number(Names names);

        /// <summary>It as a text. The name of a number stands for itself.</summary>
        public abstract string Text(Names names);

        /// <summary>The same with other names of numbers.</summary>
        public virtual Operand Renamed(Func<string, string> rename) => this;
    }

    internal sealed class NumberOperand : Operand
    {
        public NumberOperand(float value)
        {
            Value = value;
        }

        public float Value { get; }

        public override double Number(Names names) => Value;

        public override string Text(Names names) => Value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The name of a number, whatever stands behind it, see <see cref="Names.Number"/>.</summary>
    internal sealed class NumberName : Operand
    {
        public NumberName(string name)
        {
            Name = name;
        }

        public string Name { get; }

        public override double Number(Names names) => names.Number(Name);

        public override string Text(Names names) => Name;

        public override Operand Renamed(Func<string, string> rename) => new NumberName(rename(Name));
    }

    /// <summary>A text as it is written.</summary>
    internal sealed class TextOperand : Operand
    {
        private readonly string text;

        public TextOperand(string text)
        {
            this.text = text;
        }

        public override bool IsText => true;

        public override double Number(Names names) => LeadingNumber.Of(text);

        public override string Text(Names names) => text;
    }

    /// <summary>The name of a text, see <see cref="Names.Text"/>.</summary>
    internal sealed class TextName : Operand
    {
        private readonly string name;

        public TextName(string name)
        {
            this.name = name;
        }

        public override bool IsText => true;

        public override double Number(Names names) => LeadingNumber.Of(Text(names));

        public override string Text(Names names) => names.Text(name);
    }
}
