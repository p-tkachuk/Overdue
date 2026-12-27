using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>The column for the game: the three setups, where it can be saved, and the subtitles.</summary>
    internal sealed class OptionGameColumn : OptionColumn
    {
        private const string SAVING = "savealways", SUBTITLES = "subtitles";

        private const int LEFT = 208, MOVING = 1, BUTTON_LEFT = 213;
        private const int KEYS_TOP = 59, EXPLORE_TOP = 97, INTERACTIVE_TOP = 135, SAVE_TOP = 181, SUBTITLES_TOP = 216;

        // The text that tells of a setup.
        private const string STORY_FONT = "anoxthin";
        private const int STORY_LEFT = 223, STORY_RIGHT = 382, STORY_DOWN = 280;

        // The texts for the numbers of the setting, from 0. The last one stands for all others too.
        private static readonly IReadOnlyList<string> SUBTITLE_TEXTS = new[]
        {
            "VoiceOversOnly", "SubtitlesOnly", "SubtitlesAndVoiceOvers",
        };

        private readonly PushButton savePoints;
        private readonly PushButton subtitles;

        /// <param name="open">Asked with the button of the setup that is to open.</param>
        public OptionGameColumn(OptionTools tools, OptionNumbers numbers, Action<Control> open)
            : base(tools, numbers, LEFT, "GameOptions", MOVING, "fs_config")
        {
            Keys = AddButton(
                BUTTON_LEFT, KEYS_TOP, HIGH, true, "ConfiguresKeyboardKeyBindings", () => open(Keys));
            Explore = AddButton(BUTTON_LEFT, EXPLORE_TOP, HIGH, true, "ExploreModeHelp", () => open(Explore));
            Interactive = AddButton(
                BUTTON_LEFT, INTERACTIVE_TOP, HIGH, true, "InteractiveModeHelp", () => open(Interactive));
            savePoints = AddButton(BUTTON_LEFT, SAVE_TOP, LOW, false, "SavePointsHelp", TurnSaving);
            subtitles = AddButton(BUTTON_LEFT, SUBTITLES_TOP, HIGH, true, "SubtitleOptionsHelp", TurnSubtitles);
            subtitles.Font = OptionTools.BAR_FONT;
            Keys.Text = tools.Text("ConfigureKeyboard");
            Explore.Text = tools.Text("ExploreMode");
            Interactive.Text = tools.Text("InteractiveMode");
            LeadRound();
        }

        /// <summary>The buttons that open a setup.</summary>
        public PushButton Keys { get; }

        public PushButton Explore { get; }

        public PushButton Interactive { get; }

        public Control SavePoints => savePoints;

        public Control Subtitles => subtitles;

        private bool CanSaveAnywhere => Numbers.Wanted(SAVING) >= 1f;

        private int SubtitlesNow
        {
            get
            {
                int last = SUBTITLE_TEXTS.Count - 1;
                int now = (int)Numbers.Wanted(SUBTITLES);
                return now < 0 || now > last ? last : now;
            }
        }

        public override void PaintSheet(List<Cutout> to, Control pointedAt)
        {
            base.PaintSheet(to, pointedAt);
            string story = pointedAt == Explore ? "ExploreModeText"
                : pointedAt == Interactive ? "InteractiveModeText" : null;
            if (story != null)
            {
                var room = new TextRoom(STORY_LEFT, STORY_RIGHT, STORY_LEFT, Tools.HeadHeight + STORY_DOWN);
                Tools.Painter.Font(STORY_FONT)?.Flow(to, Tools.Text(story), room, Vector4.One);
            }
        }

        public override void PaintCaptions(List<Cutout> to)
        {
            PaintCaption(to, savePoints, "SavePoints");
            PaintCaption(to, subtitles, "SubtitleOptions");
        }

        protected override void Name()
        {
            savePoints.Text = Tools.Text(CanSaveAnywhere ? "Anywhere" : "TimeMinders");
            subtitles.Text = Tools.Text(SUBTITLE_TEXTS[SubtitlesNow]);
        }

        protected override string PictureFor(Control pointedAt) =>
            pointedAt == Explore ? "fs_explore" : pointedAt == Interactive ? "fs_interactive" : null;

        private void TurnSaving()
        {
            Numbers.Want(SAVING, CanSaveAnywhere ? 0f : 1f);
            Numbers.Use(SAVING);
        }

        private void TurnSubtitles()
        {
            Numbers.Want(SUBTITLES, (SubtitlesNow + 1) % SUBTITLE_TEXTS.Count);
            Numbers.Use(SUBTITLES);
        }
    }
}
