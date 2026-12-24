using System.Linq;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Lines of a table of classes, and a table with one class for each thing that the tests use.</summary>
    internal static class MadeUpTable
    {
        /// <summary>A line with all of its 24 fields.</summary>
        /// <param name="box">The six numbers of the box, with bars between them.</param>
        public static string Line(
            string name, string word = "general", string model = "models/box.md2", string scale = "1|1|1",
            string box = "-8|-8|0|8|8|16", string solid = "1", string gait = "0|0", string speed = "0",
            string lamp = "0", string sequence = "none", string description = "something") =>
            string.Join(
                "|", name, model, scale, word, box, "noshadow", solid, gait, speed, lamp, "0", sequence, "0", "0",
                "none", description);

        public static IKinds Read(params string[] lines) =>
            LevelsUnderTest.Kinds(new TableFile(string.Concat(lines.Select(line => line + "\r\n"))));

        /// <summary>A crate, a coin, a trunk, a clerk, a bird, a rat, a ghost, a lantern, a hero.</summary>
        public static IKinds Few() => Read(
            Line("Crate"),
            Line("coin", "pickup", solid: "0"),
            Line("trunk", "container"),
            Line(
                "clerk", "char", "models/clerk/clerk.mda!SUIT", box: "-16|-16|0|16|16|64", gait: "60|180", speed: "6"),
            Line("bird", "charfly", gait: "50|90", speed: "9"),
            Line("rat", "scavenger"),
            Line("ghost", "noclip", solid: "0"),
            Line("lantern", scale: "2|3|4", lamp: "1"),
            Line("hero", "playerchar", sequence: "7:1"));
    }
}
