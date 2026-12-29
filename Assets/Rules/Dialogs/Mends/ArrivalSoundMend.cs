using System.Collections.Generic;
using System.Linq;
using static Overdue.Dialogs.Written;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Has the helper who appears before the leader come and go with her sounds in the one place where the dialogs
    /// leave them out. Everywhere else she comes with a sound and a hum that lasts, and goes with that sound and the
    /// hum's end. What she is heard with between the two differs from place to place, and is not added.
    /// </summary>
    internal static class ArrivalSoundMend
    {
        private const string FILE = "slounge";

        private const string COMES = "AI_SpawnEntity", GOES = "AI_DestroyEntity", WHO = "@fatima_handle";
        private const string PLAYS = "playsound", LOOPS = "loopsound", ENDS = "stopsound";
        private const string SOUND = "cine/fatima/Fatima_amb_end_a.wav";
        private const string HUM = "battle/character_boots_com/boots_fat_screen_loop.wav";

        public static void Apply(MendedFile file)
        {
            if (!file.Is(FILE))
            {
                return;
            }

            foreach (SwitchEntry entry in file.Switches.ToArray())
            {
                // An entry that has one of her sounds is as it was meant.
                if (entry.AllCommands().Any(IsHerWay) && !entry.AllCommands().Any(IsHerSound))
                {
                    file.Change(entry, WithSounds);
                }
            }
        }

        private static IEnumerable<SwitchCommand> WithSounds(SwitchCommand command) =>
            command.Says(COMES, WHO) ? new[] { command, Line($"{PLAYS} {SOUND}"), Line($"{LOOPS} {HUM}") }
            : command.Says(GOES, WHO) ? new[] { Line($"{PLAYS} {SOUND}"), Line($"{ENDS} {HUM}"), command }
            : Just(command);

        private static bool IsHerWay(SwitchCommand command) => command.Says(COMES, WHO) || command.Says(GOES, WHO);

        private static bool IsHerSound(SwitchCommand command) =>
            command.Says(PLAYS, SOUND) || command.Says(LOOPS, HUM) || command.Says(ENDS, HUM);
    }
}
