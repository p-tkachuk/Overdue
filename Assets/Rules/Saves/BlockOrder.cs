using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Saves
{
    /// <summary>The order in which the blocks stand in a file, whatever order they have in the records.</summary>
    internal static class BlockOrder
    {
        private static readonly (uint Module, uint[] Kinds)[] MODULES =
        {
            (BlockKinds.ENGINE, new uint[] { 0, 1 }),

            // The kind 1 are the entities, each with the block about how it walks behind it.
            (BlockKinds.GAME, new uint[] { 7, 6, 5, 11, 2, 0, 1, 3, 8, 9, 10 }),
            (BlockKinds.MUSICS, new uint[] { 0 }),
            (BlockKinds.WALKS, new uint[] { 0 }),
            (BlockKinds.PARTY, new uint[] { 654324, 654321, 654323, 654325, 654326 }),
            (BlockKinds.SCENES, new uint[] { 0 }),
            (BlockKinds.WINDOWS, new uint[] { 13, 1, 9, 10, 3, 5, 7, 12, 11 }),
            (BlockKinds.VIEW, new uint[] { 0, 1 }),
        };

        /// <param name="blocks">
        /// All but those of entities, each with its head. Those of one kind stay in the order that they have.
        /// </param>
        /// <param name="entities">The blocks of the entities, in their order.</param>
        public static IEnumerable<byte[]> Of(IEnumerable<byte[]> blocks, IEnumerable<byte[]> entities)
        {
            (int, int, uint) ofEntities = PlaceOf(BlockKinds.ENTITY);
            byte[][] sorted = blocks.OrderBy(block => PlaceOf(block)).ToArray();
            int before = sorted.Count(block => PlaceOf(block).CompareTo(ofEntities) < 0);
            return sorted.Take(before).Concat(entities).Concat(sorted.Skip(before));
        }

        private static (int, int, uint) PlaceOf(byte[] block)
        {
            var head = new Block(block);
            return PlaceOf((head.Module, head.Kind));
        }

        // First by the module, then by the kind. A module that is not above comes behind all, and its kinds stay as
        // they are; another kind of one that is above comes behind the others of that, the lowest first.
        private static (int, int, uint) PlaceOf((uint Module, uint Kind) of)
        {
            int module = Array.FindIndex(MODULES, one => one.Module == of.Module);
            if (module < 0)
            {
                return (MODULES.Length, 0, 0);
            }

            uint[] kinds = MODULES[module].Kinds;
            int kind = Array.IndexOf(kinds, of.Kind);
            return kind < 0 ? (module, kinds.Length, of.Kind) : (module, kind, 0);
        }
    }
}
