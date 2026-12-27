using System;
using Overdue.Painting;

namespace Overdue.Menus
{
    /// <summary>
    /// A slider for a setting, or for two that go together. It is set as the player takes hold of it and as he lets it
    /// go; while he drags only the slider itself moves.
    /// </summary>
    internal sealed class OptionSlider
    {
        private readonly OptionNumbers numbers;
        private readonly string[] settings;

        // Whether it has been set since the player took hold of it.
        private bool isHeld;

        /// <param name="title">The name of the text over it.</param>
        /// <param name="help">The name of the text in the line of help.</param>
        /// <param name="settings">Of several the first says where it begins, and all are written.</param>
        public OptionSlider(
            OptionTools tools, OptionNumbers numbers, int x, int y, string title, string help,
            params string[] settings)
        {
            this.numbers = numbers;
            this.settings = settings;
            Control = new NumberSlider(x, y)
            {
                Help = tools.Text(help),
                Changed = Hold,
                Settled = () =>
                {
                    isHeld = false;
                    HasBeenSet?.Invoke();
                    tools.Okay();
                },
            };
            Control.Bar.Title = tools.Text(title);
            Control.Bar.TitleColor = OptionTools.BLACK;
        }

        public NumberSlider Control { get; }

        /// <summary>Asked each time when the player has set it.</summary>
        public Action HasBeenSet { get; set; }

        public float Percent
        {
            get => Control.Bar.Value;
            set => Control.Bar.Value = Control.Bar.Before = value;
        }

        /// <summary>Whether it is not at its mark.</summary>
        public bool HasChange => Percent != Control.Bar.Mark;

        /// <summary>It is shown anew: nobody holds it.</summary>
        public void Release() => isHeld = false;

        /// <summary>Goes to what the player wants, and puts its mark there.</summary>
        public void Read() => Percent = Control.Bar.Mark = numbers.PercentOf(settings[0], numbers.Wanted(settings[0]));

        /// <summary>Goes to what is in use, and leaves its mark.</summary>
        public void GoToUsed() => Percent = numbers.PercentOf(settings[0], numbers.InUse(settings[0]));

        /// <summary>Goes to what the setting is at first, and leaves its mark.</summary>
        public void GoToStart() => Percent = numbers.PercentOf(settings[0], numbers.Start(settings[0]));

        /// <summary>Has the settings go by it. They come to use later.</summary>
        /// <param name="isBelowZero">Whether the numbers get a minus.</param>
        public void Write(bool isBelowZero = false)
        {
            foreach (string setting in settings)
            {
                numbers.WantPercent(setting, Percent, isBelowZero);
            }
        }

        /// <summary>Has the settings go by it, and the program too.</summary>
        public void WriteAndUse()
        {
            foreach (string setting in settings)
            {
                if (numbers.WantPercent(setting, Percent))
                {
                    numbers.Use(setting);
                }
            }
        }

        private void Hold()
        {
            if (!isHeld)
            {
                isHeld = true;
                HasBeenSet?.Invoke();
            }
        }
    }
}
