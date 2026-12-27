using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// One of the three columns of the options. The player chooses it by pointing at it; before that its controls are
    /// not seen, but can get the keys.
    /// </summary>
    internal abstract class OptionColumn
    {
        /// <summary>How high most buttons are, and those with room for two lines.</summary>
        protected const int LOW = 24, HIGH = 38;

        private const int TOP = 30, WIDTH = 120, HEIGHT = 220, BUTTON_WIDTH = 110;

        // What is seen of a chosen column below all three.
        private const int NAME_MIDDLE = 427, NAME_TOP = 260;
        private const int PICTURE_LEFT = 395, PICTURE_DOWN = 275, PICTURE_WIDTH = 217, PICTURE_END = 455;

        // How far a caption reaches into its button.
        private const int CAPTION_DOWN = 2;

        private readonly PanelColumn look;
        private readonly string name;
        private readonly string picture;
        private readonly List<PushButton> buttons = new List<PushButton>();
        private readonly List<OptionSlider> sliders = new List<OptionSlider>();
        private readonly List<Control> controls = new List<Control>();

        /// <param name="name">The name of the text on it.</param>
        /// <param name="moving">Which of the moving pictures it has.</param>
        /// <param name="picture">The one that is shown below while it is chosen.</param>
        protected OptionColumn(
            OptionTools tools, OptionNumbers numbers, int left, string name, int moving, string picture)
        {
            Tools = tools;
            Numbers = numbers;
            this.name = name;
            this.picture = picture;
            look = new PanelColumn
            {
                From = new Vector2(left, TOP), Size = new Vector2(WIDTH, HEIGHT), Name = tools.Text(name),
                Picture = moving,
            };
            Cover = new PushButton(left, TOP)
            {
                Width = WIDTH, Height = HEIGHT, IsUnseen = true, NeverHasKeys = true,
            };
        }

        /// <summary>The button over all of it that is there to be pointed at, until it is chosen.</summary>
        public PushButton Cover { get; }

        /// <summary>What is in it, from the top to the bottom.</summary>
        public IReadOnlyList<Control> Controls => controls;

        protected OptionTools Tools { get; }

        protected OptionNumbers Numbers { get; }

        protected IReadOnlyList<OptionSlider> Sliders => sliders;

        public void Choose(bool isChosen)
        {
            look.IsChosen = isChosen;
            Cover.IsHidden = isChosen;
            controls.ForEach(control => control.IsUnseen = control.IsDim = !isChosen);
            if (isChosen)
            {
                Release();
            }
        }

        /// <summary>It is shown anew: nobody holds one of its sliders.</summary>
        public void Release() => sliders.ForEach(slider => slider.Release());

        /// <summary>A setup takes its place, or no longer does.</summary>
        public void StandBack(bool isBack)
        {
            look.IsDim = isBack;
            Cover.Help = isBack ? Tools.Text("ModifyingSettings") : null;
        }

        /// <summary>Has the sliders and their marks go to the settings.</summary>
        public virtual void Read() => sliders.ForEach(slider => slider.Read());

        /// <summary>Has the buttons say what the settings are now.</summary>
        public void Refresh()
        {
            bool isFancy = Numbers.IsFancy;
            buttons.ForEach(button => button.HasBack = isFancy);
            Name();
        }

        public void PaintFrame(List<Cutout> to, bool hasPicture) => Tools.Panels.Column(to, look, hasPicture);

        public void PaintName(List<Cutout> to) => Tools.Panels.ColumnName(to, look);

        /// <summary>Adds what is told of it below the columns while it is chosen.</summary>
        /// <param name="pointedAt">What the player points at.</param>
        public virtual void PaintSheet(List<Cutout> to, Control pointedAt)
        {
            Tools.WriteInMiddle(to, OptionTools.HEAD_FONT, name, NAME_MIDDLE, NAME_TOP);
            int top = Tools.HeadHeight + PICTURE_DOWN;
            var from = new Vector2(PICTURE_LEFT, top);
            var size = new Vector2(PICTURE_WIDTH, PICTURE_END - top);
            Tools.Panels.Panel(to, from, size);
            Tools.Painter.Picture(
                to, OptionTools.PathOf(PictureFor(pointedAt) ?? picture), from, size, Vector4.One);
        }

        /// <summary>Adds what stands over its buttons while it is chosen.</summary>
        public abstract void PaintCaptions(List<Cutout> to);

        /// <summary>Has the buttons whose texts go by settings have the right ones.</summary>
        protected abstract void Name();

        /// <summary>The picture that is shown in place of the usual one; null for that.</summary>
        protected virtual string PictureFor(Control pointedAt) => null;

        /// <param name="help">The name of the text in the line of help.</param>
        protected PushButton AddButton(int x, int y, int height, bool isWrapped, string help, Action clicked)
        {
            string shade = OptionTools.PathOf("fs_alphasquare");
            var button = new PushButton(x, y)
            {
                Width = BUTTON_WIDTH, Height = height, IsWrapped = isWrapped, Font = OptionTools.TEXT_FONT,
                Help = Tools.Text(help), IsStretched = true, Picture = shade, BrightPicture = shade,
                PressedPicture = shade, DimPicture = shade,
                Clicked = () =>
                {
                    Tools.Okay();
                    clicked();
                },
            };
            buttons.Add(button);
            controls.Add(button);
            return button;
        }

        /// <summary>A slider that has its setting, and the program too, go by it whenever it is set.</summary>
        protected OptionSlider AddSlider(int x, int y, string title, string help, string setting)
        {
            var slider = new OptionSlider(Tools, Numbers, x, y, title, help, setting);
            slider.HasBeenSet = slider.WriteAndUse;
            sliders.Add(slider);
            controls.Add(slider.Control);
            return slider;
        }

        /// <summary>Has the keys up and down lead round among the controls. Asked when all are there.</summary>
        protected void LeadRound()
        {
            foreach ((Control up, Control control, Control down) in OptionWays.Round(controls))
            {
                control.Ways = new Ways { Up = up, Down = down };
            }
        }

        /// <param name="caption">The name of its text.</param>
        protected void PaintCaption(List<Cutout> to, PushButton button, string caption) => Tools.WriteInMiddle(
            to, OptionTools.SMALL_FONT, caption, button.X + button.Width / 2,
            button.Y - Tools.HeightOf(OptionTools.SMALL_FONT) + CAPTION_DOWN);
    }
}
