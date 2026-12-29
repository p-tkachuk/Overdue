using Overdue.Cutscenes;
using Overdue.Settings;

namespace Overdue.Tests
{
    internal static class CutscenesUnderTest
    {
        public static ICutscenes Create(Choices choices = null) => new CutsceneSystem(choices);
    }
}
