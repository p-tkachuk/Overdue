using System;
using Overdue.Showing;
using Overdue.Unity.Sounds;

namespace Overdue.Tests
{
    /// <summary>The class that is tested, made in this one place.</summary>
    internal static class OutputUnderTest
    {
        public static ISoundOutput Make(string unpacked, Action<string> log) => new SoundOutput(unpacked, log);
    }
}
