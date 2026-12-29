using System.Collections.Generic;
using System.Numerics;
using Overdue.Pictures;

namespace Overdue.Showing
{
    /// <summary>
    /// A piece of what lies over the level, such as a letter, a side of a window or a bar: a four-cornered part of a
    /// picture, or a colour alone. Its places are on the game's screen, which is 640 wide and 480 high however large
    /// the window is: from its upper left corner to the right and down.
    /// </summary>
    public readonly struct Cutout
    {
        public const float SCREEN_WIDTH = 640f;
        public const float SCREEN_HEIGHT = 480f;

        // Beyond the rim of every window there is.
        private const float FAR = 20000f;

        /// <summary>A rectangle in one colour.</summary>
        /// <param name="from">Its upper left corner.</param>
        /// <param name="to">Its lower right corner.</param>
        public Cutout(Vector2 from, Vector2 to, Vector4 color, bool isFree = false)
            : this(null, from, to, Vector2.Zero, Vector2.Zero, color, null, isFree)
        {
        }

        /// <summary>A whole picture in a rectangle.</summary>
        /// <param name="color">What its colours and its alpha are multiplied by.</param>
        public Cutout(Picture picture, Vector2 from, Vector2 to, Vector4 color, bool isFree = false)
            : this(picture, from, to, Vector2.Zero, new Vector2(picture.Width, picture.Height), color, null, isFree)
        {
        }

        /// <summary>A part of a picture in a rectangle.</summary>
        public Cutout(
            Picture picture, Vector2 from, Vector2 to, Vector2 partFrom, Vector2 partTo, Vector4 color,
            PlayedPicture played = null, bool isFree = false)
            : this(
                picture, new CutoutCorner(from, color), new CutoutCorner(new Vector2(to.X, from.Y), color),
                new CutoutCorner(to, color), new CutoutCorner(new Vector2(from.X, to.Y), color), partFrom, partTo,
                isFree, played)
        {
        }

        /// <param name="picture">
        /// Null for the colours alone. Whoever wants to show a picture and has none, as its file is missing, leaves the
        /// cutout out.
        /// </param>
        /// <param name="first">The corner that has the upper left one of the part.</param>
        /// <param name="second">The upper right one; the others follow round.</param>
        /// <param name="isFree">Whether it may be seen beyond the rim of the game's screen.</param>
        /// <param name="played">For a picture that moves: how it is played. Else null.</param>
        public Cutout(
            Picture picture, CutoutCorner first, CutoutCorner second, CutoutCorner third, CutoutCorner fourth,
            Vector2 partFrom, Vector2 partTo, bool isFree = false, PlayedPicture played = null)
        {
            Picture = picture;
            First = first;
            Second = second;
            Third = third;
            Fourth = fourth;
            PartFrom = partFrom;
            PartTo = partTo;
            IsFree = isFree;
            Played = played;
        }

        /// <summary>One colour over all of the window, whatever its shape.</summary>
        public static Cutout OverAll(Vector4 color) =>
            new Cutout(new Vector2(-FAR, -FAR), new Vector2(FAR, FAR), color, true);

        /// <summary>
        /// Lets the last ones of a list be seen beyond the rim of the game's screen, as is right for what goes with
        /// something in the level or with the mouse: in a wide window both can be there.
        /// </summary>
        /// <param name="first">The place in the list from which on they are freed.</param>
        public static void Free(List<Cutout> all, int first)
        {
            for (int at = first; at < all.Count; at++)
            {
                Cutout one = all[at];
                all[at] = new Cutout(
                    one.Picture, one.First, one.Second, one.Third, one.Fourth, one.PartFrom, one.PartTo, true,
                    one.Played);
            }
        }

        /// <summary>Null for the colours alone.</summary>
        public Picture Picture { get; }

        public CutoutCorner First { get; }

        public CutoutCorner Second { get; }

        public CutoutCorner Third { get; }

        public CutoutCorner Fourth { get; }

        /// <summary>
        /// Where in the picture the part begins that is shown, in its pixels from the upper left. Where it is more than
        /// <see cref="PartTo"/>, the part is seen mirrored. The part never reaches beyond the picture.
        /// </summary>
        public Vector2 PartFrom { get; }

        /// <summary>Where it ends.</summary>
        public Vector2 PartTo { get; }

        public bool IsFree { get; }

        /// <summary>How <see cref="Picture"/> moves; null for one that stands still.</summary>
        public PlayedPicture Played { get; }
    }

    /// <summary>A corner of a <see cref="Cutout"/>.</summary>
    public readonly struct CutoutCorner
    {
        /// <param name="color">Red, green, blue and alpha, from 0 to 1.</param>
        public CutoutCorner(Vector2 place, Vector4 color)
        {
            Place = place;
            Color = color;
        }

        public Vector2 Place { get; }

        public Vector4 Color { get; }
    }
}
