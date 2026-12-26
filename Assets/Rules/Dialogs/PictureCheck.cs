using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Knows which pictures there are. A painter tells it only of what it paints, and a picture that moves goes on when
    /// it is painted: so each is tried once and not again.
    /// </summary>
    internal sealed class PictureCheck
    {
        private readonly IPainter painter;
        private readonly Dictionary<string, bool> known =
            new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        private readonly List<Cutout> tried = new List<Cutout>();

        public PictureCheck(IPainter painter)
        {
            this.painter = painter;
        }

        public bool IsThere(string path)
        {
            if (!known.TryGetValue(path, out bool isThere))
            {
                isThere = painter.Picture(tried, path, Vector2.Zero, null, Vector4.One);
                tried.Clear();
                known.Add(path, isThere);
            }

            return isThere;
        }
    }
}
