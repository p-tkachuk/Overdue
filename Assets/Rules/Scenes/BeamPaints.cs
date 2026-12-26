using System.Collections.Generic;
using System.Linq;
using Overdue.Basics;
using Overdue.Files;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Scenes
{
    /// <summary>What beams are drawn with, by the numbers that scripts and dialogs have for their pictures.</summary>
    internal sealed class BeamPaints
    {
        private const string TABLE = "SpritePictures";

        // The pictures of the beams that dialogs make.
        private static readonly int[] OF_DIALOGS = { 1, 3 };

        private readonly IKept<Picture> pictures;
        private readonly string[] names;

        // Those that were asked for already.
        private readonly Dictionary<int, PatchPaint> paints = new Dictionary<int, PatchPaint>();

        public BeamPaints(IKept<Picture> pictures, IGameTexts texts)
        {
            this.pictures = pictures;
            names = GameText.ENCODING.GetString(texts.Table(TABLE)).Split('\0')
                .Where(name => name.Length > 0).ToArray();
        }

        /// <summary>For what has a colour alone.</summary>
        public PatchPaint Plain { get; } = new PatchPaint(null);

        /// <summary>Has a picture read, for a beam that will come soon. A number of none does nothing.</summary>
        public void Ahead(int number)
        {
            if (IsPicture(number))
            {
                pictures.Ahead(names[number]);
            }
        }

        public void AheadForDialogs()
        {
            foreach (int number in OF_DIALOGS)
            {
                Ahead(number);
            }
        }

        /// <summary><see cref="Plain"/> when there is no such picture.</summary>
        public PatchPaint Of(int number)
        {
            if (!paints.TryGetValue(number, out PatchPaint paint))
            {
                Picture picture = IsPicture(number) ? pictures.Get(names[number]) : null;
                paint = picture == null ? Plain : new PatchPaint(picture, isRepeated: true);
                paints.Add(number, paint);
            }

            return paint;
        }

        // The first one in the table means none.
        private bool IsPicture(int number) => number > 0 && number < names.Length;
    }
}
