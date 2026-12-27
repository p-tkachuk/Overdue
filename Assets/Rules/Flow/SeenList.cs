using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Files;

namespace Overdue.Flow
{
    /// <summary>The scenes that the player has seen: those in the game's list, and those in ours.</summary>
    internal sealed class SeenList
    {
        // In both folders.
        private const string PATH = "save/" + SavePath.GAMES_OWN + "/anoxcin.lst";

        // The slot behind the last one is that of a new game.
        private const int FIRST = 1;
        private const int LAST = 998;

        private readonly IGameFiles files;
        private readonly OwnFiles ownFiles;
        private readonly Action<string> log;

        public SeenList(IGameFiles files, OwnFiles ownFiles, Action<string> log)
        {
            this.files = files;
            this.ownFiles = ownFiles;
            this.log = log;
        }

        /// <summary>Whether a scene of this number can be in it.</summary>
        public static bool CanHave(int number) => number >= FIRST && number <= LAST;

        /// <summary>All of them, by their numbers. When both lists have one, ours counts.</summary>
        public IReadOnlyList<SeenScene> Read()
        {
            var scenes = new SortedDictionary<int, SeenScene>();
            if (files.TryRead(PATH, out byte[] ofGame))
            {
                AddTo(scenes, ofGame);
            }

            if (ownFiles.Has(PATH) && ownFiles.TryRead(PATH, out byte[] own))
            {
                AddTo(scenes, own);
            }

            return scenes.Values.ToList();
        }

        /// <summary>Puts a scene into our list, instead of one of the same number.</summary>
        public void Add(SeenScene scene)
        {
            var scenes = new SortedDictionary<int, SeenScene>();
            if (ownFiles.Has(PATH))
            {
                if (!ownFiles.TryRead(PATH, out byte[] own))
                {
                    // Written anew now, it would lose all that is in it.
                    return;
                }

                AddTo(scenes, own);
            }

            scenes[scene.Number] = scene;
            ownFiles.TryWrite(PATH, SeenListFile.Write(scenes.Values));
        }

        // One that cannot be unpacked has nothing in it.
        private void AddTo(SortedDictionary<int, SeenScene> scenes, byte[] file)
        {
            try
            {
                foreach (SeenScene scene in SeenListFile.Read(file))
                {
                    scenes[scene.Number] = scene;
                }
            }
            catch (Exception problem) when (problem is InvalidDataException || problem is IOException)
            {
                log($"A list of scenes, {PATH}, cannot be unpacked: {problem.Message}");
            }
        }
    }
}
