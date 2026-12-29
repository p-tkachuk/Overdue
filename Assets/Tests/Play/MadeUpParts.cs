using System;
using System.IO;
using Overdue.Play;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>The parts of the game, made to read made-up files.</summary>
    internal static class MadeUpParts
    {
        /// <param name="log">Gets the lines one at a time, though the parts have several threads.</param>
        /// <param name="tables">Null for a game without any.</param>
        /// <param name="choices">The player's; null for those at the start.</param>
        public static Parts Of(
            MadeUpFiles files, Action<string> log, MadeUpTables tables = null, Choices choices = null)
        {
            string nowhere = Path.Combine(Path.GetTempPath(), "overdue-play-" + Guid.NewGuid().ToString("N"));
            var oneAtATime = new object();
            return new Parts(files, tables ?? new MadeUpTables(), nowhere, line =>
            {
                lock (oneAtATime)
                {
                    log(line);
                }
            }, choices);
        }
    }
}
