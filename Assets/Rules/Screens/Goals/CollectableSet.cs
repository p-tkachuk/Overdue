using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Screens
{
    /// <summary>One of the three sets of things that the player can collect, and where the page shows it.</summary>
    internal sealed class CollectableSet
    {
        /// <summary>In the order in which they are painted, from the top to the bottom.</summary>
        public static readonly IReadOnlyList<CollectableSet> ALL = new[]
        {
            new CollectableSet
            {
                Name = "TheRedBipidriPhotos", Variable = "KNOW_TO_PHOTOGRAPH_RED_BIPIDRI",
                Thing = "Credit For Red Bipidri", Most = 8, Picture = "coll_bipidri", Width = 38,
                AreaTop = 40, AreaHeight = 97, NameTop = 40, LineTop = 58, LineLeft = 280, PictureTops = new[] { 64 },
                PlaceInBox = new Vector2(107f, 324f), HelpBefore = "CollectedSoFar", Help = "RedBipidriCreditHelp",
            },
            new CollectableSet
            {
                Name = "TheAnachronoxSymbols", Variable = "KNOW_TO_PHOTOGRAPH_SIX_SYMBOLS",
                Thing = "Credit For Anachronox Symbol", Most = 6, Picture = "coll_anox", Width = 53,
                AreaTop = 137, AreaHeight = 92, NameTop = 137, LineTop = 155, LineLeft = 276,
                PictureTops = new[] { 161 }, PlaceInBox = new Vector2(99f, 327f), HelpBefore = "CollectedSoFar",
                Help = "SymbolCreditHelp",
            },
            new CollectableSet
            {
                Name = "Tacos", Variable = "KNOW_TO_COLLECT_TACOS", Thing = "TACO", IsKnownByAny = true, Most = 20,
                Picture = "coll_taco", Width = 37, AreaTop = 229, AreaHeight = 138, NameTop = 229,
                LineTop = 247, LineLeft = 204, PictureTops = new[] { 253, 305 }, PlaceInBox = new Vector2(107f, 330f),
                HelpBefore = "OldCollectiblesHelp", Help = "TacoHelp",
            },
        };

        private CollectableSet()
        {
        }

        /// <summary>The name of the text that names it.</summary>
        public string Name { get; private set; }

        /// <summary>The number of the story that says whether the player knows of it.</summary>
        public string Variable { get; private set; }

        /// <summary>
        /// Whether any number but 0 says so, and one of the things as well. Else it is 1 alone that does.
        /// </summary>
        public bool IsKnownByAny { get; private set; }

        /// <summary>What the party carries for each that was found.</summary>
        public string Thing { get; private set; }

        /// <summary>How many there are to find.</summary>
        public int Most { get; private set; }

        /// <summary>What the names of its two pictures begin with.</summary>
        public string Picture { get; private set; }

        /// <summary>
        /// The room that each of its pictures has in a row. The pictures themselves are larger, with nothing at the
        /// right and at the bottom, and are painted in their own size.
        /// </summary>
        public int Width { get; private set; }

        /// <summary>Where the player points at it.</summary>
        public int AreaTop { get; private set; }

        public int AreaHeight { get; private set; }

        public int NameTop { get; private set; }

        public int LineTop { get; private set; }

        public int LineLeft { get; private set; }

        /// <summary>The top of each of its rows of pictures. All rows have the same number of them.</summary>
        public IReadOnlyList<int> PictureTops { get; private set; }

        /// <summary>Where its one picture stands in the box that tells of it.</summary>
        public Vector2 PlaceInBox { get; private set; }

        /// <summary>The names of the texts for the line of help: while its number is 0, and afterwards.</summary>
        public string HelpBefore { get; private set; }

        public string Help { get; private set; }
    }
}
