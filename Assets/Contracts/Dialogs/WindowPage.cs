using System;
using System.Collections.Generic;

namespace Overdue.Dialogs
{
    /// <summary>
    /// What an open window shows in a frame. All texts are filled in, and only what is to be seen now is there. Made by
    /// the part Dialogs for whoever lays windows out and draws them. Places and sizes are on a screen of 640 by 480.
    /// </summary>
    public sealed class WindowPage
    {
        /// <summary>The number of the window's entry, by which it is chosen from and closed.</summary>
        public int Window { get; set; }

        /// <summary><see cref="Stories.Story.Played"/> as it opened: its text appears from then on.</summary>
        public long Opened { get; set; }

        public WindowTraits Traits { get; set; }

        /// <summary>Its titles one behind the other; empty for none.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Its texts one behind the other; empty for none.</summary>
        public string Body { get; set; } = string.Empty;

        /// <summary>What the player can choose, in the order of the file.</summary>
        public IReadOnlyList<PageChoice> Choices { get; set; } = Array.Empty<PageChoice>();

        /// <summary>Whether it has choices in the file, also when it offers none of them now.</summary>
        public bool HasChoices { get; set; }

        public IReadOnlyList<PagePicture> Pictures { get; set; } = Array.Empty<PagePicture>();

        /// <summary>Lines of text at places of their own.</summary>
        public IReadOnlyList<PagePrint> Prints { get; set; } = Array.Empty<PagePrint>();

        /// <summary>The name of its frame as the file gives it; empty for none.</summary>
        public string Style { get; set; } = string.Empty;

        /// <summary>The name of its font as the file gives it; empty for none.</summary>
        public string Font { get; set; } = string.Empty;

        /// <summary>Where it is, cut to whole numbers; null for what the file leaves out.</summary>
        public int? Left { get; set; }

        public int? Top { get; set; }

        public int? Width { get; set; }

        public int? Height { get; set; }

        /// <summary>
        /// The colours of the four corners of its box, in the order of the file and as the file has them: red in the
        /// lowest byte, then green, blue and how opaque it is. Null when the file has none.
        /// </summary>
        public IReadOnlyList<uint> Colors { get; set; }
    }

    [Flags]
    public enum WindowTraits
    {
        None = 0,

        /// <summary>It has no box behind it.</summary>
        NoBox = 1,

        /// <summary>Its body does not appear letter by letter.</summary>
        Whole = 2,

        /// <summary>It only shows while subtitles are on, and takes nothing of the player's.</summary>
        Subtitle = 4,

        /// <summary>It takes nothing of the player's: he goes on as if it was not there.</summary>
        Aside = 8,

        /// <summary>
        /// It leaves the leader and the front to others. It brings the flat pointer, but cannot be pointed at itself.
        /// </summary>
        Backdrop = 16,
    }

    /// <summary>A choice that a window offers now.</summary>
    public readonly struct PageChoice
    {
        public PageChoice(int number, string text)
        {
            Number = number;
            Text = text;
        }

        /// <summary>Its place among all choices of the window, from 0, those that do not show now included.</summary>
        public int Number { get; }

        public string Text { get; }
    }

    /// <summary>A picture that a window shows now.</summary>
    public readonly struct PagePicture
    {
        public PagePicture(string name, int left, int top, int? width, int? height, bool isBehind)
        {
            Name = name;
            Left = left;
            Top = top;
            Width = width;
            Height = height;
            IsBehind = isBehind;
        }

        /// <summary>The path of its file, or what a command has given it as a name.</summary>
        public string Name { get; }

        /// <summary>From the left edge of the window, cut to a whole number.</summary>
        public int Left { get; }

        /// <summary>From the top of the window.</summary>
        public int Top { get; }

        /// <summary>Both this and the height are null when it is as large as its file.</summary>
        public int? Width { get; }

        public int? Height { get; }

        /// <summary>Whether it stands for the window's box, and is stretched over it.</summary>
        public bool IsBehind { get; }
    }

    /// <summary>Text in a single line that the file puts anywhere in the window.</summary>
    public readonly struct PagePrint
    {
        public PagePrint(string text, int left, int top, float red, float green, float blue, float alpha, string font)
        {
            Text = text;
            Left = left;
            Top = top;
            Red = red;
            Green = green;
            Blue = blue;
            Alpha = alpha;
            Font = font;
        }

        public string Text { get; }

        /// <summary>From the left edge of the window, cut to a whole number.</summary>
        public int Left { get; }

        /// <summary>From the top of the window.</summary>
        public int Top { get; }

        /// <summary>Its colour, 0 to 1 each as the file means it, and as it comes out.</summary>
        public float Red { get; }

        public float Green { get; }

        public float Blue { get; }

        /// <summary>How opaque it is, likewise.</summary>
        public float Alpha { get; }

        /// <summary>The name of its font; empty for the window's.</summary>
        public string Font { get; }
    }
}
