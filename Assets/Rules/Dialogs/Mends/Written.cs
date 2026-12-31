using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Dialogs
{
    /// <summary>Commands as the files have them: what mends put into a switch, and look for in one.</summary>
    internal static class Written
    {
        private const string GIFT = "addnew_to_inventory";

        // The entry that shows a message for a while, which of them it is, and the name of what somebody got.
        private const string MESSAGE = "1000:1", WHICH = "timed_message", GOT = "got_object$";
        private const float IT_WAS_GOT = 20f;

        private const char BEFORE_TEXT = '=';

        public static SwitchCommand Line(string text) => Of(CommandKind.Line, text);

        public static SwitchCommand Goto(string entry) => Of(CommandKind.Goto, entry);

        public static SwitchCommand Gosub(string entry) => Of(CommandKind.Gosub, entry);

        public static SwitchCommand Set(string name, float value) => Set(name, new NumberOperand(value));

        public static SwitchCommand Set(string name, Operand value) => Of(CommandKind.Set, name, value);

        public static SwitchCommand SetText(string name, string text) => Of(CommandKind.SetText, $"{name}=\"{text}\"");

        public static SwitchCommand If(Operand condition, params SwitchCommand[] held)
        {
            SwitchCommand command = Of(CommandKind.If, null, condition);
            Array.ForEach(held, command.Held.Add);
            return command;
        }

        public static Operand Is(string name, Operator sign, float value) =>
            new Sum(sign, new NumberName(name), new NumberOperand(value));

        public static Operand Both(Operand one, Operand other) => new Sum(Operator.And, one, other);

        /// <summary>One command alone, for a change that leaves it or puts one in its place.</summary>
        public static IEnumerable<SwitchCommand> Just(SwitchCommand command)
        {
            yield return command;
        }

        /// <summary>Nothing in place of a command if so, and else the command.</summary>
        public static IEnumerable<SwitchCommand> Unless(bool isGone, SwitchCommand command) =>
            isGone ? Enumerable.Empty<SwitchCommand>() : Just(command);

        /// <summary>The game's own message that somebody got something.</summary>
        public static SwitchCommand[] Message(string thing) => new[]
        {
            Set(WHICH, IT_WAS_GOT), SetText(GOT, thing), Gosub(MESSAGE),
        };

        /// <summary>Whether a command jumps to an entry, whatever stands behind its number.</summary>
        public static bool GoesTo(this SwitchCommand command, string entry) =>
            command.Kind == CommandKind.Goto && command.Text != null
            && command.Text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() == entry;

        /// <summary>Whether a command is a line of so many words or more that begins with these.</summary>
        public static bool Says(this SwitchCommand command, params string[] words)
        {
            if (command.Kind != CommandKind.Line || command.Text == null)
            {
                return false;
            }

            List<LineWord> said = LineWord.Part(command.Text);
            return said.Count >= words.Length
                && words.Zip(said, (word, one) => IsSame(word, one.Text)).All(same => same);
        }

        /// <summary>A word of a line, of which the command's name is number 0; empty when it has fewer.</summary>
        public static string Word(this SwitchCommand command, int index)
        {
            List<LineWord> said = command.Kind == CommandKind.Line && command.Text != null
                ? LineWord.Part(command.Text) : new List<LineWord>();
            return index < said.Count ? said[index].Text : string.Empty;
        }

        /// <summary>Whether a command gives a number or a text of this name a value.</summary>
        public static bool Sets(this SwitchCommand command, string name)
        {
            if (command.Text == null || (command.Kind != CommandKind.Set && command.Kind != CommandKind.SetText))
            {
                return false;
            }

            string set = command.Kind == CommandKind.Set
                ? Names.SetBy(command.Text) : command.Text.Split(BEFORE_TEXT)[0].Trim();
            return IsSame(set, name);
        }

        /// <summary>What a command gives the party, and how many of it; null for one that gives nothing.</summary>
        public static (string Thing, int Count)? Gift(this SwitchCommand command)
        {
            if (!command.Says(GIFT))
            {
                return null;
            }

            List<LineWord> words = LineWord.Part(command.Text);
            return words.Count < 2 ? ((string, int)?)null
                : (words[1].Text, words.Count > 2 ? Whole.Of(words[2].Text) : 1);
        }

        /// <summary>Whether an operand compares a name with a number so.</summary>
        public static bool Compares(this Operand operand, string name, Operator sign, float value) =>
            operand is Sum sum && sum.Sign == sign && sum.Left is NumberName left && IsSame(left.Name.Trim(), name)
            && sum.Right is NumberOperand right && right.Value == value;

        private static bool IsSame(string one, string other) =>
            string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

        private static SwitchCommand Of(CommandKind kind, string text, Operand expression = null) =>
            new SwitchCommand(kind, text, Array.Empty<Operand>(), expression);
    }
}
