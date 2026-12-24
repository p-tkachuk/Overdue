using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace Overdue.Files
{
    /// <summary>
    /// The texts and tables that lie in the game's programs, read from the installed copy where a list says they are.
    /// </summary>
    public sealed class GameTexts : IGameTexts
    {
        private const string MARK = "#";

        private readonly TextList list;
        private readonly Lazy<string[]> differing;

        /// <param name="folder">The folder that holds the game's data. It may be missing, and all texts with it.</param>
        /// <param name="list">Where the texts and tables lie, as spec.md describes it.</param>
        /// <exception cref="InvalidDataException">The list has a mistake.</exception>
        public GameTexts(string folder, string list)
        {
            this.list = new TextList(folder, list);
            differing = new Lazy<string[]>(NamesOfDiffering, LazyThreadSafetyMode.ExecutionAndPublication);
        }

        public IReadOnlyList<string> Differing => differing.Value;

        public string Text(string name, params object[] values)
        {
            string text = Find(name);
            bool hasValues = values != null && values.Length > 0;
            if (text == null)
            {
                return hasValues ? $"{MARK}{name}({TextPlaces.Listed(values)})" : MARK + name;
            }

            return hasValues ? TextPlaces.Fill(text, values) : text;
        }

        public bool HasText(string name) => Find(name) != null;

        public byte[] Table(string name) =>
            name != null && list.Tables.TryGetValue(name, out ProgramTable table) ? table.Value : Array.Empty<byte>();

        /// <summary>The text as it stands; null when the copy does not have it.</summary>
        private string Find(string name) =>
            name != null && list.Texts.TryGetValue(name, out ProgramText text) ? text.Value : null;

        private string[] NamesOfDiffering() =>
            list.Programs.Where(program => program.Differs()).Select(program => program.FileName).ToArray();
    }
}
