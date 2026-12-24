using System.Numerics;

namespace Overdue.Models
{
    /// <summary>
    /// How somebody stands in the map, as the level's record has it. For who asks where the model is.
    /// </summary>
    public readonly struct Stance
    {
        /// <param name="angles">Pitch, yaw and roll in degrees; a positive pitch looks down.</param>
        /// <param name="scale">Along the model's own axes.</param>
        /// <param name="offset">How far the model is moved from the place, along the map's axes.</param>
        /// <param name="scalesWhole">
        /// Whether the scale goes for the whole model and not only for what lies beyond the frame's corner. The caller
        /// sets it for a thing whose key "newscaling" has a number other than 0.
        /// </param>
        public Stance(
            Vector3 place, Vector3 angles, Vector3 scale, Vector3 offset = default, bool scalesWhole = false)
        {
            Place = place;
            Angles = angles;
            Scale = scale;
            Offset = offset;
            ScalesWhole = scalesWhole;
        }

        public Vector3 Place { get; }

        public Vector3 Angles { get; }

        public Vector3 Scale { get; }

        public Vector3 Offset { get; }

        public bool ScalesWhole { get; }
    }

    /// <summary>Where a model is in the map: it is scaled along its own axes, then turned, then moved.</summary>
    public readonly struct Standing
    {
        public Standing(Vector3 scale, Quaternion turn, Vector3 move)
        {
            Scale = scale;
            Turn = turn;
            Move = move;
        }

        public Vector3 Scale { get; }

        public Quaternion Turn { get; }

        public Vector3 Move { get; }

        /// <summary>Where a place of the model is in the map.</summary>
        public Vector3 InMap(Vector3 place) => Vector3.Transform(place * Scale, Turn) + Move;
    }

    /// <summary>
    /// A spot on somebody, which is a triangle of the model, in the map. What is stuck to it stands at
    /// <see cref="First"/>, faces towards <see cref="Second"/>, and its top is <see cref="Out"/>. What flies out of it,
    /// such as smoke, begins at <see cref="Middle"/>.
    /// </summary>
    public readonly struct Spot
    {
        public Spot(Vector3 first, Vector3 second, Vector3 third)
        {
            First = first;
            Second = second;
            Third = third;
        }

        /// <summary>Who sees the triangle's front sees the corners go clockwise.</summary>
        public Vector3 First { get; }

        public Vector3 Second { get; }

        public Vector3 Third { get; }

        public Vector3 Middle => (First + Second + Third) / 3f;

        /// <summary>The way out of the model, 1 long; straight up for a triangle without any size.</summary>
        public Vector3 Out
        {
            get
            {
                Vector3 across = Vector3.Cross(Third - First, Second - First);
                float length = across.Length();
                return length > 0f ? across / length : Vector3.UnitZ;
            }
        }
    }
}
