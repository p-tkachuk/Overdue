using Overdue.Files;

namespace Overdue.Pictures
{
    /// <summary>The picture files of the installed game, each read anew whenever it is asked for.</summary>
    public sealed class PictureFiles : IPictures
    {
        private readonly PictureFinder finder;

        public PictureFiles(IGameFiles files, IGameTexts texts)
        {
            finder = new PictureFinder(files);
            Missing = MissingPicture.Create(texts);
        }

        public Picture Missing { get; }

        public Picture Read(string name) =>
            finder.TryFind(name, out string path, out byte[] file) ? Decode(path, file) : null;

        public Picture Decode(string path, byte[] file) => MovingText.IsMoving(file)
            ? MovingPictureReader.Read(MovingText.Read(file), new NamedPictures(finder))
            : StillPictureReader.Read(path, file).Picture;

        public byte[] Write(Picture picture) => TgaWriter.Write(picture);
    }
}
