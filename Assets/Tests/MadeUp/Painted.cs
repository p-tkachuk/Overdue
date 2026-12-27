using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What was painted, told in words. A letter that has no ink may be missing or not.</summary>
    internal sealed class Painted
    {
        private const int CELL = 16;
        private const string FONTS = "graphics/fonts/";

        private readonly PictureShelf shelf;

        public Painted(PictureShelf shelf)
        {
            this.shelf = shelf;
        }

        public List<Cutout> Cutouts { get; } = new List<Cutout>();

        /// <summary>The pictures that are no letters, each with its place and what it is multiplied by.</summary>
        public string[] Pictures => Cutouts.Where(one => one.Picture != null && !IsLetter(one))
            .Select(one => $"{NameOf(one)} {Place(one)}: {ColorOf(one.First)}").ToArray();

        /// <summary>
        /// All that is no letter, in its order: "box 10 20 30 40" or "wood.pcx 10 20 30 40", with the places of its
        /// corners from left, top, right to bottom.
        /// </summary>
        public string[] Things => Cutouts.Where(one => !IsLetter(one)).Select(one => $"{NameOf(one)} {Place(one)}")
            .ToArray();

        /// <summary>
        /// The rectangles of one colour in their order, with red, green, blue and alpha up to 255:
        /// "10 20 30 40: 0 240 255 191". Those that have no size are left out.
        /// </summary>
        public string[] Boxes => Cutouts
            .Where(one => one.Picture == null && one.First.Place.X < one.Third.Place.X
                && one.First.Place.Y < one.Third.Place.Y)
            .Select(one => $"{Place(one)}: {ColorOf(one.First)}").ToArray();

        /// <summary>
        /// The rows of letters from the back to the front: "32,50 Hello", with the place of the first letter. Letters
        /// that follow each other in one height are a row.
        /// </summary>
        public string[] Rows
        {
            get
            {
                var rows = new List<string>();
                float height = float.NaN;
                foreach (Cutout one in Letters())
                {
                    if (one.First.Place.Y != height)
                    {
                        height = one.First.Place.Y;
                        rows.Add($"{Number(one.First.Place.X)},{Number(height)} ");
                    }

                    rows[rows.Count - 1] += LetterOf(one);
                }

                return rows.ToArray();
            }
        }

        /// <summary>The kinds of what was painted from the back to the front, such as "box wood.pcx text".</summary>
        public string Order
        {
            get
            {
                var kinds = new List<string>();
                foreach (Cutout one in Cutouts)
                {
                    string kind = IsLetter(one) ? "text" : NameOf(one);
                    if (kinds.Count == 0 || kinds[kinds.Count - 1] != kind)
                    {
                        kinds.Add(kind);
                    }
                }

                return string.Join(" ", kinds);
            }
        }

        /// <summary>The cutout of a letter, the first one of this kind.</summary>
        public Cutout Letter(char letter) => Letters().First(one => LetterOf(one) == letter);

        /// <summary>Where the letters stand from the left, in their order.</summary>
        public float[] Lefts => Letters().Select(one => one.First.Place.X).ToArray();

        /// <summary>The first cutout of a picture.</summary>
        public Cutout Of(string name) => Cutouts.First(one => !IsLetter(one) && NameOf(one) == name);

        public static string Number(float number) => number.ToString("0.###", CultureInfo.InvariantCulture);

        public static string Place(Cutout one) => string.Join(" ", new[]
        {
            one.First.Place.X, one.First.Place.Y, one.Third.Place.X, one.Third.Place.Y,
        }.Select(Number));

        public static string ColorOf(CutoutCorner corner) => string.Join(" ", new[]
        {
            corner.Color.X, corner.Color.Y, corner.Color.Z, corner.Color.W,
        }.Select(share => Number((float)System.Math.Round(share * 255f, 1))));

        /// <summary>The part of the picture that is shown, as left, top, right and bottom.</summary>
        public static string Part(Cutout one) =>
            string.Join(" ", new[] { one.PartFrom.X, one.PartFrom.Y, one.PartTo.X, one.PartTo.Y }.Select(Number));

        private static char LetterOf(Cutout one) => (char)(one.PartFrom.Y / CELL * CELL + one.PartFrom.X / CELL);

        private IEnumerable<Cutout> Letters() => Cutouts.Where(one => IsLetter(one) && LetterOf(one) != ' ');

        private bool IsLetter(Cutout one) => one.Picture != null && shelf.NameOf(one.Picture).StartsWith(FONTS);

        private string NameOf(Cutout one)
        {
            string path = one.Picture == null ? "box" : shelf.NameOf(one.Picture);
            return path.Substring(path.LastIndexOf('/') + 1);
        }
    }
}
