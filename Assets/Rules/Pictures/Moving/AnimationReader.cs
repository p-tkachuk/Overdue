using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>Makes an animation from the text of its file.</summary>
    internal static class AnimationReader
    {
        private const string IS_SMOOTH = "bilinear";
        private const string IS_NOT_REPEATED = "clamp";
        private const string FILE = "file";
        private const string BITMAP = "bitmap";
        private const string LEFT = "x";
        private const string TOP = "y";
        private const string WAIT = "wait";
        private const string NEXT = "next";

        private const int NO_FRAME = -1;

        /// <exception cref="InvalidDataException">It cannot be read, or a picture that it names cannot.</exception>
        public static Picture Read(MovingText text, int width, int height, NamedPictures pictures)
        {
            Channels channels = PixelKind.Read(text.Head);
            Picture[] bitmaps = text.Bitmaps.Select(block => ReadBitmap(block, channels, pictures)).ToArray();
            AnimationFrame[] frames = text.Frames
                .Select(block => ReadFrame(block, bitmaps, text.Frames.Count, width, height)).ToArray();
            FormatGuard.Require(frames.Length > 0, "An animation has no frame.");
            RequireNoCircle(frames);

            bool hasAlpha = PixelKind.HasAlpha(channels);
            var movement = new Animation(
                frames, width, PixelKind.Black(width, height, hasAlpha),
                bitmaps.Distinct().Sum(bitmap => bitmap.Size),
                text.Head.Is(IS_SMOOTH, true), !text.Head.Is(IS_NOT_REPEATED, false));
            return new Picture(width, height, movement.First, hasAlpha, null, movement);
        }

        private static Picture ReadBitmap(Settings block, Channels channels, NamedPictures pictures)
        {
            string name = block.Word(FILE);
            StillPicture bitmap = pictures.Read(name);
            FormatGuard.Require(bitmap.Channels == channels, $"The bitmap {name} is of another kind than is said.");
            return bitmap.Picture;
        }

        private static AnimationFrame ReadFrame(
            Settings block, IReadOnlyList<Picture> bitmaps, int frameCount, int width, int height)
        {
            int number = block.Whole(BITMAP);
            FormatGuard.Require(number >= 0 && number < bitmaps.Count, $"There is no bitmap {number}.");
            Picture bitmap = bitmaps[number];
            int left = block.Whole(LEFT, 0);
            int top = block.Whole(TOP, 0);
            FormatGuard.Require(
                left >= 0 && left <= width - bitmap.Width && top >= 0 && top <= height - bitmap.Height,
                "A frame lies outside its picture.");
            int next = block.Whole(NEXT, NO_FRAME);
            FormatGuard.Require(next < frameCount, $"There is no frame {next}.");
            return new AnimationFrame(bitmap, left, top, block.Number(WAIT, 0), next);
        }

        // Frames that are joined in a circle would be laid on for ever.
        private static void RequireNoCircle(IReadOnlyList<AnimationFrame> frames)
        {
            // From which frame on each has been followed, so that none is followed twice.
            var followedFrom = new int[frames.Count];
            for (int start = 0; start < frames.Count; start++)
            {
                int mark = start + 1;
                int number = start;
                while (followedFrom[number] == 0 && frames[number].IsJoinedToNext)
                {
                    followedFrom[number] = mark;
                    number = frames[number].Next;
                }

                FormatGuard.Require(followedFrom[number] != mark, "Frames that take no time lead round in a circle.");
            }
        }
    }
}
