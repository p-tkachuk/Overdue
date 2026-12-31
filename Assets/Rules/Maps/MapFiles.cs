using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Pictures;
using Overdue.Settings;

namespace Overdue.Maps
{
    /// <summary>The maps of the installed game, each read anew whenever it is asked for.</summary>
    public sealed class MapFiles : IMaps
    {
        private const string FOLDER = "maps";
        private const string ENDING = ".bsp";

        private readonly IGameFiles files;
        private readonly IKept<Picture> pictures;
        private readonly LampPatterns lamps;
        private readonly Choices choices;

        /// <param name="choices">The player's; null for those at the start.</param>
        public MapFiles(IGameFiles files, IGameTexts texts, IKept<Picture> pictures, Choices choices = null)
        {
            this.files = files;
            this.pictures = pictures;
            this.choices = choices ?? new Choices();
            lamps = new LampPatterns(texts);
        }

        public IReadOnlyList<string> Names => files.List(FOLDER, ENDING)
            .Select(WithoutFolderAndEnding)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        public IMap Read(string name)
        {
            if (!files.TryRead($"{FOLDER}/{name}{ENDING}", out byte[] file))
            {
                return null;
            }

            MapFile tables = MapFileReader.Read(file);
            var looks = new FaceLooks(tables, new MapPictures(pictures, CutOutPictures.Read(files)));
            FaceLight[] lights = tables.Faces.Select(face => new FaceLight(tables, face)).ToArray();
            return new Map(
                name, tables, FaceReader.Read(tables, looks, lights), lights, lamps, choices.MendsSight);
        }

        private static string WithoutFolderAndEnding(string path)
        {
            int start = path.LastIndexOfAny(new[] { '/', '\\' }) + 1;
            return path.Substring(start, path.Length - start - ENDING.Length);
        }
    }
}
