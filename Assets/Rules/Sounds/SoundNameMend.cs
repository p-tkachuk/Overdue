using System;
using System.Collections.Generic;

namespace Overdue.Sounds
{
    /// <summary>
    /// Says which file is meant by a name that the game's data misspells, or under which it was called before. Only
    /// where the name itself tells; where somebody would have to choose a sound, there is none.
    /// </summary>
    internal static class SoundNameMend
    {
        // Pieces of paths as the data has them, and as the files have them. Of each path the first one counts.
        private static readonly (string Wrong, string Right)[] PIECES =
        {
            ("mac_bigdoor_", "mac_bigdoors_"),
            ("atm_ligthbreeze_", "atm_lightbreeze_"),
            ("veh_hovering2.", "veh_hovering1."),
            ("global/roomtone_beep_", "maps/mac/mac_roomtone_beep_"),
            ("e399/22k/arcstart.", "cine/bricks_misc/arcstart."),
            ("sscoolsite30.", "sscoolsite3."),
            ("bricks_combat_5_0.", "bricks_combat_5_0_boss."),
            ("monster_wallclam_pain_1.", "monster_wallclam_pain."),
            ("monster_bipidri_death.", "monster_bipidri_die."),

            // Those who are of a kind that has its sounds under another one's name.
            ("monster_hivefighter_larger", "monster_hivefighter"),
            ("monster_hivefighter_smaller", "monster_hivefighter"),
            ("monster_kor_knightb", "monster_kor_knighta"),
            ("monster_dettag2_com", "monster_dettag2"),
        };

        /// <summary>The paths to look at when there is none of those that a name means.</summary>
        /// <param name="paths">In small letters.</param>
        public static IEnumerable<string> Of(IEnumerable<string> paths)
        {
            foreach (string path in paths)
            {
                int index = Array.FindIndex(PIECES, one => path.Contains(one.Wrong, StringComparison.Ordinal));
                if (index >= 0)
                {
                    yield return path.Replace(PIECES[index].Wrong, PIECES[index].Right, StringComparison.Ordinal);
                }
            }
        }
    }
}
