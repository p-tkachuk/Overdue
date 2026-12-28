using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// The page with the three sets of things that the player can collect, and how many of each he has.
    /// </summary>
    public sealed class CollectablesPage : IMenuPage
    {
        private readonly PageLook look;
        private readonly CollectedPainter painter;

        // New each time that the menu opens.
        private IMenuDesk desk;
        private IReadOnlyList<CollectedSet> sets = Array.Empty<CollectedSet>();

        public CollectablesPage(IPainter painter, IPanels panels, IGameTexts texts)
        {
            look = new PageLook(painter, panels, texts);
            this.painter = new CollectedPainter(look);
        }

        public string Name => look.Text("Collectables");

        public string Help => look.Text("ViewCollectableItemsYouveGathered");

        /// <summary>When the player knows of at least one set.</summary>
        public bool CanOpen => sets.Any(one => one.IsKnown);

        public bool LetsPass => true;

        public Control First => null;

        public Control Last => null;

        public void Open(IMenuDesk desk)
        {
            this.desk = desk;
            sets = CollectableSet.ALL.Select(set => new CollectedSet(set, desk.Story, look)).ToArray();
        }

        public void Show(int item)
        {
            foreach (CollectedSet one in sets)
            {
                desk.Board.Add(one.Area);
            }
        }

        public void Hide()
        {
            foreach (CollectedSet one in sets)
            {
                desk.Board.Remove(one.Area);
            }
        }

        /// <summary>Whoever is pointed at gets the keys, and an area has no use for them.</summary>
        public void Frame()
        {
            if (Of(desk.Board.WithKeys) != null)
            {
                desk.Board.WithKeys = null;
            }
        }

        public bool Press(string key, HeldKeys held) => false;

        public bool MayLeave(bool closes, Action go) => true;

        public void PaintUnder(List<Cutout> to)
        {
            painter.PaintBox(to, Of(desk.Board.PointedAt));
            foreach (CollectedSet one in sets)
            {
                painter.PaintSet(to, one);
            }
        }

        public void PaintOver(List<Cutout> to)
        {
        }

        /// <summary>The set whose area a control is; null for every other control, and for none.</summary>
        private CollectedSet Of(Control control) =>
            control == null ? null : sets.FirstOrDefault(one => one.Area == control);
    }
}
