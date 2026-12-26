using System;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Particles
{
    /// <summary>
    /// What a script says of one of its generators. Filled by <see cref="GeneratorDraft"/>, and then it never
    /// changes.
    /// </summary>
    internal sealed class Generator
    {
        private const string USUAL_PICTURE = "particles/_default.png";

        // By a side of the box or a speed of so many units as much flows as the rows say.
        private const float USUAL_FLOW = 100f;

        /// <summary>The picture of its particles, as the script names it.</summary>
        public string Picture { get; set; } = USUAL_PICTURE;

        public PatchBlend Blend { get; set; } = PatchBlend.Adds;

        public PatchDepth Depth { get; set; } = PatchDepth.InFront;

        /// <summary>Whether it has finished after one cycle.</summary>
        public bool RunsOnce { get; set; }

        /// <summary>Whether it makes the whole script begin anew by chance.</summary>
        public bool BeginsAnew { get; set; }

        /// <summary>The time in its cycle at which it does so is between these two, in milliseconds.</summary>
        public int SoonestNewBeginning { get; set; }

        public int LatestNewBeginning { get; set; }

        public FlowBy FlowBy { get; set; }

        /// <summary>1 for each axis along which particles begin anywhere in the box, and 0 for the others.</summary>
        public Vector3 BoxAxes { get; set; }

        /// <summary>Whether more flows out of a larger box.</summary>
        public bool FlowsByBox { get; set; }

        /// <summary>Whether its particles go along with the emitter.</summary>
        public bool Follows { get; set; }

        /// <summary>What pulls at its particles, in units a second each second.</summary>
        public Vector3 Pull { get; set; }

        /// <summary>Which part of their speed the air takes from them in a second.</summary>
        public float Resistance { get; set; }

        /// <summary>How they fly by these two.</summary>
        public Flight Flight { get; set; }

        /// <summary>By how much the life of some goes faster at most.</summary>
        public float Haste { get; set; }

        /// <summary>How many times they turn in a second is between these two.</summary>
        public float LeastTurns { get; set; }

        public float MostTurns { get; set; }

        /// <summary>Whether they begin with any turn.</summary>
        public bool BeginsTurned { get; set; }

        public Facing Facing { get; set; }

        /// <summary>How many of a hundred are hidden in a frame.</summary>
        public float HiddenPercent { get; set; }

        /// <summary>Whether they are hidden all together or each by itself.</summary>
        public bool FlickersTogether { get; set; }

        /// <summary>By the age of a particle, from 0 to 255.</summary>
        public Rows Alpha { get; set; }

        /// <summary>By the age of a particle: red, green and blue, from 0 to 255.</summary>
        public Rows Color { get; set; }

        /// <summary>By the age of a particle: half the width of its patch.</summary>
        public Rows Radius { get; set; }

        /// <summary>By the age of a particle: the left, upper, right and lower edge of its part of a picture.</summary>
        public Rows Part { get; set; }

        public Flow Flow { get; set; }

        /// <summary>By the time in the cycle: how many come at once.</summary>
        public Rows Bursts { get; set; }

        /// <summary>By the time in the cycle: two angles to the direction of the emitter, in degrees.</summary>
        public Rows Angles { get; set; }

        /// <summary>By the time in the cycle: two speeds.</summary>
        public Rows Speeds { get; set; }

        /// <summary>How long a particle lives, in milliseconds.</summary>
        public int Life { get; set; }

        /// <summary>After how many milliseconds it begins from the beginning, or has finished.</summary>
        public int Cycle { get; set; }

        /// <summary>Whether anything can ever come out of it.</summary>
        public bool DoesAnything => Life > 0 && Cycle > 0;

        public bool HasBox => BoxAxes != Vector3.Zero;

        public bool Turns => LeastTurns != 0f || MostTurns != 0f || BeginsTurned;

        /// <summary>Less than one in a hundred is nothing.</summary>
        public bool Flickers => HiddenPercent >= 1f;

        /// <summary>How many times as much flows out as its rows say.</summary>
        public double FlowTimes(in EmitterMove move)
        {
            Vector3 size = Vector3.Abs(move.Highest - move.Lowest) / USUAL_FLOW;
            float byBox = !FlowsByBox ? 1f
                : (BoxAxes.X != 0f ? size.X : 1f) * (BoxAxes.Y != 0f ? size.Y : 1f) * (BoxAxes.Z != 0f ? size.Z : 1f);
            float speed = move.Speed / USUAL_FLOW;
            return byBox * FlowBy switch
            {
                FlowBy.Speed => speed,
                FlowBy.SpeedSquared => speed * speed,
                FlowBy.GettingFaster => MathF.Max(move.Growth, 0f),
                _ => 1f,
            };
        }
    }

    /// <summary>How the flow of a generator goes by how the emitter moves. The numbers are the script's.</summary>
    internal enum FlowBy
    {
        Nothing = 0,
        Speed = 1,
        SpeedSquared = 2,

        /// <summary>How fast its speed along its direction grows.</summary>
        GettingFaster = 3,
    }
}
