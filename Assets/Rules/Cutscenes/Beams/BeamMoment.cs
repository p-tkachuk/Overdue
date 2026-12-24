using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>A beam as it is in one frame: what all its squares have in common.</summary>
    internal readonly struct BeamMoment
    {
        private readonly Vector3 color;
        private readonly Vector3 eye;

        public BeamMoment(
            Vector3 source, Vector3 target, Vector3 color, float alpha, float radius, BeamPicture picture, Vector3 eye)
        {
            Source = source;
            Target = target;
            this.color = color;
            Alpha = alpha;
            Radius = radius;
            Picture = picture;
            this.eye = eye;
            Side = SideOf(source, target, eye);
        }

        public Vector3 Source { get; }

        public Vector3 Target { get; }

        public float Alpha { get; }

        public float Radius { get; }

        public BeamPicture Picture { get; }

        /// <summary>The side of a band that runs along the beam's line.</summary>
        public Vector3 Side { get; }

        /// <summary>False for a beam that is clear, and for one seen exactly along its line.</summary>
        public bool IsSeen => Alpha > 0f && Side != Vector3.Zero;

        /// <summary>
        /// The direction across a band between two points, of length 1: across the way to the eye too, so that the band
        /// turns its broad side to it. (0, 0, 0) when the eye sees the band exactly along its line.
        /// </summary>
        public Vector3 SideOf(Vector3 begin, Vector3 end) => SideOf(begin, end, eye);

        /// <summary>The square of a band between two cuts.</summary>
        /// <param name="stretch">Which stretch of the band it is, counted from 0 at the source.</param>
        public BeamSquare Square(BeamCut begin, BeamCut end, int stretch, BeamPicture picture) => new BeamSquare(
            color,
            picture.IsThere,
            new BeamCorner(begin.Middle + begin.Reach, begin.Alpha, picture.At(stretch, 0f)),
            new BeamCorner(end.Middle + end.Reach, end.Alpha, picture.At(stretch + 1, 0f)),
            new BeamCorner(end.Middle - end.Reach, end.Alpha, picture.At(stretch + 1, 1f)),
            new BeamCorner(begin.Middle - begin.Reach, begin.Alpha, picture.At(stretch, 1f)));

        private static Vector3 SideOf(Vector3 begin, Vector3 end, Vector3 eye)
        {
            Vector3 across = Vector3.Cross(end - begin, eye - begin);
            float length = across.Length();
            return length > 0f ? across / length : Vector3.Zero;
        }
    }
}
