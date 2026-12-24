using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Overdue.Files
{
    /// <summary>
    /// The list that says where the texts and tables lie in the game's programs. A mistake in it is ours, so it is found
    /// when the list is read. The programs themselves are not looked at then.
    /// </summary>
    internal sealed class TextList
    {
        private const string REMARK = "#";
        private const string PROGRAM = "program";
        private const string TEXT = "text";
        private const string TABLE = "table";

        // Where the words of a line stand. The first says what kind of line it is.
        private const int NAME = 1;
        private const int PROGRAM_PATH = 2;
        private const int PROGRAM_CHECKSUM = 3;
        private const int PROGRAM_OF_PLACE = 2;
        private const int POSITION = 3;
        private const int LENGTH = 4;

        private static readonly char[] BLANKS = { ' ', '\t' };

        private readonly string folder;
        private readonly Dictionary<string, GameProgram> programsByName = new Dictionary<string, GameProgram>();
        private readonly List<GameProgram> programs = new List<GameProgram>();
        private readonly Dictionary<string, ProgramText> texts = new Dictionary<string, ProgramText>();
        private readonly Dictionary<string, ProgramTable> tables = new Dictionary<string, ProgramTable>();

        /// <summary>The number of the line being read, the first being 1.</summary>
        private int line;

        /// <param name="folder">The folder with the game's data, from which the programs' paths lead.</param>
        /// <exception cref="InvalidDataException">The list has a mistake.</exception>
        public TextList(string folder, string list)
        {
            this.folder = folder;
            foreach (string written in list.Split('\n'))
            {
                line++;
                string[] words = written.TrimEnd('\r').Split(BLANKS, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length > 0 && !words[0].StartsWith(REMARK, StringComparison.Ordinal))
                {
                    ReadLine(words);
                }
            }
        }

        /// <summary>In the order of the list.</summary>
        public IReadOnlyList<GameProgram> Programs => programs;

        /// <summary>By their names.</summary>
        public IReadOnlyDictionary<string, ProgramText> Texts => texts;

        /// <summary>By their names.</summary>
        public IReadOnlyDictionary<string, ProgramTable> Tables => tables;

        private void ReadLine(string[] words)
        {
            switch (words[0])
            {
                case PROGRAM:
                    ReadProgram(words);
                    break;
                case TEXT:
                    ReadText(words);
                    break;
                case TABLE:
                    ReadTable(words);
                    break;
                default:
                    throw Mistake($"begins with \"{words[0]}\", which is no kind of line");
            }
        }

        private void ReadProgram(string[] words)
        {
            RequireWords(words, PROGRAM_CHECKSUM, PROGRAM_CHECKSUM);
            string checksum = words[PROGRAM_CHECKSUM];
            Require(checksum.All(Uri.IsHexDigit), $"has the checksum \"{checksum}\", which is no number in base 16");
            var program = new GameProgram(folder, words[PROGRAM_PATH], checksum);
            Add(programsByName, words[NAME], program);
            programs.Add(program);
        }

        private void ReadText(string[] words)
        {
            RequireWords(words, POSITION, LENGTH);
            long? letters = words.Length > LENGTH ? NumberAt(words, LENGTH) : (long?)null;
            Add(texts, words[NAME], new ProgramText(ProgramOf(words), PositionOf(words), letters));
        }

        private void ReadTable(string[] words)
        {
            RequireWords(words, LENGTH, LENGTH);
            Add(tables, words[NAME], new ProgramTable(ProgramOf(words), PositionOf(words), NumberAt(words, LENGTH)));
        }

        private GameProgram ProgramOf(string[] words)
        {
            string name = words[PROGRAM_OF_PLACE];
            return programsByName.TryGetValue(name, out GameProgram program)
                ? program
                : throw Mistake($"names the program \"{name}\", which no line before it does");
        }

        private long PositionOf(string[] words)
        {
            bool isNumber = long.TryParse(
                words[POSITION], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out long position);

            // The highest numbers of base 16 would be read as negative ones.
            Require(isNumber && position >= 0, $"has the position \"{words[POSITION]}\", which is no number in base 16");
            return position;
        }

        private long NumberAt(string[] words, int index)
        {
            bool isNumber = long.TryParse(
                words[index], NumberStyles.None, CultureInfo.InvariantCulture, out long number);
            Require(isNumber, $"has \"{words[index]}\" where a number belongs");
            return number;
        }

        private void Add<T>(Dictionary<string, T> named, string name, T one)
        {
            Require(named.TryAdd(name, one), $"gives the name \"{name}\" a second time");
        }

        private void RequireWords(string[] words, int lastOfFewest, int lastOfMost)
        {
            Require(words.Length > lastOfFewest, "has too few words");
            Require(words.Length <= lastOfMost + 1, "has too many words");
        }

        private void Require(bool isRight, string mistake)
        {
            if (!isRight)
            {
                throw Mistake(mistake);
            }
        }

        private InvalidDataException Mistake(string mistake) =>
            new InvalidDataException($"Line {line} of the list of texts {mistake}.");
    }
}
