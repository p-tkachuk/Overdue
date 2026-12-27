using System.Numerics;

namespace Overdue.Levels
{
    /// <summary>
    /// What a dialog, a talk or a battle sends somebody to do: to go to a place, or after somebody. Made by who sends
    /// him; from then on only the part Walks writes in it.
    /// </summary>
    public sealed class Errand
    {
        /// <summary>Where he goes. When he goes after somebody: where that one was in the last tick.</summary>
        public Vector3 Place { get; set; }

        /// <summary>After whom he goes until he touches him; null when he goes to a place.</summary>
        public Entity After { get; set; }

        /// <summary>How near to the place he has to come, in units over the ground.</summary>
        public float Reach { get; set; }

        /// <summary>Whether he is put on the place itself once he is that near.</summary>
        public bool IsExact { get; set; }

        /// <summary>The yaw to which he turns there, in degrees; null to stay as he came.</summary>
        public float? Yaw { get; set; }

        public bool IsRunning { get; set; }

        /// <summary>
        /// Whether nothing makes him stop, step aside or go round, as in a battle, where everybody has his place.
        /// </summary>
        public bool IsStraight { get; set; }

        /// <summary>Whether he is there, and only turns.</summary>
        public bool IsThere { get; set; }
    }
}
