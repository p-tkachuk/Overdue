using Overdue.Pictures;

namespace Overdue.Unity.Interface
{
    /// <summary>A picture on the graphics card that moves as somebody plays it.</summary>
    internal sealed class KeptMovingPicture : KeptPicture
    {
        private readonly PlayedPicture played;

        // That of the pixels that the graphics card has.
        private int changes;

        public KeptMovingPicture(PlayedPicture played)
            : base(played, played.Picture, played.Pixels, true)
        {
            this.played = played;
            changes = played.Changes;
        }

        public override void See(long frame)
        {
            base.See(frame);
            if (changes != played.Changes)
            {
                changes = played.Changes;
                Texture.LoadRawTextureData(played.Pixels);
                Texture.Apply(updateMipmaps: false);
            }
        }

        public override PictureEdges EdgesOn(in GameScreen screen) =>
            played.Picture.Movement.IsSmooth ? PictureEdges.Smooth : PictureEdges.Squares;
    }
}
