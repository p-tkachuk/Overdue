using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Basics;
using Overdue.Files;
using Overdue.Pictures;

namespace Overdue.Models
{
    /// <summary>
    /// Reads the installed game's models. What kind a file is of, it says itself; the ending of its name says nothing.
    /// </summary>
    public sealed class ModelFiles : IModels
    {
        private const string SHAPE = "IDP2";
        private const string BONES = "SMDL";
        private const string TEXT = "MDA1";

        private const string TABLE_OF_NORMALS = "ModelNormals";
        private const char LOOK_MARK = '!';
        private const char ENDING_MARK = '.';

        private readonly IGameFiles files;
        private readonly IKept<Picture> pictures;
        private readonly Lazy<NormalTable> normals;

        public ModelFiles(IGameFiles files, IGameTexts texts, IKept<Picture> pictures)
        {
            this.files = files;
            this.pictures = pictures;
            normals = new Lazy<NormalTable>(() => new NormalTable(texts.Table(TABLE_OF_NORMALS)));
        }

        public ModelName Name(string written)
        {
            int mark = written?.IndexOf(LOOK_MARK) ?? -1;
            if (mark < 0 || written.IndexOf(ENDING_MARK, mark) >= 0)
            {
                return new ModelName(written, null);
            }

            string look = written.Substring(mark + 1);
            return new ModelName(
                written.Substring(0, mark),
                look.Length == 0 ? null : look.Substring(0, Math.Min(Looks.NAME, look.Length)));
        }

        public IModel Read(string path)
        {
            if (string.IsNullOrEmpty(path) || !files.TryRead(path, out byte[] file))
            {
                return null;
            }

            if (Begins(file, TEXT))
            {
                return ReadText(file);
            }

            if (Begins(file, BONES))
            {
                return BoneModelReader.Read(file, path);
            }

            ModelHeader header = ReadHeader(file, path);
            return new Model(
                FrameShape.Read(file, header, normals.Value),
                PlainLook(PictureNames.Read(file, header.Pictures, header.SurfaceCount, path)));
        }

        private IModel ReadText(byte[] file)
        {
            string written = GameText.ENCODING.GetString(file, TEXT.Length, file.Length - TEXT.Length);
            ModelText text = ModelTextReader.Read(written);
            FormatGuard.Require(
                files.TryRead(text.Shape, out byte[] named), $"There is no model {text.Shape}, which a text names.");
            ModelHeader header = ReadHeader(named, text.Shape);
            return new Model(
                FrameShape.Read(named, header, normals.Value), Looks.Of(text.Profiles, header.SurfaceCount),
                TextFace.Read(written, header.PlaceCount));
        }

        private static ModelHeader ReadHeader(byte[] file, string path)
        {
            FormatGuard.Require(Begins(file, SHAPE), $"{path} is no model.");
            return ModelHeader.Read(file);
        }

        // Each surface has its picture, which is seen through where it has alpha.
        private Looks PlainLook(IReadOnlyList<string> names) => Looks.Of(names
            .Select(picture => pictures.Get(picture)?.HasAlpha == true
                ? new Pass(picture, Blend.Mixes, AlphaTest.AboveZero, writesDepth: false)
                : new Pass(picture))
            .Select(pass => Skins.Of(new[] { pass })).ToArray());

        private static bool Begins(byte[] file, string letters) =>
            file.Length >= letters.Length && GameText.ENCODING.GetString(file, 0, letters.Length) == letters;
    }
}
