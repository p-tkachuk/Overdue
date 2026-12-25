using Overdue.Chance;
using Overdue.Pictures;
using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// A picture that moves, one for all faces and things of the level that show it. It moves on while it is seen.
    /// </summary>
    internal sealed class MovingPicture : LevelPicture
    {
        private readonly IMovingPicture moving;

        public MovingPicture(string name, Picture picture, Dice dice)
            : base(
                name, picture, false, picture.Movement.IsSmooth ? FilterMode.Bilinear : FilterMode.Point,
                picture.Movement.IsRepeated ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, true)
        {
            moving = picture.Movement.Start(dice);
            Send();
        }

        /// <summary>Whether something with it can be seen now. To be set before <see cref="Advance"/>.</summary>
        public bool IsSeen { get; set; }

        /// <summary>Moves on if it is seen. After that it counts as not seen until somebody says so again.</summary>
        public void Advance(float seconds)
        {
            if (IsSeen && moving.Advance(seconds))
            {
                Send();
            }

            IsSeen = false;
        }

        private void Send()
        {
            Texture.SetPixelData(moving.Pixels, 0);
            Texture.Apply(updateMipmaps: false);
        }
    }
}
