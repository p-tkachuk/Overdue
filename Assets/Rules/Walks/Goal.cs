using System.Numerics;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>Where somebody goes, and how.</summary>
    internal readonly struct Goal
    {
        private Goal(Vector3 place, float reach, Entity whom, bool isRunning, bool isStraight)
        {
            Place = place;
            Reach = reach;
            Whom = whom;
            IsRunning = isRunning;
            IsStraight = isStraight;
        }

        public Vector3 Place { get; }

        /// <summary>
        /// One who is nearer than this over the ground has come there; 0 when he has to come to the place itself.
        /// </summary>
        public float Reach { get; }

        /// <summary>The one who stands there and to whom he goes; null when it is only a place.</summary>
        public Entity Whom { get; }

        public bool IsRunning { get; }

        /// <summary>Whether nothing stops him and nothing turns him aside.</summary>
        public bool IsStraight { get; }

        public static Goal Of(Errand errand) => new Goal(
            errand.Place, errand.IsExact ? 0f : errand.Reach, errand.After, errand.IsRunning, errand.IsStraight);

        /// <summary>The corner of his path.</summary>
        public static Goal OfPath(WalkState walk, Corner corner) =>
            new Goal(corner.Entity.Place, corner.Reach, null, walk.IsRunning, false);
    }
}
