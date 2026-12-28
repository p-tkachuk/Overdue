using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Battles
{
    /// <summary>The way of somebody who was sent to a spot.</summary>
    internal sealed class BodyWay
    {
        // So long a step may take, in ticks, with those in which a scene has him.
        private const int LONGEST = 99;

        private readonly bool isStep;
        private readonly int finishedBefore;
        private int ticks;

        /// <summary>He has just been sent.</summary>
        /// <param name="isStep">Whether he is not waited for longer than a step may take.</param>
        public BodyWay(Fighter who, bool isStep, Action then)
        {
            Who = who;
            Body = who.Body;
            End = who.Spot.Place;
            Then = then;
            this.isStep = isStep;
            finishedBefore = Finished;
        }

        public Fighter Who { get; }

        public Entity Body { get; }

        /// <summary>The place to which he was sent. His spot can be another one by now.</summary>
        public Vector3 End { get; }

        /// <summary>What waits for him to be there.</summary>
        public Action Then { get; }

        public bool IsThere => Finished > finishedBefore;

        public bool IsTooLong => isStep && ticks >= LONGEST;

        private int Finished => Body.Walk?.Finished ?? 0;

        /// <summary>A tick has gone by, whether he has walked in it or not.</summary>
        public void Count() => ticks++;
    }
}
