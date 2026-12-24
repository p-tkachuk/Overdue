using System;
using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>How a beam's picture lies on a band in one frame.</summary>
    internal readonly struct BeamPicture
    {
        /// <summary>A band without a picture.</summary>
        public static readonly BeamPicture NONE = default;

        /// <summary>How often it repeats on one stretch of the band.</summary>
        private readonly float repeats;

        /// <summary>How far it has slid along the band and across it, in pictures.</summary>
        private readonly Vector2 slid;

        /// <param name="length">How long the way from the source to the target is.</param>
        public BeamPicture(BeamLook look, float length, BeamSurroundings surroundings)
        {
            IsThere = look.Picture > 0 && surroundings.PictureWidth > 0 && surroundings.PictureHeight > 0;
            repeats = IsThere ? length / surroundings.PictureWidth : 0f;
            slid = new Vector2(Slid(look.Speed.X, surroundings.Seconds), Slid(look.Speed.Y, surroundings.Seconds));
        }

        public bool IsThere { get; }

        /// <summary>The point of the picture that lies at a point of the band.</summary>
        /// <param name="stretches">How many stretches of the band lie between the source and the point.</param>
        /// <param name="across">0 on one side of the band and 1 on the other.</param>
        public Vector2 At(int stretches, float across) =>
            IsThere ? new Vector2(stretches * repeats, across) + slid : Vector2.Zero;

        /// <summary>
        /// Without the whole pictures, which cannot be seen: after hours of the clock they would leave no digits for the
        /// rest.
        /// </summary>
        private static float Slid(float speed, float seconds)
        {
            double pictures = (double)speed * seconds;
            return (float)(pictures - Math.Floor(pictures));
        }
    }
}
