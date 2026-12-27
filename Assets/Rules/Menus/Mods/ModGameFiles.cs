using System;
using System.Collections.Generic;
using System.IO;
using Overdue.Basics;
using Overdue.Files;

namespace Overdue.Menus
{
    /// <summary>
    /// The two files with small games: the one that comes with the game, and the page's own, to which it adds those
    /// that the player finds. A file that is not there is as good as an empty one.
    /// </summary>
    internal sealed class ModGameFiles
    {
        private const string NAME = "addons.txt";

        private readonly IGameFiles files;
        private readonly string folder;
        private readonly string ownPath;
        private readonly Action<string> log;

        /// <param name="folder">Where its own file lies. It need not be there yet.</param>
        /// <param name="log">Gets a line when its own cannot be read or written.</param>
        public ModGameFiles(IGameFiles files, string folder, Action<string> log)
        {
            this.files = files;
            this.folder = folder;
            this.log = log;
            ownPath = Path.Combine(folder, NAME);
        }

        public IReadOnlyList<ModGame> ReadGames() => ModGameText.Read(
            files.TryRead(NAME, out byte[] file) ? GameText.ENCODING.GetString(file) : string.Empty);

        public IReadOnlyList<ModGame> ReadOwn()
        {
            string text = string.Empty;
            Try("read", () => text = OwnText());
            return ModGameText.Read(text);
        }

        /// <summary>Puts a game at the end of its own file.</summary>
        public void Add(ModGame game) => Try("written", () =>
        {
            Directory.CreateDirectory(folder);
            string text = ModGameText.Gap(OwnText()) + ModGameText.Write(game);
            File.AppendAllText(ownPath, text, GameText.ENCODING);
        });

        private string OwnText() =>
            File.Exists(ownPath) ? GameText.ENCODING.GetString(File.ReadAllBytes(ownPath)) : string.Empty;

        private void Try(string what, Action work)
        {
            try
            {
                work();
            }
            catch (Exception trouble) when (trouble is IOException || trouble is UnauthorizedAccessException)
            {
                log($"The small games in {ownPath} cannot be {what}: {trouble.Message}");
            }
        }
    }
}
