using System.Numerics;
using Overdue.Levels;

namespace Overdue.Battles
{
    /// <summary>The box round which a ring or a cross stands.</summary>
    internal readonly struct MarkBox
    {
        /// <param name="lowest">Its corner with the lowest numbers.</param>
        /// <param name="highest">The one with the highest.</param>
        public MarkBox(Vector3 lowest, Vector3 highest)
        {
            Middle = (lowest + highest) / 2f;
            Size = new Vector2(highest.X - lowest.X, highest.Y - lowest.Y);
        }

        public Vector3 Middle { get; }

        /// <summary>How wide it is in x and in y.</summary>
        public Vector2 Size { get; }

        /// <summary>The one of somebody, where he is now.</summary>
        public static MarkBox Of(Entity body) =>
            new MarkBox(body.Place + body.Lowest, body.Place + body.Highest);
    }
}
