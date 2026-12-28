using Overdue.Painting;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>What the player has of a set and knows about it, as it was when the menu opened.</summary>
    internal sealed class CollectedSet
    {
        private const int AREA_LEFT = 170, AREA_WIDTH = 470;

        public CollectedSet(CollectableSet set, Story story, PageLook look)
        {
            Set = set;
            Count = story.Party.Carried(set.Thing)?.Count ?? 0;
            double number = story.Variables.Number(set.Variable);
            IsKnown = set.IsKnownByAny ? number != 0.0 || Count > 0 : number == 1.0;
            Area = new PushButton(AREA_LEFT, set.AreaTop)
            {
                Width = AREA_WIDTH, Height = set.AreaHeight, IsUnseen = true,
                Help = look.Text(number == 0.0 ? set.HelpBefore : set.Help),
            };
        }

        public CollectableSet Set { get; }

        /// <summary>Whether the page tells what it is, and how many the player has.</summary>
        public bool IsKnown { get; }

        /// <summary>How many the party has, also of a set that is not known, and also more than there are.</summary>
        public int Count { get; }

        /// <summary>Where the player points to be told of it. Nobody sees it, and a click does nothing.</summary>
        public Control Area { get; }

        /// <summary>The path of the picture of one that was found, or of one that is still to be.</summary>
        public string PictureOf(bool isFound) => PageLook.PathOf($"{Set.Picture}_{(isFound ? "found" : "notfound")}");
    }
}
