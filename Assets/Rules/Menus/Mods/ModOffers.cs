using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Flow;
using Overdue.Painting;

namespace Overdue.Menus
{
    /// <summary>What lies in the two lists while a menu is open, and what comes of their rows.</summary>
    internal sealed class ModOffers
    {
        private readonly ModColumns columns;
        private readonly ModGames known;
        private readonly IFlow flow;
        private IReadOnlyList<ModGame> games = Array.Empty<ModGame>();
        private IReadOnlyList<SeenScene> scenes = Array.Empty<SeenScene>();

        public ModOffers(ModColumns columns, ModGames known, IFlow flow, ModStarter starter)
        {
            this.columns = columns;
            this.known = known;
            this.flow = flow;
            Serve(columns.Games.List, starter, () =>
            {
                ModGame game = ChosenGame;
                if (game != null)
                {
                    starter.StartGame(() => known.Begin(game));
                }
            });
            Serve(columns.Scenes.List, starter, () =>
            {
                SeenScene scene = ChosenScene;
                if (scene != null)
                {
                    starter.StartScene(() => flow.Watch(scene));
                }
            });
        }

        /// <summary>Null for none.</summary>
        public ModGame ChosenGame => games.ElementAtOrDefault(columns.Games.List.Chosen);

        /// <summary>Null for none.</summary>
        public SeenScene ChosenScene => scenes.ElementAtOrDefault(columns.Scenes.List.Chosen);

        /// <summary>
        /// Fills both lists anew, as the menu opens. They stay as they are then, whatever is found meanwhile.
        /// </summary>
        public void Fill()
        {
            games = known.All.ToArray();
            scenes = flow.SeenScenes();
            columns.Games.Fill(games.Select(one => one.Name));
            columns.Scenes.Fill(scenes.Select(one => one.Title));
        }

        private static void Serve(PickList list, ModStarter starter, Action start)
        {
            list.HasChosen = starter.Choose;
            list.Started = start;
        }
    }
}
