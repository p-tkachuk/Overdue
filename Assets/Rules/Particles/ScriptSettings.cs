using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Particles
{
    /// <summary>What the words of a script say that are settings of a generator, all but that of its picture.</summary>
    internal static class ScriptSettings
    {
        // The numbers of the two ways to blend that lie over what is behind, and of the tests of depth.
        private const int ITS_ALPHA = 0x0302;
        private const int THE_REST = 0x0303;
        private const int BEHIND = 0x204;
        private const int ALWAYS = 0x207;

        // How many numbers a direction has.
        private const int AXES = 3;

        // Where a number stands behind the word.
        private const int THIRD = 2;
        private const int FOURTH = 3;

        private static readonly IReadOnlyDictionary<string, Setting> SETTINGS = new Dictionary<string, Setting>
        {
            ["genblend"] = new Setting(2, (generator, numbers) =>
                generator.Blend = numbers[0] == ITS_ALPHA && numbers[1] == THE_REST
                    ? PatchBlend.Mixes : PatchBlend.Adds),
            ["gendepth"] = new Setting(2, (generator, numbers) =>
                generator.Depth = numbers[1] == BEHIND ? PatchDepth.Behind
                    : numbers[1] == ALWAYS ? PatchDepth.Always : PatchDepth.Before),
            ["genloop"] = new Setting(1, (generator, numbers) => generator.RunsOnce = numbers[0] == 1.0),
            ["genrandloop"] = new Setting(2, (generator, numbers) =>
            {
                generator.BeginsAnew = true;
                generator.SoonestNewBeginning = Whole(numbers[0]);
                generator.LatestNewBeginning = Whole(numbers[1]);
            }),
            ["genflowmod"] = new Setting(1, (generator, numbers) => generator.FlowBy = (FlowBy)Whole(numbers[0])),
            ["genvol"] = new Setting(AXES, (generator, numbers) =>
            {
                generator.BoxAxes = new Vector3(Mark(numbers[0]), Mark(numbers[1]), Mark(numbers[THIRD]));
                generator.FlowsByBox = numbers[FOURTH] != 0.0;
            }, 1),
            ["genfollow"] = new Setting(1, (generator, numbers) => generator.Follows = numbers[0] != 0.0),
            ["genaccel"] = new Setting(AXES, (generator, numbers) =>
                generator.Pull = new Vector3((float)numbers[0], (float)numbers[1], (float)numbers[THIRD])),
            ["genresist"] = new Setting(1, (generator, numbers) => generator.Resistance = (float)numbers[0]),
            ["genvartime"] = new Setting(1, (generator, numbers) => generator.Haste = (float)numbers[0]),
            ["genrotate"] = new Setting(THIRD + 1, (generator, numbers) =>
            {
                generator.LeastTurns = (float)numbers[0];
                generator.MostTurns = (float)numbers[1];
                generator.BeginsTurned = numbers[THIRD] != 0.0;
            }),
            ["gennorm"] = new Setting(1, (generator, numbers) => generator.Facing = (Facing)Whole(numbers[0])),
            ["genflicker"] = new Setting(2, (generator, numbers) =>
            {
                generator.HiddenPercent = (float)numbers[0];
                generator.FlickersTogether = numbers[1] != 0.0;
            }),
        };

        /// <summary>Does what a line says, when its word is one of these.</summary>
        /// <returns>False when it is not, or when the line lacks a number.</returns>
        public static bool TryTake(in ScriptLine line, Generator generator)
        {
            if (!SETTINGS.TryGetValue(line.Word, out Setting setting)
                || !line.TryReadNumbers(1, setting.Count, setting.More, out double[] numbers))
            {
                return false;
            }

            setting.Take(generator, numbers);
            return true;
        }

        /// <summary>A number without what is behind its point.</summary>
        public static int Whole(double number) => (int)Math.Clamp(number, int.MinValue, int.MaxValue);

        private static float Mark(double number) => number != 0.0 ? 1f : 0f;

        private sealed class Setting
        {
            public Setting(int count, Action<Generator, double[]> take, int more = 0)
            {
                Count = count;
                Take = take;
                More = more;
            }

            /// <summary>How many numbers it needs.</summary>
            public int Count { get; }

            /// <summary>How many more it can have.</summary>
            public int More { get; }

            public Action<Generator, double[]> Take { get; }
        }
    }
}
