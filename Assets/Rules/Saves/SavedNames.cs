using System;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>What has a name in the program and a number in a save.</summary>
    internal static class SavedNames
    {
        // By their numbers.
        private static readonly Stops[] STOPS = { Stops.Nothing, Stops.Zone, Stops.Box, Stops.Body };
        private static readonly Stage[] STAGES = { Stage.Away, Stage.Home, Stage.Leaving, Stage.Returning };

        /// <summary>A number that stands for nothing is as good as that for nothing.</summary>
        public static Stops StopsOf(int number) =>
            number >= 0 && number < STOPS.Length ? STOPS[number] : Stops.Nothing;

        public static int NumberOf(Stops stops) => Array.IndexOf(STOPS, stops);

        /// <summary>What stands nowhere is at home.</summary>
        public static Stage StageOf(int number) =>
            number >= 0 && number < STAGES.Length ? STAGES[number] : Stage.Home;

        public static int NumberOf(Stage stage) => Array.IndexOf(STAGES, stage);
    }
}
