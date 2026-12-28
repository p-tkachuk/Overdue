using System;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Sounds;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>Makes what is tested. This is the only file of the tests that knows the names of the classes.</summary>
    internal static class VoiceUnderTest
    {
        public static IMusic CreateMusic(ISounds sounds, Clock clock) => new MusicPlace(sounds, clock);

        public static IMusic CreateMusic(ISounds sounds, Clock clock, float secondsToCome, float secondsToGo) =>
            new MusicPlace(sounds, clock, secondsToCome, secondsToGo);

        public static IFaces CreateFaces(Clock clock) => new FaceSystem(clock);

        public static IVoices CreateVoices(
            IGameFiles files, ISounds sounds, IFaces faces, ISettings settings, Clock clock) =>
            new VoiceSystem(files, sounds, faces, settings, clock);

        /// <returns>What it does once a frame.</returns>
        public static Action AddCommands(
            ISounds sounds, IMusic music, Heard heard, Clock clock, Func<Level> level, Overdue.Asking.ICommands dialogs,
            Overdue.Asking.ICommands console)
        {
            var commands = new SoundCommands(sounds, music, heard, clock, level);
            commands.Add(dialogs, console);
            return commands.Frame;
        }
    }
}
