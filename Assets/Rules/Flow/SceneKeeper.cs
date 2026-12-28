using System;
using Overdue.Levels;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Flow
{
    /// <summary>
    /// Keeps the game as it is when a scene begins, so that the scene can be watched once more: as a save, and with a
    /// place in our list. Both files are written behind the game.
    /// </summary>
    internal sealed class SceneKeeper
    {
        // In the comment of its save, between the title of a scene and its script.
        private const string LINE_FEED = "\n";

        private readonly OwnFiles ownFiles;
        private readonly ISaves saves;
        private readonly SeenList seenList;
        private readonly WorkBehind behind;

        /// <param name="seenList">Gets each scene whose save was written, from another thread.</param>
        public SceneKeeper(OwnFiles ownFiles, ISaves saves, SeenList seenList, Action<string> log)
        {
            this.ownFiles = ownFiles;
            this.saves = saves;
            this.seenList = seenList;
            behind = new WorkBehind(log);
        }

        /// <summary>
        /// Saves for a scene that begins, into the slot of its number. The save has the game as it is now, whatever
        /// becomes of it before the file is written.
        /// </summary>
        public void Keep(Story story, Level level, SeenScene scene)
        {
            byte[] save = saves.Write(story, level, scene.Title + LINE_FEED + scene.Script);
            string path = SavePath.Of(SavePath.GAMES_OWN, scene.Number);
            behind.Add($"Keeping the scene {scene.Number}", () =>
            {
                if (ownFiles.TryWrite(path, save))
                {
                    seenList.Add(scene);
                }
            });
        }

        /// <summary>
        /// Waits until the files of all scenes are written that were kept, or could not be. Before that nobody may look
        /// for one of them, nor for our list.
        /// </summary>
        public void AwaitFiles() => behind.Wait();
    }
}
