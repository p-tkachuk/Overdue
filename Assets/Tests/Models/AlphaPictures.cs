using System;
using System.Collections.Generic;
using Overdue.Files;
using Overdue.Pictures;

namespace Overdue.Tests
{
    /// <summary>Pictures by their names, of which only the alpha matters.</summary>
    internal sealed class AlphaPictures : IKept<Picture>
    {
        private readonly Dictionary<string, Picture> all =
            new Dictionary<string, Picture>(StringComparer.OrdinalIgnoreCase);

        public bool IsReady => true;

        public bool IsRead(string path) => true;

        public void Add(string name, bool hasAlpha) =>
            all[name] = new Picture(1, 1, new byte[] { 200, 150, 100, 255 }, hasAlpha);

        public Picture Get(string path) => all.TryGetValue(path, out Picture picture) ? picture : null;

        public void Ahead(string path)
        {
        }
    }
}
