using System.IO;

namespace Overdue.Pictures
{
    /// <summary>Makes a moving picture from the text of its file.</summary>
    internal static class MovingPictureReader
    {
        private const string TYPE = "type";
        private const string ANIMATION = "animation";
        private const string LAYERS = "interform";
        private const string NOISE = "whitenoise";
        private const string WIDTH = "width";
        private const string HEIGHT = "height";

        /// <exception cref="InvalidDataException">It cannot be read, or a picture that it names cannot.</exception>
        public static Picture Read(MovingText text, NamedPictures pictures)
        {
            int width = text.Head.Whole(WIDTH, 1);
            int height = text.Head.Whole(HEIGHT, 1);
            PictureSize.Require(width, height);
            string type = text.Head.Word(TYPE);
            return type switch
            {
                ANIMATION => AnimationReader.Read(text, width, height, pictures),
                LAYERS => LayersReader.Read(text.Head, width, height, pictures),
                NOISE => NoiseReader.Read(text.Head, width, height),
                _ => throw new InvalidDataException($"There is no type {type} of moving pictures."),
            };
        }
    }
}
