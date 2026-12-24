using System;
using System.Collections.Generic;
using Overdue.Basics;
using Overdue.Files;

namespace Overdue.Levels
{
    /// <summary>The game's table of classes, read once as it is made. It never changes after that.</summary>
    public sealed class KindTable : IKinds
    {
        private const string PATH = "models/entity.dat";

        private readonly Dictionary<string, EntityKind> byName =
            new Dictionary<string, EntityKind>(StringComparer.OrdinalIgnoreCase);

        /// <param name="files">Without the table among them there are no classes.</param>
        public KindTable(IGameFiles files)
        {
            var all = new List<EntityKind>();
            if (files.TryRead(PATH, out byte[] file))
            {
                foreach (string line in GameText.ENCODING.GetString(file).Split('\n'))
                {
                    EntityKind kind = KindLine.Read(line.TrimEnd('\r'));
                    if (kind != null)
                    {
                        all.Add(kind);
                        byName.TryAdd(kind.Name, kind);
                    }
                }
            }

            All = all.AsReadOnly();
        }

        public IReadOnlyList<EntityKind> All { get; }

        public EntityKind Find(string name) => byName.TryGetValue(name, out EntityKind kind) ? kind : null;
    }
}
