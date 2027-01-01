using Overdue.Chance;
using Overdue.Files;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Sounds;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>Makes the part that the tests look at.</summary>
    internal static class SoundsUnderTest
    {
        public static ISoundFiles CreateFiles(IGameFiles files, Choices choices = null) =>
            new SoundFiles(files, choices);

        public static ISounds Create(
            IKept<Sound> sounds, IGameFiles files, ISettings settings, Clock clock, Dice dice, Heard heard,
            Choices choices = null) =>
            new SoundSystem(sounds, files, settings, clock, dice, heard, choices);
    }
}
