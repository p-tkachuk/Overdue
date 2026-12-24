using System.IO;

namespace Overdue.Maps
{
    /// <summary>What a map's file says about its space and what can be seen in it. It never changes.</summary>
    internal sealed class MapSpace
    {
        /// <exception cref="InvalidDataException">What it says about sight is damaged.</exception>
        public MapSpace(MapFile file, SpaceTree tree)
        {
            File = file;
            Tree = tree;
            Rows = new ClusterRows(file);
            Leaves = new ClusterLeaves(file, Rows.Count);
            Windows = new SkyWindows(file);
        }

        public MapFile File { get; }

        public SpaceTree Tree { get; }

        public ClusterRows Rows { get; }

        public ClusterLeaves Leaves { get; }

        public SkyWindows Windows { get; }

        /// <summary>Whether it says what can be seen from where. If not, everything can be.</summary>
        public bool IsDivided => !Tree.IsEmpty && Rows.Count > 0;
    }
}
