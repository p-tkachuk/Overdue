using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Overdue.Chance;
using Overdue.Pictures;

namespace Overdue.Painting
{
    /// <summary>
    /// Plays the pictures that move, each once for all who show it. It keeps none alive that nobody else has any more.
    /// </summary>
    internal sealed class MovingPictures
    {
        private readonly ConditionalWeakTable<Picture, PlayedPicture> playing =
            new ConditionalWeakTable<Picture, PlayedPicture>();

        private readonly ConditionalWeakTable<Picture, PlayedPicture>.CreateValueCallback start;

        // Since the pictures were moved on last.
        private readonly HashSet<PlayedPicture> shown = new HashSet<PlayedPicture>();

        public MovingPictures(Dice dice)
        {
            start = picture => new PlayedPicture(picture, dice);
        }

        /// <summary>A picture is shown, and so moves on the next time.</summary>
        /// <returns>How it is played; null for one that stands still.</returns>
        public PlayedPicture Show(Picture picture)
        {
            PlayedPicture played = Find(picture);
            if (played != null)
            {
                shown.Add(played);
            }

            return played;
        }

        /// <summary>How a picture is played, without showing it; null for one that stands still.</summary>
        public PlayedPicture Find(Picture picture) =>
            picture.Movement == null ? null : playing.GetValue(picture, start);

        /// <summary>Moves on what was shown since the last time.</summary>
        public void Advance(float seconds)
        {
            foreach (PlayedPicture one in shown)
            {
                one.Advance(seconds);
            }

            shown.Clear();
        }
    }
}
