using System;
using System.IO;
using Overdue.Play;

namespace Overdue.Tests
{
    /// <summary>The parts of the game, made to read made-up files.</summary>
    internal static class MadeUpParts
    {
        public static Parts Of(MadeUpFiles files, Action<string> log)
        {
            string nowhere = Path.Combine(Path.GetTempPath(), "overdue-play-" + Guid.NewGuid().ToString("N"));
            return new Parts(files, new MadeUpTables(), nowhere, log);
        }
    }
}
