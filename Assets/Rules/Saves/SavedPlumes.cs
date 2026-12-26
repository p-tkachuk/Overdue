using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// The block with what streams out of the entities, such as smoke: a row for each plume, the last one of an entity
    /// first.
    /// </summary>
    internal static class SavedPlumes
    {
        /// <summary>Gives every entity of a level the list of its plumes.</summary>
        /// <param name="content">Null when there is no such block.</param>
        public static void Read(Level level, Piece? content)
        {
            foreach (Entity entity in level.Entities)
            {
                entity.Plumes = new List<Plume>();
            }

            foreach (PlumeRow row in RowsOf(content).Reverse())
            {
                level.Find(row.Source)?.Plumes.Add(row.Read());
            }
        }

        /// <summary>The plumes as they are now. Those that had a row keep it.</summary>
        /// <param name="content">What was in the block before; null when there was none.</param>
        /// <param name="inFile">The numbers of the entities that are written.</param>
        /// <returns>The block with its head; null when there was none and no plume needs one.</returns>
        public static byte[] Write(Level level, Piece? content, ISet<int> inFile)
        {
            ILookup<int, PlumeRow> before = RowsOf(content).ToLookup(row => row.Source);
            var written = new BlockBuilder();
            bool isNeeded = content != null;
            foreach (Entity entity in level.Entities)
            {
                if (entity.Plumes == null || entity.Plumes.Count == 0 || !inFile.Contains(entity.Number))
                {
                    continue;
                }

                isNeeded = true;
                List<PlumeRow> left = before[entity.Number].ToList();
                foreach (Plume plume in entity.Plumes.Reverse())
                {
                    written.Bytes(Write(plume, entity.Number, left));
                }
            }

            return isNeeded ? written.ToBlock(BlockKinds.PLUMES) : null;
        }

        // Takes the row that the plume had away from those that are left.
        private static byte[] Write(Plume plume, int source, List<PlumeRow> left)
        {
            int index = left.FindIndex(row => row.IsAbout(plume));
            if (index < 0)
            {
                return PlumeRow.Make(plume, source);
            }

            PlumeRow own = left[index];
            left.RemoveAt(index);
            return own.With(plume);
        }

        private static IEnumerable<PlumeRow> RowsOf(Piece? content)
        {
            if (content is Piece rows)
            {
                for (int at = 0; at + PlumeRow.SIZE <= rows.Length; at += PlumeRow.SIZE)
                {
                    yield return new PlumeRow(rows.Part(at, PlumeRow.SIZE));
                }
            }
        }
    }
}
