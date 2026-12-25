using System;
using System.Numerics;
using Overdue.Collision;
using Overdue.Maps;

namespace Overdue.Sounds
{
    /// <summary>What the walls between the ear and a sound leave of it, in one frame.</summary>
    internal sealed class Walls
    {
        // Up to this many units of wall take nothing away, and more than the second number take no more than it.
        private const float THIN = 8f;
        private const float THICK = 512f;
        private const float MOST_TAKEN = 0.9f;

        // The seconds in which what is left of a change becomes about a third. After a tenth of a second there is
        // little left of it, and after a quarter nothing that could be heard.
        private const float SETTLING = 0.04f;

        private static readonly Obstacles WALLS = new Obstacles(Matter.Solid, Matter.None);

        private ISpace space;

        /// <summary>Where it is heard from.</summary>
        public Vector3 Ear { get; private set; }

        /// <summary>How much of the way to a new loudness is made in this frame.</summary>
        public float Settled { get; private set; }

        /// <param name="space">Null while there is no level.</param>
        public void Frame(Vector3 ear, ISpace space, float seconds)
        {
            Ear = ear;
            this.space = space;
            Settled = 1f - MathF.Exp(-seconds / SETTLING);
        }

        /// <summary>The share that is left of a sound at a place. It takes up to two lines through the map.</summary>
        public float Leave(Vector3 place)
        {
            if (space == null)
            {
                return 1f;
            }

            Meeting there = space.Move(Ear, place, Vector3.Zero, Vector3.Zero, WALLS);
            if (!there.IsStopped)
            {
                return 1f;
            }

            Meeting back = space.Move(place, Ear, Vector3.Zero, Vector3.Zero, WALLS);
            if (!back.IsStopped)
            {
                return 1f;
            }

            float thickness = Vector3.Distance(there.Place, back.Place);
            return 1f - MOST_TAKEN * Shares.Of((thickness - THIN) / (THICK - THIN));
        }
    }
}
