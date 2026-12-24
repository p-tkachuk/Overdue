using System.Collections.Generic;
using System.IO;
using Overdue.Basics;

namespace Overdue.Maps
{
    /// <summary>The pictures that a face shows in turn. A finish names the one that comes after it.</summary>
    internal sealed class PictureTurns
    {
        /// <summary>How fast pictures take turns.</summary>
        public const float PER_SECOND = 2f;

        // Far more than any map has. It keeps a damaged one from being read for ever.
        private const int MOST = 256;

        private readonly FileFinish[] finishes;

        public PictureTurns(FileFinish[] finishes)
        {
            this.finishes = finishes;
        }

        /// <summary>The names of the pictures from a finish's own on.</summary>
        /// <param name="body">The world shows all of them, a button two, and any other only the first.</param>
        /// <exception cref="InvalidDataException">There are too many.</exception>
        public IReadOnlyList<string> Get(int finish, BodyKind body)
        {
            int most = body switch
            {
                BodyKind.World => int.MaxValue,
                BodyKind.Button => 2,
                _ => 1,
            };
            var names = new List<string>();
            var seen = new HashSet<int>();
            for (int next = finish; names.Count < most && seen.Add(next); next = finishes[next].Next)
            {
                FormatGuard.Require(names.Count < MOST, "Too many pictures of the map take turns.");
                names.Add(MapPictures.NameOf(finishes[next].Picture));
                if (finishes[next].Next <= 0)
                {
                    break;
                }
            }

            return names;
        }
    }
}
