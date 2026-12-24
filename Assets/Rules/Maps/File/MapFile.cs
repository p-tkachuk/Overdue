using System.Collections.Generic;

namespace Overdue.Maps
{
    /// <summary>
    /// The tables of a map's file, in the public format of Quake 2's maps, version 38. Every index in them has been
    /// checked, so that nobody has to check it again.
    /// </summary>
    internal sealed class MapFile
    {
        /// <summary>What the map writes about each thing in it.</summary>
        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things { get; set; }

        /// <summary>The text that <see cref="Things"/> were read from, up to its first zero.</summary>
        public string ThingsText { get; set; }

        public FilePlane[] Planes { get; set; }

        /// <summary>The tree that divides the map's space. The first node is its root.</summary>
        public FileNode[] Nodes { get; set; }

        public FileLeaf[] Leaves { get; set; }

        /// <summary>The numbers of the faces that border on the leaves.</summary>
        public ushort[] LeafFaces { get; set; }

        /// <summary>The numbers of the solids that reach into the leaves.</summary>
        public ushort[] LeafSolids { get; set; }

        /// <summary>
        /// Which clusters of leaves see each other: the number of clusters, two places in this table for each, and
        /// there the packed sets.
        /// </summary>
        public byte[] Sight { get; set; }

        public FileArea[] Areas { get; set; }

        public FilePortal[] Portals { get; set; }

        /// <summary>The first body is the world.</summary>
        public FileBody[] Bodies { get; set; }

        public FileFace[] Faces { get; set; }

        /// <summary>How pictures lie on faces, and what is special about these.</summary>
        public FileFinish[] Finishes { get; set; }

        /// <summary>The samples of all lightmaps, three bytes each; empty for a map without light.</summary>
        public byte[] Light { get; set; }

        /// <summary>The convex solids, each by its sides.</summary>
        public FileSolid[] Solids { get; set; }

        public FileSide[] Sides { get; set; }
    }
}
