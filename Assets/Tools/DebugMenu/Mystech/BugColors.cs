using Overdue.Stories;
using UnityEngine;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>The colours of the kinds of bugs and of the nodes, by their numbers, for a dark ground.</summary>
    internal static class BugColors
    {
        private static readonly Color RED = new Color32(240, 84, 76, 255);
        private static readonly Color YELLOW = new Color32(240, 204, 72, 255);
        private static readonly Color GREEN = new Color32(92, 208, 108, 255);
        private static readonly Color CYAN = new Color32(64, 212, 228, 255);
        private static readonly Color BLUE = new Color32(88, 132, 250, 255);
        private static readonly Color PURPLE = new Color32(182, 110, 242, 255);
        private static readonly Color WHITE = new Color32(230, 236, 240, 255);
        private static readonly Color GREY = new Color32(110, 122, 142, 255);
        private static readonly Color INDIGO = new Color32(104, 98, 214, 255);

        private static readonly Color[] KINDS = { RED, YELLOW, GREEN, CYAN, BLUE, PURPLE, WHITE, GREY };
        private static readonly Color[] NODES = { WHITE, RED, YELLOW, GREEN, CYAN, BLUE, PURPLE };

        public static Color OfKind(int kind) => kind == Bug.WILD ? INDIGO : kind < KINDS.Length ? KINDS[kind] : WHITE;

        public static Color OfNode(int node) => NODES[node];

        /// <summary>The word for the colour of a node.</summary>
        public static string NameOf(int node) => ((Nodes)(1 << node)).ToString().ToLowerInvariant();
    }
}
