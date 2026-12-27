using System;
using System.Globalization;
using Overdue.Asking;
using Overdue.Dialogs;

namespace Overdue.Skills
{
    /// <summary>
    /// A line as a dialog would write it, for a command of another part. Its words are parted by single blanks. None is
    /// in quotes or the name of a text; one that is no number is the name of one.
    /// </summary>
    internal sealed class DialogLine : ICall
    {
        private const char BLANK = ' ';

        private readonly string[] words;
        private readonly IDialogsRun dialogs;

        public DialogLine(string line, IDialogsRun dialogs)
        {
            this.dialogs = dialogs;
            words = line.Split(BLANK);
            Rest = line.Substring(Math.Min(Name.Length + 1, line.Length));
        }

        public string Name => words[0];

        public int Count => words.Length - 1;

        public string Rest { get; }

        public string Text(int index) => Word(index);

        public double Number(int index)
        {
            string word = Word(index);
            return double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                ? number : dialogs.Number(word);
        }

        public string Word(int index) => index < Count ? words[index + 1] : string.Empty;

        public void Answer(int index, double value)
        {
            if (index < Count)
            {
                dialogs.Set(Word(index), value);
            }
        }

        public void Answer(int index, string text)
        {
            if (index < Count)
            {
                dialogs.Set(Word(index), text);
            }
        }
    }
}
