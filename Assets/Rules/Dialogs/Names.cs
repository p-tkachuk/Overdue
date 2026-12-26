using System;
using System.Collections.Generic;
using Overdue.Basics;
using Overdue.Stories;

namespace Overdue.Dialogs
{
    /// <summary>
    /// The numbers and texts of a story by their names, as dialogs write them: what the story keeps, and what stands
    /// for something else, such as the clock.
    /// </summary>
    internal sealed class Names
    {
        // A name that gives another number each time, and cannot be set.
        private const string RANDOM = "random";
        private const double RANDOM_BELOW = 100;

        private const string MAP_NAME = "func_mapname$";

        /// <summary>What the name of a text ends in.</summary>
        private const char END_OF_TEXT_NAME = '$';

        // Where the name of what is set ends.
        private const char BLANK = ' ';
        private static readonly char[] BLANKS = { BLANK, '\t' };

        private readonly Variables variables;
        private readonly LevelNow level;
        private readonly PartyNames party;
        private readonly Functions functions;
        private readonly Dictionary<string, Func<double>> table;
        private readonly Func<string, int> filledIndex;

        public Names(Surroundings around, Story story, LevelNow level)
        {
            variables = story.Variables;
            this.level = level;
            party = new PartyNames(story.Party);
            functions = new Functions(this, around, party);
            filledIndex = inside => Whole.Of(Filling.Fill(inside, this));
            table = new Dictionary<string, Func<double>>(StringComparer.OrdinalIgnoreCase)
            {
                [RANDOM] = () => around.Dice.Share() * RANDOM_BELOW,
                ["func_gametime"] = () => story.Played,
                ["func_timer"] = () => story.Played,
                ["func_maptime"] = () => story.Played - story.Open.LevelEntered,
                ["func_battletime"] = () => story.PlayedInBattles,
                ["func_cursorentity"] = () => level.PointedAt,
                ["func_mousex"] = () => Whole.Of(around.Pointer.Place.X),
                ["func_mousey"] = () => Whole.Of(around.Pointer.Place.Y),
                ["func_mousedx"] = () => Whole.Of(around.Pointer.Step.X),
                ["func_mousedy"] = () => Whole.Of(around.Pointer.Step.Y),
                ["func_mouseb"] = () => around.Pointer.Buttons,
                ["kidz"] = () => around.Settings.Number("kidz"),
            };
        }

        /// <summary>Whether a word is the name of a text, and not that of a number.</summary>
        public static bool IsOfText(string word) => word.Length > 0 && word[word.Length - 1] == END_OF_TEXT_NAME;

        /// <summary>The name that is set by what a dialog writes: it ends at the first blank.</summary>
        public static string SetBy(string written)
        {
            string name = written.Trim(BLANKS);
            for (int index = 0; index < name.Length; index++)
            {
                if (name[index] <= BLANK)
                {
                    return name.Substring(0, index);
                }
            }

            return name;
        }

        /// <summary>A number by its name, or one that is written as it is; 0 for a name that nobody knows.</summary>
        public double Number(string written)
        {
            string name = written.Trim(BLANKS);
            double itself = LeadingNumber.Of(name);
            if (itself != 0)
            {
                return itself;
            }

            if (Element.TryRead(name, variables, filledIndex, out Element element))
            {
                return element.Value;
            }

            double kept = variables.Number(name);
            if (kept != 0)
            {
                return kept;
            }

            if (table.TryGetValue(name, out Func<double> read))
            {
                return read();
            }

            return functions.TryWorkOut(name, out double number) ? number : 0;
        }

        /// <summary>Sets a number that is kept, or an element of an array.</summary>
        public void Set(string written, double number)
        {
            if (Element.TryRead(written.Trim(BLANKS), variables, filledIndex, out Element element))
            {
                element.Value = (float)number;
                return;
            }

            string name = SetBy(written);
            if (name.Length > 0 && !string.Equals(name, RANDOM, StringComparison.OrdinalIgnoreCase))
            {
                variables.Set(name, number);
            }
        }

        /// <summary>A text by its name; empty for one that nobody knows.</summary>
        public string Text(string written)
        {
            string name = written.Trim(BLANKS);
            if (party.TryText(name, out string member))
            {
                return member;
            }

            return string.Equals(name, MAP_NAME, StringComparison.OrdinalIgnoreCase)
                ? level.Name : variables.Text(name) ?? string.Empty;
        }

        /// <param name="text">Null to keep none any longer.</param>
        public void Set(string written, string text)
        {
            string name = written.Trim(BLANKS);
            if (name.Length > 0)
            {
                variables.Set(name, text);
            }
        }

        /// <summary>The text that a word stands for: that of its name, or the word itself.</summary>
        public string TextOf(string word)
        {
            string name = word.Trim(BLANKS);
            return IsOfText(name) ? Text(name) : name;
        }
    }
}
