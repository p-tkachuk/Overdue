using System.Numerics;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Particles
{
    /// <summary>
    /// What a plume comes out of: a spot on an entity, or its place. It stands still between two calls, wherever the
    /// entity goes.
    /// </summary>
    internal sealed class Emitter
    {
        private readonly Entity entity;
        private readonly SpotFinder spots;

        // In how many frames in a row it was seen to stand somewhere: a speed takes two, and to get faster takes three.
        private int framesKnown;
        private float speedAhead;

        public Emitter(Entity entity, SpotFinder spots)
        {
            this.entity = entity;
            this.spots = spots;
        }

        public Vector3 Place { get; private set; }

        /// <summary>Which way particles come out, 1 long.</summary>
        public Vector3 Direction { get; private set; } = Vector3.UnitZ;

        /// <summary>Where the model of the entity is drawn, by which all of the plume is sorted.</summary>
        public Vector3 ModelPlace { get; private set; }

        /// <summary>Where it stood in the last frame; where it stands now when that is not known.</summary>
        public Vector3 PlaceBefore { get; private set; }

        /// <summary>How fast it went there, in units a second.</summary>
        public float Speed { get; private set; }

        /// <summary>By how much it got faster along its direction, in units a second each second.</summary>
        public float Growth { get; private set; }

        /// <summary>The corners of the entity's box around the emitter.</summary>
        public Vector3 Lowest { get; private set; }

        public Vector3 Highest { get; private set; }

        /// <summary>Goes with the entity in a frame.</summary>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        /// <param name="seconds">How long the frame is.</param>
        public void Follow(float share, float seconds)
        {
            Vector3 before = Place;
            FindPlace(share);
            Vector3 velocity = (Place - before) / seconds;
            float ahead = Vector3.Dot(velocity, Direction);
            if (framesKnown > 0)
            {
                PlaceBefore = before;
                Speed = velocity.Length();
                Growth = framesKnown > 1 ? (ahead - speedAhead) / seconds : 0f;
                speedAhead = ahead;
            }

            // More makes no difference.
            framesKnown = framesKnown < 2 ? framesKnown + 1 : framesKnown;
        }

        /// <summary>Stands where the entity is now, and forgets where it was.</summary>
        public void Stand(float share)
        {
            FindPlace(share);
            Lose();
        }

        /// <summary>Forgets where it was, as nobody goes with the entity for a while.</summary>
        public void Lose() => framesKnown = 0;

        private void FindPlace(float share)
        {
            Look look = entity.Look;
            Vector3 place = Drawn.PlaceOf(entity, share);
            ModelPlace = place + look.Offset;
            if (spots.TryFind(
                place, Drawn.AnglesOf(entity, share), Drawn.ScaleOf(entity, share), out Spot spot))
            {
                Place = spot.Middle;
                Direction = spot.Out;
            }
            else
            {
                Place = place;
                Direction = Vector3.UnitZ;
            }

            PlaceBefore = Place;
            Speed = 0f;
            Growth = 0f;
            EntityKind kind = entity.Kind;
            Lowest = kind != null ? kind.Lowest * look.Scale : Vector3.Zero;
            Highest = kind != null ? kind.Highest * look.Scale : Vector3.Zero;
        }
    }
}
