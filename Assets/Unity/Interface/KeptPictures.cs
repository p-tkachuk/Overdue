using System;
using System.Collections.Generic;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Unity.Interface
{
    /// <summary>
    /// The pictures of the interface on the graphics card. Each is made when it is asked for the first time, and let
    /// go of when it was not seen for long. Those of traced letters stay: there are few, and each takes a good part of a
    /// frame to be made again.
    /// </summary>
    internal sealed class KeptPictures : IDisposable
    {
        // As many frames without it.
        private const int LONG = 1000;

        private readonly Dictionary<object, KeptPicture> bySource = new Dictionary<object, KeptPicture>();

        // The same, in no order.
        private readonly List<KeptPicture> all = new List<KeptPicture>();

        /// <summary>What the picture of a cutout is known by; null for one of colours alone.</summary>
        public static object SourceOf(in Cutout cutout) =>
            cutout.Picture == null ? null : (object)cutout.Played ?? cutout.Picture;

        /// <param name="source">As <see cref="SourceOf"/> gives it, but for null.</param>
        public KeptPicture Get(object source)
        {
            if (!bySource.TryGetValue(source, out KeptPicture picture))
            {
                picture = source is PlayedPicture played
                    ? new KeptMovingPicture(played)
                    : new KeptPicture((Picture)source);
                bySource.Add(source, picture);
                all.Add(picture);
            }

            return picture;
        }

        /// <summary>To be asked at the end of each frame, when all have been told that are seen in it.</summary>
        /// <param name="frame">Its number.</param>
        public void LetGoOfOld(long frame)
        {
            for (int index = all.Count - 1; index >= 0; index--)
            {
                KeptPicture picture = all[index];
                if (!picture.IsTraced && frame - picture.SeenIn >= LONG)
                {
                    bySource.Remove(picture.Source);
                    all[index] = all[all.Count - 1];
                    all.RemoveAt(all.Count - 1);
                    picture.Dispose();
                }
            }
        }

        public void Dispose()
        {
            foreach (KeptPicture picture in all)
            {
                picture.Dispose();
            }

            all.Clear();
            bySource.Clear();
        }
    }
}
