using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>The sounds of the pages and of the signs. All are heard alike wherever the player is.</summary>
    internal static class ScreenSounds
    {
        /// <summary>Something has been done.</summary>
        public const string OKAY = "ui/gen/ui_gen_okay.wav";

        /// <summary>The player points at something else.</summary>
        public const string MOVE = "ui/gen/ui_gen_movesel3.wav";

        /// <summary>A goal is new.</summary>
        public const string ALERT = "ui/gen/ui_gen_alert.wav";

        /// <summary>Somebody has another level.</summary>
        public const string LEVEL = "player/level_up.wav";

        public static void Play(IMachine machine, string sound) =>
            machine.Play(SoundCue.Everywhere(sound, 1f, false, SoundKind.Interface));
    }
}
