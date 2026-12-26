using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Basics;

namespace Overdue.Dialogs
{
    /// <summary>A command that a dialog calls. Its words can be the names of numbers and texts.</summary>
    internal sealed class DialogCall : ICall
    {
        private readonly Names names;
        private readonly IReadOnlyList<LineWord> arguments;

        /// <param name="rest">The arguments as they are written.</param>
        private DialogCall(Names names, string name, IReadOnlyList<LineWord> arguments, string rest)
        {
            this.names = names;
            this.arguments = arguments;
            Name = name;
            Rest = rest;
        }

        public string Name { get; }

        public int Count => arguments.Count;

        public string Rest { get; }

        /// <summary>That of a whole line, whose first word is its name; null for a line without words.</summary>
        public static DialogCall OfLine(string line, Names names)
        {
            List<LineWord> words = LineWord.Part(line);
            if (words.Count == 0)
            {
                return null;
            }

            string name = words[0].Text;
            words.RemoveAt(0);
            return new DialogCall(names, name, words, RestOf(line, words));
        }

        /// <param name="line">The arguments alone.</param>
        public static DialogCall WithArguments(string name, string line, Names names)
        {
            List<LineWord> words = LineWord.Part(line);
            return new DialogCall(names, name, words, RestOf(line, words));
        }

        /// <param name="argument">The only one, whatever blanks are in it.</param>
        public static DialogCall WithOne(string name, string argument, Names names) =>
            new DialogCall(names, name, new[] { LineWord.Of(argument) }, argument);

        public string Text(int index)
        {
            if (!Has(index))
            {
                return string.Empty;
            }

            LineWord word = arguments[index];
            return !word.IsQuoted && Names.IsOfText(word.Text) ? names.Text(word.Text) : word.Text;
        }

        public double Number(int index)
        {
            if (!Has(index))
            {
                return 0;
            }

            LineWord word = arguments[index];
            return word.IsQuoted || Names.IsOfText(word.Text)
                ? LeadingNumber.Of(Text(index)) : names.Number(word.Text);
        }

        public string Word(int index) => Has(index) ? arguments[index].Text : string.Empty;

        public void Answer(int index, double value)
        {
            if (Has(index))
            {
                names.Set(arguments[index].Text, value);
            }
        }

        public void Answer(int index, string text)
        {
            if (Has(index))
            {
                names.Set(arguments[index].Text, text);
            }
        }

        private static string RestOf(string line, List<LineWord> arguments) =>
            arguments.Count == 0 ? string.Empty : line.Substring(arguments[0].Start);

        private bool Has(int index) => index >= 0 && index < arguments.Count;
    }
}
