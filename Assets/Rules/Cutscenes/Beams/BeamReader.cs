using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Cutscenes
{
    /// <summary>Reads the words that describe a beam.</summary>
    internal static class BeamReader
    {
        // A script's beam: its ends, and then how it looks.
        private const int SOURCE_SPOT = 0;
        private const int TARGET = 1;
        private const int TARGET_SPOT = 2;
        private const int LOOK = 3;

        // A dialog's beam names the source too, and the words for the ends stand elsewhere.
        private const int DIALOG_SOURCE_SPOT = 1;
        private const int DIALOG_TARGET_SPOT = 3;
        private const int DIALOG_LOOK = 4;

        private static readonly string[] NO_SPOT = { "", "0", "null" };

        /// <summary>The beam of a script's command; null when there are too few arguments.</summary>
        public static Beam FromScript(IReadOnlyList<string> arguments)
        {
            // The count of lightning's points may follow the look.
            if (arguments.Count < LOOK + BeamLook.WORDS)
            {
                return null;
            }

            string target = arguments[TARGET];
            return new Beam(
                new BeamLook(arguments.Skip(LOOK).ToArray()), Spot(arguments[SOURCE_SPOT]), Spot(arguments[TARGET_SPOT]),
                target, ActorOf(target));
        }

        /// <summary>The beam of a dialog's command; null when there are too few words.</summary>
        public static Beam FromDialog(IReadOnlyList<string> words)
        {
            if (words.Count < DIALOG_LOOK + BeamLook.WORDS)
            {
                return null;
            }

            return new Beam(
                new BeamLook(words.Skip(DIALOG_LOOK).Take(BeamLook.WORDS).ToArray()),
                Spot(words[DIALOG_SOURCE_SPOT]), Spot(words[DIALOG_TARGET_SPOT]), "", null);
        }

        private static string Spot(string word) =>
            NO_SPOT.Contains(word, StringComparer.OrdinalIgnoreCase) ? null : word;

        /// <summary>
        /// The actor a target names by its number, which counts from 1; null for a name or no actor's number.
        /// </summary>
        private static int? ActorOf(string target)
        {
            bool isNumber = target.Length > 0 && target[0] >= '0' && target[0] <= '9';
            int actor = NumberText.Whole(target) - 1;
            return isNumber && actor >= 0 && actor < CutsceneLimits.ACTORS ? actor : (int?)null;
        }
    }
}
