using System;
using System.Collections.Generic;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>The column for the picture.</summary>
    internal sealed class OptionVideoColumn : OptionColumn
    {
        private const string MODE = "gl_mode", GAMMA = "gl_gamma", FULL = "vid_fullscreen";

        // The two of the modes that a click leads to.
        private const float LOW_MODE = 3f, HIGH_MODE = 8f;

        private const int LEFT = 351, MOVING = 2, BUTTON_LEFT = 356;
        private const int RESOLUTION_TOP = 78, WINDOW_TOP = 164, FANCY_TOP = 207;
        private const int SLIDER_LEFT = 361, SLIDER_TOP = 121;

        private const float SAID_SECONDS = 2f;

        private readonly PushButton resolution;
        private readonly OptionSlider gamma;
        private readonly PushButton window;
        private readonly PushButton fancy;
        private readonly Action<string, float> say;

        /// <param name="say">Shows a text for some seconds in place of the help.</param>
        public OptionVideoColumn(OptionTools tools, OptionNumbers numbers, Action<string, float> say)
            : base(tools, numbers, LEFT, "VideoOptions", MOVING, "fs_video")
        {
            this.say = say;
            resolution = AddButton(BUTTON_LEFT, RESOLUTION_TOP, LOW, true, "ResolutionHelp", TurnMode);
            gamma = AddSlider(
                SLIDER_LEFT, SLIDER_TOP, "GammaCorrection", "AdjustVideoGammaSetting", GAMMA);
            window = AddButton(BUTTON_LEFT, WINDOW_TOP, LOW, false, "FullScreenHelp", TurnWindow);
            fancy = AddButton(BUTTON_LEFT, FANCY_TOP, LOW, false, "FancyGraphicsHelp", TurnFancy);
            LeadRound();
        }

        public Control Resolution => resolution;

        public Control Gamma => gamma.Control;

        public Control Window => window;

        public Control Fancy => fancy;

        /// <summary>
        /// The same as for others, but for the gamma: other parts of the program change what is in use alone.
        /// </summary>
        public override void Read()
        {
            base.Read();
            gamma.GoToUsed();
        }

        public override void PaintCaptions(List<Cutout> to)
        {
            PaintCaption(to, resolution, Marked("ResolutionOptions", MODE));
            PaintCaption(to, window, Marked("WindowOptions", FULL));
            PaintCaption(to, fancy, "FancyMenuGraphics");
        }

        protected override void Name()
        {
            float mode = Numbers.Wanted(MODE);
            resolution.Text = Tools.Text(mode == LOW_MODE ? "LowRes" : mode == HIGH_MODE ? "HiRes" : "Custom");
            window.Text = Tools.Text(Numbers.Wanted(FULL) == 0f ? "Windowed" : "FullScreen");
            fancy.Text = Tools.Text(Numbers.IsFancy ? "On" : "Off");
        }

        private string Marked(string caption, string setting) =>
            Numbers.IsWaiting(setting) ? caption + "Marked" : caption;

        private void TurnMode()
        {
            bool isHigh = Numbers.Wanted(MODE) == LOW_MODE;
            Numbers.Want(MODE, isHigh ? HIGH_MODE : LOW_MODE);
            Say(isHigh ? "HighResolutionSelected" : "LowResolutionSelected", MODE);
        }

        // Not only after the menu, as the resolution: he sees at once what he has chosen.
        private void TurnWindow()
        {
            bool isFull = Numbers.Wanted(FULL) == 0f;
            Numbers.Want(FULL, isFull ? 1f : 0f);
            Numbers.Use(FULL);
            Say(isFull ? "FullScreenModeSelected" : "WindowedModeSelected", FULL);
        }

        private void TurnFancy()
        {
            Numbers.Want(OptionNumbers.FANCY, Numbers.IsFancy ? 0f : 1f);
            Numbers.Use(OptionNumbers.FANCY);
        }

        private void Say(string chosen, string setting)
        {
            string later = Numbers.IsWaiting(setting) ? Tools.Text("AppliedAfterExitingTheMenu") : string.Empty;
            say(Tools.Text(chosen) + later, SAID_SECONDS);
        }
    }
}
