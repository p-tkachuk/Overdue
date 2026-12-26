using System;
using Overdue.Asking;

namespace Overdue.Scenes
{
    /// <summary>
    /// A table of commands, for those that are about the level that is played. Without one they do nothing.
    /// </summary>
    internal sealed class LevelTable
    {
        private readonly ICommands table;
        private readonly Func<LevelScenes> played;

        /// <param name="played">Gives the scripts of the level; null while there is none.</param>
        public LevelTable(ICommands table, Func<LevelScenes> played)
        {
            this.table = table;
            this.played = played;
        }

        public void Add(string name, Action<LevelScenes, ICall> command) => table.Add(name, call =>
        {
            if (played() is LevelScenes scenes)
            {
                command(scenes, call);
            }
        });
    }
}
