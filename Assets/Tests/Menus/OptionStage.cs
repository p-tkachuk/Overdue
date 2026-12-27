using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// The page of the options with everything around it made up. A column, a button or a slider is meant by what is
    /// written on it, the button without a text by "inverted", and the list of the keys by "list".
    /// </summary>
    internal sealed class OptionStage
    {
        private const int COLUMN_HEIGHT = 220;

        public OptionStage()
        {
            Board = new OptionBoard(place => Pointer = place);
            Desk = new OptionDesk(Board, Asked);
            Keys = new OptionKeys(Asked);
            Page = new OptionsPage(Painter, Painter, new OptionTexts(), new OptionMachine(Asked), Settings, Keys);
        }

        /// <summary>All that was asked of the parts around, in its order. <see cref="Taken"/> empties it.</summary>
        public List<string> Asked { get; } = new List<string>();

        public OptionPainter Painter { get; } = new OptionPainter();

        public OptionBoard Board { get; }

        public OptionDesk Desk { get; }

        public OptionSettings Settings { get; } = new OptionSettings();

        public OptionKeys Keys { get; }

        public IMenuPage Page { get; }

        /// <summary>Where the page has put the pointer last; 0, 0 when it never has.</summary>
        public Vector2 Pointer { get; private set; }

        /// <summary>The controls that the player sees.</summary>
        public string[] Seen => Board.Controls.Where(one => !one.IsHidden && !one.IsUnseen).Select(NameOf).ToArray();

        public string WithKeys => NameOf(Board.WithKeys);

        public PickList List => (PickList)Control("list");

        /// <summary>The menu opens and shows the page.</summary>
        /// <returns>The stage itself.</returns>
        public OptionStage Open()
        {
            Page.Open(Desk);
            Page.Show(0);
            Frame();
            return this;
        }

        /// <summary>The same, and he opens a setup: "ConfigureKeyboard", "ExploreMode" or "InteractiveMode".</summary>
        /// <returns>The stage itself.</returns>
        public OptionStage OpenSetup(string name)
        {
            Open();
            PointAt("GameOptions");
            Click(name);
            Asked.Clear();
            return this;
        }

        public void Frame()
        {
            Board.Frame(true);
            Page.Frame();
        }

        /// <summary>
        /// The player points at a column or a control, and leaves the pointer there. It gets the keys, but for the
        /// invisible buttons: whoever has the keys keeps them then.
        /// </summary>
        public void PointAt(string name)
        {
            Control control = Control(name);
            Board.PointedAt = control.IsHidden || control.IsDim ? null : control;
            if (Board.PointedAt?.NeverHasKeys != true)
            {
                Board.WithKeys = Board.PointedAt;
            }

            Frame();
        }

        /// <summary>He points at nothing, so that nobody has the keys.</summary>
        public void PointAtNothing()
        {
            Board.PointedAt = null;
            Board.WithKeys = null;
            Frame();
        }

        public void Click(string name)
        {
            PointAt(name);
            var button = (PushButton)Control(name);
            if (Board.PointedAt == button)
            {
                button.Clicked();
                Board.PointedAt = null;
            }

            Frame();
        }

        /// <summary>He takes hold of a slider at the first number, and drags it to the others.</summary>
        public void Drag(string name, params int[] numbers)
        {
            NumberSlider slider = Slider(name);
            foreach (int number in numbers.Where(number => number != slider.Bar.Value))
            {
                slider.Bar.Value = slider.Bar.Before = number;
                slider.Changed?.Invoke();
                Frame();
            }
        }

        public void LetGo(string name)
        {
            Slider(name).Settled?.Invoke();
            Frame();
        }

        /// <summary>The one of that name: of two only one is ever seen, as they are not in the same column.</summary>
        public Control Control(string name)
        {
            Control[] all = Board.Controls
                .Where(one => NameOf(one) == name && (!one.IsHidden || IsColumn(one))).ToArray();
            return all.Length == 1 ? all[0] : all.Single(one => !one.IsUnseen);
        }

        public PushButton Button(string name) => (PushButton)Control(name);

        public NumberSlider Slider(string name) => (NumberSlider)Control(name);

        /// <summary>A key goes down, first for the page and then along the ways, and a frame goes by.</summary>
        /// <returns>What has the keys then, or "out" when neither does anything with the key.</returns>
        public string Press(string key, HeldKeys held = HeldKeys.None)
        {
            Board.PointedAt = null;
            bool isUsed = Page.Press(key, held) || Board.Walk(key, held);
            Frame();
            return isUsed ? WithKeys : "out";
        }

        /// <summary>What was asked since the last time, in one line: "sound okay.wav; ask AcceptChanges".</summary>
        public string Taken()
        {
            string all = string.Join("; ", Asked);
            Asked.Clear();
            return all;
        }

        /// <summary>What lies under the controls, from the back to the front.</summary>
        public string[] Under() => Paint(Page.PaintUnder);

        public string[] Over() => Paint(Page.PaintOver);

        private static bool IsColumn(Control control) => control.Height == COLUMN_HEIGHT;

        private static string NameOf(Control control) => control switch
        {
            null => "nobody",
            PushButton { Height: COLUMN_HEIGHT } column =>
                column.X < 300 ? "GameOptions" : column.X < 400 ? "VideoOptions" : "AudioOptions",
            PushButton button => button.Text.Length > 0 ? button.Text : "inverted",
            NumberSlider slider => slider.Bar.Title,
            _ => "list",
        };

        private string[] Paint(Action<List<Cutout>> paint)
        {
            Painter.Forget();
            var to = new List<Cutout>();
            paint(to);
            return Painter.Read(to);
        }
    }
}
