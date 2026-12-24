using Overdue.Cutscenes;

namespace Overdue.Tests
{
    internal static class CutscenesUnderTest
    {
        public static ICutscenes Create() => new CutsceneSystem();
    }
}
