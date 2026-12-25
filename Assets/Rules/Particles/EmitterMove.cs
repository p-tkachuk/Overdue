using System;
using System.Numerics;

namespace Overdue.Particles
{
    /// <summary>How an emitter goes in one frame, and what else new particles go by.</summary>
    internal readonly struct EmitterMove
    {
        private readonly Vector3 from;
        private readonly Vector3 to;
        private readonly double length;
        private readonly double rest;

        /// <param name="length">How long the frame is, in milliseconds.</param>
        /// <param name="rest">
        /// How much of a millisecond has passed at its end that only counts with the next frame.
        /// </param>
        public EmitterMove(Emitter emitter, double length, double rest)
        {
            from = emitter.PlaceBefore;
            to = emitter.Place;
            Direction = emitter.Direction;
            Speed = emitter.Speed;
            Growth = emitter.Growth;
            Lowest = emitter.Lowest;
            Highest = emitter.Highest;
            this.length = length;
            this.rest = rest;
        }

        /// <summary>Where it points at the end of the frame, 1 long.</summary>
        public Vector3 Direction { get; }

        /// <summary>In units a second.</summary>
        public float Speed { get; }

        /// <summary>How much faster it gets along its direction, in units a second each second.</summary>
        public float Growth { get; }

        /// <summary>The corners of the box in which particles can begin, around the emitter.</summary>
        public Vector3 Lowest { get; }

        public Vector3 Highest { get; }

        /// <summary>Where it was so many milliseconds before the last full one of the frame.</summary>
        public Vector3 PlaceBefore(int milliseconds) => length > 0.0
            ? Vector3.Lerp(to, from, (float)Math.Clamp((milliseconds + rest) / length, 0.0, 1.0)) : to;
    }
}
