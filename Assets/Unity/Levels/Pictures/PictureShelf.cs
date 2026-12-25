using System;
using System.Collections.Generic;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Pictures;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// The pictures of a level on the graphics card, each made when it is asked for the first time. It owns them.
    /// </summary>
    internal sealed class PictureShelf : IDisposable
    {
        private const string MISSING = "Missing picture";

        private readonly IKept<Picture> pictures;
        private readonly Picture missing;
        private readonly Dice dice;

        private readonly Dictionary<(string, PictureKind), LevelPicture> still =
            new Dictionary<(string, PictureKind), LevelPicture>();

        private readonly Dictionary<PictureKind, LevelPicture> forMissing = new Dictionary<PictureKind, LevelPicture>();
        private readonly Dictionary<string, MovingPicture> movingByName = new Dictionary<string, MovingPicture>();
        private readonly List<MovingPicture> moving = new List<MovingPicture>();

        /// <param name="missing">Stands for each that is not there.</param>
        /// <param name="dice">For starting pictures that move.</param>
        public PictureShelf(IKept<Picture> pictures, Picture missing, Dice dice)
        {
            this.pictures = pictures;
            this.missing = missing;
            this.dice = dice;
        }

        /// <summary>Whether all pictures that were asked for ahead have been read.</summary>
        public bool IsReady => pictures.IsReady;

        /// <summary>Has a picture read, for later.</summary>
        public void Ahead(string name) => pictures.Ahead(name);

        public LevelPicture Get(string name, PictureKind kind)
        {
            if (movingByName.TryGetValue(name, out MovingPicture known) && kind != PictureKind.OfSky)
            {
                return known;
            }

            if (still.TryGetValue((name, kind), out LevelPicture picture))
            {
                return picture;
            }

            picture = Make(name, kind);
            if (picture is MovingPicture made)
            {
                movingByName.Add(name, made);
                moving.Add(made);
            }
            else
            {
                still.Add((name, kind), picture);
            }

            return picture;
        }

        /// <summary>Has all go on that move and can be seen now.</summary>
        public void Advance(float seconds)
        {
            foreach (MovingPicture picture in moving)
            {
                picture.Advance(seconds);
            }
        }

        public void Dispose()
        {
            foreach (LevelPicture picture in still.Values)
            {
                picture.Dispose();
            }

            foreach (LevelPicture picture in moving)
            {
                picture.Dispose();
            }

            still.Clear();
            forMissing.Clear();
            movingByName.Clear();
            moving.Clear();
        }

        // The sky shows one that moves as it begins.
        private LevelPicture Make(string name, PictureKind kind)
        {
            Picture picture = pictures.Get(name);
            if (picture == null)
            {
                return GetMissing(kind);
            }

            return picture.Movement != null && kind != PictureKind.OfSky
                ? new MovingPicture(name, picture, dice)
                : LevelPicture.Of(name, picture, kind);
        }

        private LevelPicture GetMissing(PictureKind kind)
        {
            if (!forMissing.TryGetValue(kind, out LevelPicture picture))
            {
                picture = LevelPicture.InSquares(MISSING, missing, kind);
                forMissing.Add(kind, picture);
            }

            return picture;
        }
    }
}
