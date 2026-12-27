using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Flow;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>The column with the slots, into which the player saves his game.</summary>
    internal sealed class SaveColumn : GamesColumn
    {
        private const int LEFT = 494, PICTURE = 2;

        private const int SLOT_LEFT = 496, SLOT_TOP = 59, SLOT_WIDTH = 115, SLOT_HEIGHT = 19;

        private const int LINE_WIDTH = 175;

        private const float SAID_SECONDS = 3f;

        // The setting that lets the player save at every place.
        private const string ANYWHERE = "u_savealways";

        // Not one of the game's texts.
        private const string ONLY_AT_PLACE =
            "Saving needs a TimeMinder here. Save Points in the options can allow it anywhere.";

        private readonly KeptGames games;
        private readonly ISettings settings;
        private readonly IFlow flow;
        private readonly IPictures pictures;
        private readonly Action saved;
        private readonly PushButton[] slots;

        /// <param name="saved">Asked when the game has been saved: the saved games are others now.</param>
        public SaveColumn(
            GamesTools tools, GamesSheet sheet, KeptGames games, ISettings settings, IFlow flow, IPictures pictures,
            Action saved)
            : base(tools, sheet, LEFT, "SaveUniverse", PICTURE)
        {
            this.games = games;
            this.settings = settings;
            this.flow = flow;
            this.pictures = pictures;
            this.saved = saved;
            slots = Enumerable.Range(0, KeptGames.SLOTS).Select(Make).ToArray();
            LeadRound(slots);
        }

        public override IReadOnlyList<Control> Controls => slots;

        /// <summary>The first slot.</summary>
        public Control FirstSlot => slots[0];

        /// <summary>The first empty slot; null when there is none.</summary>
        public override Control Entry => slots.Where((_, at) => games.InSlots[at] == null).FirstOrDefault();

        /// <summary>The first empty slot, or else the last one.</summary>
        public override Control EntryFromOutside => Entry ?? slots[^1];

        public override string WhyNot
        {
            get
            {
                SaveHindrance why = Visit.Desk.WhyNotSave;
                if (why != SaveHindrance.None && why != SaveHindrance.WrongPlace)
                {
                    return Tools.Text("YouCannotSaveNow");
                }

                return Visit.IsAtWrongPlace && settings.Number(ANYWHERE) == 0f ? ONLY_AT_PLACE : null;
            }
        }

        /// <summary>The saved games have been asked for anew.</summary>
        public void Fill()
        {
            for (int at = 0; at < slots.Length; at++)
            {
                slots[at].Text = Describe(games.InSlots[at]);
            }
        }

        public override void PaintSheet(List<Cutout> to, bool isFancy)
        {
            Sheet.PaintPicturePlace(to);
            Sheet.PaintHead(to, "SaveCurrentUniverse");
            int y = Sheet.Head(to, Tools.Text("SelectedSlot"), Sheet.Top);
            int chosen = Array.IndexOf(slots, Visit.Desk.Board.WithKeys);
            KeptGame game = chosen < 0 ? null : games.InSlots[chosen];
            if (chosen >= 0)
            {
                PaintSlot(to, game, y);
            }

            Sheet.PaintCurrent(to, Visit, LINE_WIDTH);
            Sheet.PaintPicture(to, game?.ReadPicture());
        }

        // The last line is on the button already.
        private void PaintSlot(List<Cutout> to, KeptGame game, int y)
        {
            int count = game?.Lines.Count ?? 0;
            if (count == 0)
            {
                Sheet.Line(to, Tools.Text("NothingInSlot"), y);
            }
            else
            {
                Sheet.Lines(to, game.Lines.Take(Math.Max(count - 1, 1)), y, LINE_WIDTH);
            }
        }

        private PushButton Make(int at)
        {
            PushButton button = MakeButton(SLOT_LEFT, SLOT_TOP + at * SLOT_HEIGHT, SLOT_WIDTH, SLOT_HEIGHT);
            button.Font = GamesTools.SMALL_FONT;
            button.Help = Tools.Text("SaveYourGameToSlot", at + 1);
            button.Clicked = () => Choose(at);
            return button;
        }

        private string Describe(KeptGame game)
        {
            if (game == null)
            {
                return Tools.Text("EmptySlot");
            }

            string line = game.Lines.Count > 0 ? game.Lines[^1] : Tools.Text("NoComment");
            return $"{line} ({GamesText.HoursAndMinutes(game.Saved.Played, 2)})";
        }

        private void Choose(int at)
        {
            Tools.Play(GamesTools.OKAY);
            if (games.InSlots[at] == null)
            {
                Save(at + 1);
            }
            else
            {
                Visit.Desk.Ask(Tools.Ask(
                    "SaveGame", "OverwriteSlotWarning", "OverwriteQuestion", "OverwriteTheExistingSavedGame",
                    "OverwriteNoHelp", () => Save(at + 1)));
            }
        }

        private void Save(int slot)
        {
            Picture photograph = Visit.Photograph;
            if (flow.Save(slot, photograph == null ? null : pictures.Write(photograph)))
            {
                Visit.Desk.HasSaved = true;
                Visit.Desk.Say(Tools.Text("GameSaved"), SAID_SECONDS);
                saved();
                Tools.Play(GamesTools.WORK);
            }
        }
    }
}
