using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>The setup of the view while the leader walks, or while he stands: how it follows the mouse.</summary>
    internal sealed class OptionViewSetup : OptionSetup
    {
        private const string PITCH = "m_pitch";

        private const int TITLE_TOP = 260, HEADINGS_DOWN = 265, CAMERA_MIDDLE = 509, MOUSE_MIDDLE = 329;
        private const int MOUSE_LEFT = 279, CAMERA_LEFT = 459;

        // The tops of the sliders, side by side in both halves.
        private const int FIRST_TOP = 300, SECOND_TOP = 328, THIRD_TOP = 356, FOURTH_TOP = 384, FIFTH_TOP = 412;
        private const int BOX_LEFT = 261, BOX_TOP = 360, BOX_SIZE = 16, BOX_MIDDLE = 269;

        private readonly OptionNumbers numbers;
        private readonly string before;
        private readonly string title;
        private readonly OptionSlider down;
        private readonly PushButton box;
        private readonly List<OptionSlider> sliders = new List<OptionSlider>();
        private bool isInverted;
        private bool wasInverted;

        /// <param name="before">What the names of its settings begin with.</param>
        /// <param name="title">The name of the text over all.</param>
        /// <param name="hasBorders">Whether the pointer moves the view from the borders of the screen.</param>
        public OptionViewSetup(
            OptionTools tools, OptionNumbers numbers, string before, string title, bool hasBorders, Action close)
            : base(tools, MakeQuestions(tools), close)
        {
            this.numbers = numbers;
            this.before = before;
            this.title = title;
            OptionSlider all = AddSlider(
                MOUSE_LEFT, FIRST_TOP, "Sensitivity", "AdjustYourOverallMouseSensitivity", "sensitivity");
            OptionSlider across = AddSlider(
                MOUSE_LEFT, SECOND_TOP, "XSensitivity", "AdjustYourMouseXAxisSensitivity", "m_yaw");
            box = new PushButton(BOX_LEFT, BOX_TOP)
            {
                Width = BOX_SIZE, Height = BOX_SIZE, Help = tools.Text("ToggleInvertingMouseYAxis"), Clicked = TurnBox,
            };
            down = AddSlider(MOUSE_LEFT, THIRD_TOP, "YSensitivity", "AdjustYourMouseYAxisSensitivity", PITCH);
            Control[] mouse = { all.Control, across.Control, box, down.Control };

            int count = sliders.Count;
            AddSlider(CAMERA_LEFT, FIRST_TOP, "CameraLag", "CameraLagHelp", "cam_lagfactor");
            AddSlider(CAMERA_LEFT, SECOND_TOP, "CameraDistance", "CameraDistanceHelp", "cam_fardist");
            AddSlider(CAMERA_LEFT, THIRD_TOP, "CameraHeight", "CameraHeightHelp", "cam_lift");
            if (hasBorders)
            {
                AddBorders();
            }

            Control[] camera = sliders.Skip(count).Select(slider => (Control)slider.Control).ToArray();
            Lay(camera[0], mouse.Concat(camera).ToArray());
            LeadRound(mouse, camera[0], null);
            LeadRound(camera, null, mouse[0]);
        }

        public override bool HasChange => isInverted != wasInverted || sliders.Any(slider => slider.HasChange);

        public override void PaintUnder(List<Cutout> to)
        {
            int top = Tools.HeadHeight + HEADINGS_DOWN;
            Tools.WriteInMiddle(to, OptionTools.HEAD_FONT, title, TITLE_MIDDLE, TITLE_TOP);
            Tools.WriteInMiddle(to, OptionTools.TEXT_FONT, "CameraSettings", CAMERA_MIDDLE, top);
            Tools.WriteInMiddle(to, OptionTools.TEXT_FONT, "MouseSetup", MOUSE_MIDDLE, top);
        }

        public override void PaintOver(List<Cutout> to) => Tools.WriteInMiddle(
            to, OptionTools.SMALL_FONT, "Inv", BOX_MIDDLE, BOX_TOP - Tools.HeightOf(OptionTools.SMALL_FONT));

        protected override void Read()
        {
            foreach (OptionSlider slider in sliders)
            {
                slider.Release();
                slider.Read();
            }

            wasInverted = numbers.Wanted(before + PITCH) < 0f;
            Invert(wasInverted);
        }

        protected override void Write() =>
            sliders.ForEach(slider => slider.Write(slider == down && isInverted));

        protected override void GoToStart()
        {
            sliders.ForEach(slider => slider.GoToStart());
            Invert(numbers.Start(before + PITCH) < 0f);
        }

        private static OptionQuestions MakeQuestions(OptionTools tools) => new OptionQuestions(tools)
        {
            Accepting = new[]
            {
                "AcceptAnalogQuestion", "AcceptAnalogHelp", "KeepModifyingAnalogDeviceSettings",
                "AbortAnalogSetupHelp",
            },
            Aborting = new[] { "AbortAnalogQuestion", "AbortAnalogHelp", "KeepModifyingAnalogDeviceSettings" },
            Reloading = new[] { "DefaultAnalogQuestion", "DefaultAnalogYesHelp", "DefaultAnalogNoHelp" },
        };

        // The inner border is never below the outer one. The one that is set takes the other along.
        private void AddBorders()
        {
            OptionSlider inner = AddSlider(
                CAMERA_LEFT, FOURTH_TOP, "ScreenInnerBorder", "AdjustScreenCursorInsideBorderSize", "cam_ih", "cam_iv");
            OptionSlider outer = AddSlider(
                CAMERA_LEFT, FIFTH_TOP, "ScreenOuterBorder", "AdjustScreenCursorOutsideBorderSensitivity", "cam_oh",
                "cam_ov");
            inner.HasBeenSet = () => outer.Percent = Math.Min(outer.Percent, inner.Percent);
            outer.HasBeenSet = () => inner.Percent = Math.Max(inner.Percent, outer.Percent);
        }

        private OptionSlider AddSlider(int x, int y, string name, string help, params string[] settings)
        {
            var slider = new OptionSlider(
                Tools, numbers, x, y, name, help, settings.Select(setting => before + setting).ToArray());
            sliders.Add(slider);
            return slider;
        }

        private void LeadRound(Control[] half, Control next, Control back)
        {
            foreach ((Control up, Control control, Control below) in OptionWays.Round(half))
            {
                control.Ways = MakeWays(next, back, up, below);
            }
        }

        private void TurnBox()
        {
            Tools.Okay();
            Invert(!isInverted);
        }

        private void Invert(bool isOn)
        {
            isInverted = isOn;
            string picture = isOn ? "fs_checkon" : "fs_checkoff";
            box.Picture = OptionTools.PathOf(picture);
            box.BrightPicture = box.PressedPicture = OptionTools.PathOf(picture + "_hi");
        }
    }
}
