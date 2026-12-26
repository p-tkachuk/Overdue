using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Dialogs
{
    /// <summary>Reads the files of a story and keeps the list of those that are open.</summary>
    internal sealed class DialogFiles
    {
        // How the names begin of files whose entries stay from level to level, and how many there can be.
        private const string LASTING = "global";
        private const int MOST_LASTING = 100;
        private const string TWO_DIGITS = "00";

        // A battle's are in a folder of their own, and are named by the way there.
        private const string FOLDER = "gameflow/";
        private const string UP = "../";
        private const string BATTLES = UP + "battle/";
        private const string ENDING = ".ape";

        private readonly Surroundings around;
        private readonly Entries entries;
        private readonly OpenDialogs open;

        /// <param name="entries">Get what is read.</param>
        public DialogFiles(Surroundings around, Entries entries, OpenDialogs open)
        {
            this.around = around;
            this.entries = entries;
            this.open = open;
        }

        /// <summary>Reads those whose entries last. What is open stays so.</summary>
        public void ReadLasting()
        {
            for (int number = 0; number < MOST_LASTING; number++)
            {
                TryRead(LASTING + number.ToString(TWO_DIGITS), out _);
            }
        }

        /// <summary>Reads those again that are open in the story of a save. What is open stays so.</summary>
        public void ReadOpen()
        {
            foreach (string name in open.Files.Reverse().ToArray())
            {
                TryRead(name, out _);
            }
        }

        /// <summary>
        /// Reads one more, if it is there. An open window whose number is in it is gone, without being closed.
        /// </summary>
        /// <param name="name">As dialogs name it, without its folder and its ending.</param>
        public void Read(string name)
        {
            if (!TryRead(name, out List<Entry> read))
            {
                return;
            }

            foreach (Entry entry in read)
            {
                int place = open.Find(entry.Number);
                if (place >= 0)
                {
                    open.Put(place, default);
                }
            }

            if (!Lasts(name) && !open.Files.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                open.Files.Insert(0, name);
            }
        }

        private static bool Lasts(string name) => name.StartsWith(LASTING, StringComparison.OrdinalIgnoreCase);

        private static string PathOf(string name) =>
            (name.StartsWith(BATTLES, StringComparison.OrdinalIgnoreCase) ? name.Substring(UP.Length) : FOLDER + name)
            + ENDING;

        private bool TryRead(string name, out List<Entry> read)
        {
            read = null;
            string path = PathOf(name);
            if (!around.Files.TryRead(path, out byte[] file))
            {
                return false;
            }

            try
            {
                read = FileReader.Read(file);
            }
            catch (InvalidDataException error)
            {
                around.Log.Say($"The dialogs in {path} are broken: {error.Message}");
                return false;
            }

            Mend(name, read);
            foreach (Entry entry in read)
            {
                entries.Put(entry, Lasts(name));
            }

            return true;
        }

        private void Mend(string name, List<Entry> read)
        {
            if (around.Choices.MendsTowerDoor)
            {
                TowerDoorMend.Apply(name, read);
            }

            if (around.Choices.MendsMisspeltAnswers)
            {
                AnswerMend.Apply(read);
            }
        }
    }
}
