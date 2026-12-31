using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Maps;
using Overdue.Pictures;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>Maps with their pictures and texts, as if they were installed.</summary>
    internal sealed class MadeUpLevel
    {
        public const string MAP = "room";

        public MadeUpFiles Files { get; } = new MadeUpFiles();

        public MadeUpTables Texts { get; } = new MadeUpTables
        {
            Texts = { ["LightPattern0"] = "m", ["LightPattern1"] = "mag", ["LightPattern2"] = "z", ["LightPattern3"] = "zy" },
        };

        public KeptPictures Pictures { get; } = new KeptPictures();

        public Choices Choices { get; } = new Choices();

        public IMaps Maps => MapsUnderTest.Create(Files, Texts, Pictures, Choices);

        public IMap Read(MadeUpMap map)
        {
            Files.All[$"maps/{MAP}.bsp"] = map.ToFile();
            return Maps.Read(MAP);
        }

        /// <summary>A map of a single face, 64 by 64 units large.</summary>
        public Face ReadFace(string picture, uint flags = 0, bool isLit = true)
        {
            var map = new MadeUpMap { Light = isLit ? new byte[75] : new byte[0] };
            map.AddFace(map.AddFinish(picture, flags), MadeUpMap.Floor(0, 0, 64, 64), new byte[] { 0 }, 0);
            return Read(map).Faces.Single();
        }

        /// <summary>
        /// Pictures by their names. Those that begin with "textures/plain" are there without being added.
        /// </summary>
        internal sealed class KeptPictures : IKept<Picture>
        {
            private readonly Dictionary<string, Picture> all =
                new Dictionary<string, Picture>(StringComparer.OrdinalIgnoreCase);

            public bool IsReady => true;

            public bool IsRead(string path) => true;

            public void Add(string name, bool hasAlpha, byte alpha = 255)
            {
                byte[] pixels = Enumerable.Repeat(alpha, 4 * 32 * 32).ToArray();
                all[name] = new Picture(32, 32, pixels, hasAlpha);
            }

            public Picture Get(string path)
            {
                if (!all.ContainsKey(path) && path.StartsWith("textures/plain", StringComparison.OrdinalIgnoreCase))
                {
                    lock (all)
                    {
                        Add(path, false);
                    }
                }

                return all.TryGetValue(path, out Picture picture) ? picture : null;
            }

            public void Ahead(string path)
            {
            }
        }
    }
}
