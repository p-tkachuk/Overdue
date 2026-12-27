using System.Collections.Generic;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Stories;
using Overdue.Walks;

namespace Overdue.Skills
{
    /// <summary>Has somebody take a thing of the level. Only one can at a time.</summary>
    internal sealed class Takings
    {
        // The word of a thing that names its record.
        private const string RECORD = "message";

        private readonly Level level;
        private readonly Story story;
        private readonly IGameRecords records;
        private readonly Contents contents;
        private readonly ThingView view;
        private readonly IWalksRun walks;
        private readonly Holds holds;
        private readonly ISettings settings;
        private readonly IDialogsRun dialogs;
        private readonly FoundLines screen;

        // Null while nobody is taking anything.
        private Taking taking;

        /// <param name="screen">Where what was found is shown.</param>
        public Takings(
            Level level, Story story, IGameRecords records, Contents contents, ThingView view, IWalksRun walks,
            Holds holds, ISettings settings, IDialogsRun dialogs, FoundLines screen)
        {
            this.level = level;
            this.story = story;
            this.records = records;
            this.contents = contents;
            this.view = view;
            this.walks = walks;
            this.holds = holds;
            this.settings = settings;
            this.dialogs = dialogs;
            this.screen = screen;
        }

        public bool IsBusy => taking != null;

        /// <summary>
        /// The party has what is in the thing at once, and somebody goes there to take it. Nothing happens when it is
        /// nothing that can be taken, or somebody is taking something already.
        /// </summary>
        public void Begin(Entity taker, Entity thing)
        {
            GameRecord record = IsBusy || !CanBeTaken(thing) ? null : records.Find(thing.Word(RECORD));
            if (record == null)
            {
                return;
            }

            IReadOnlyList<string> found = contents.Give(thing, record);
            story.Gone.All.Add(new GoneThings(Gone.NumberOf(level.Map.Name), thing.Place));
            view.GoTo(thing.Place);
            var hold = new TakerHold(taker, taker == level.Leader, holds, settings, dialogs);
            Errand errand = ThingWay.Find(level, taker, thing);
            taking = new Taking(level, taker, thing, errand, hold, screen, found);
            walks.Send(taker, errand);
        }

        public void Tick()
        {
            if (taking != null && !taking.Tick())
            {
                End();
            }
        }

        /// <summary>Lets go of who is taking something. Nothing more is found.</summary>
        public void End()
        {
            taking?.End();
            taking = null;
        }

        private static bool CanBeTaken(Entity thing) =>
            !thing.IsEmpty && (thing.Kind?.Nature == Nature.Pickup || thing.Kind?.Nature == Nature.Chest);
    }
}
