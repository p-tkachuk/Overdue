using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Particles
{
    /// <summary>A generator while its lines are read.</summary>
    internal sealed class GeneratorDraft
    {
        private const string PICTURE = "gentexture";
        private const float MOST = 255f;
        private const float STRAIGHT_BACK = 180f;

        // The bits of one part of a colour, and where red begins, which is the highest.
        private const uint PART = 0xFF;
        private const int RED_AT = 16;
        private const int GREEN_AT = 8;

        private const int THIRD = 2;
        private const int FOURTH = 3;

        private static readonly Func<double[], Vector4> ONE = numbers => new Vector4((float)numbers[0], 0f, 0f, 0f);

        private static readonly Func<double[], Vector4> WHOLE =
            numbers => new Vector4(ScriptSettings.Whole(numbers[0]), 0f, 0f, 0f);

        private static readonly Func<double[], Vector4> TWO =
            numbers => new Vector4((float)numbers[0], (float)numbers[1], 0f, 0f);

        private static readonly Func<double[], Vector4> FOUR = numbers => new Vector4(
            (float)numbers[0], (float)numbers[1], (float)numbers[THIRD], (float)numbers[FOURTH]);

        private readonly Generator generator = new Generator();
        private readonly RowDraft alpha = new RowDraft(1, WHOLE);
        private readonly RowDraft color = new RowDraft(1, ColorOf);
        private readonly RowDraft radius = new RowDraft(1, ONE);
        private readonly RowDraft part = new RowDraft(FOURTH + 1, FOUR);
        private readonly RowDraft flow = new RowDraft(1, ONE, 0.0);
        private readonly RowDraft burst = new RowDraft(1, WHOLE, 1.0);
        private readonly RowDraft angle = new RowDraft(2, TWO);
        private readonly RowDraft speed = new RowDraft(2, TWO);
        private readonly IReadOnlyDictionary<string, RowDraft> drafts;

        public GeneratorDraft()
        {
            drafts = new Dictionary<string, RowDraft>
            {
                ["alpha"] = alpha,
                ["color"] = color,
                ["radius"] = radius,
                ["texture"] = part,
                ["flow"] = flow,
                ["burst"] = burst,
                ["angle"] = angle,
                ["initvel"] = speed,
            };
        }

        /// <summary>Takes a line that is about this generator.</summary>
        /// <returns>False for one that breaks the script.</returns>
        public bool TryTake(in ScriptLine line)
        {
            if (drafts.TryGetValue(line.Word, out RowDraft draft))
            {
                return draft.TryTake(line);
            }

            if (line.Word != PICTURE)
            {
                return ScriptSettings.TryTake(line, generator);
            }

            generator.Picture = line.Text;
            return line.Text != null;
        }

        /// <summary>The generator. Nothing more can be taken after that.</summary>
        public Generator Finish()
        {
            Rows flows = flow.FinishOr(Vector4.Zero);
            generator.Alpha = alpha.FinishOr(new Vector4(MOST));
            generator.Color = color.FinishOr(new Vector4(MOST));
            generator.Radius = radius.FinishOr(Vector4.One);
            generator.Part = part.FinishOr(new Vector4(0f, 0f, 1f, 1f));
            generator.Flow = new Flow(flows);
            generator.Bursts = burst.Finish();
            generator.Angles = angle.FinishOr(new Vector4(0f, STRAIGHT_BACK, 0f, 0f));
            generator.Speeds = speed.FinishOr(Vector4.Zero);
            generator.Flight = new Flight(generator.Pull, generator.Resistance);
            generator.Life = LastOf(generator.Alpha, generator.Color, generator.Radius, generator.Part);
            generator.Cycle = LastOf(flows, generator.Bursts, generator.Angles, generator.Speeds);
            return generator;
        }

        private static Vector4 ColorOf(double[] numbers)
        {
            var bits = (uint)Math.Clamp(numbers[0], 0.0, uint.MaxValue);
            return new Vector4((bits >> RED_AT) & PART, (bits >> GREEN_AT) & PART, bits & PART, 0f);
        }

        private static int LastOf(Rows first, Rows second, Rows third, Rows fourth) =>
            Math.Max(Math.Max(first.End, second.End), Math.Max(third.End, fourth.End));
    }
}
