using System;
using Overdue.Battles;
using Overdue.Files;

namespace Overdue.Tests
{
    /// <summary>The only place that names the class under test.</summary>
    internal static class BattleFilesUnderTest
    {
        public static IBattleFiles Of(IGameFiles files, Action<string> log) => new BattleFiles(files, log);
    }
}
