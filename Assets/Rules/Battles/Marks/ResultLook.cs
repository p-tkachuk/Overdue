using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>The pictures behind a battle, and what else all that is painted there has in common.</summary>
    internal static class ResultLook
    {
        public const string HEAD_END = FOLDER + "booty_batlend.tga", HEAD_TILE = FOLDER + "booty_battile.tga";
        public const string PANEL_END = FOLDER + "booty_itemend.tga", PANEL_TILE = FOLDER + "booty_itemtile.tga";
        public const string PLATE = FOLDER + "booty_charplate.tga";

        /// <summary>The font of all but the head.</summary>
        public const string FONT = "_battle";

        /// <summary>The colour of headings and names.</summary>
        public static readonly Vector4 YELLOW = new Vector4(1f, 1f, 0f, 1f);

        private const string FOLDER = "graphics/interface/battle/";

        /// <summary>The picture of somebody's face.</summary>
        public static string FaceOf(string name) => $"{FOLDER}character_{name.ToLowerInvariant()}_booty.tga";
    }
}
