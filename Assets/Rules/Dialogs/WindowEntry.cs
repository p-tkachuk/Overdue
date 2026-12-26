using System;
using System.Collections.Generic;

namespace Overdue.Dialogs
{
    /// <summary>A window as its file has it. Once it is read it does not change.</summary>
    internal sealed class WindowEntry : Entry
    {
        public WindowEntry(int number)
            : base(number)
        {
        }

        public List<WindowText> Titles { get; } = new List<WindowText>();

        public List<WindowText> Bodies { get; } = new List<WindowText>();

        public List<WindowChoice> Choices { get; } = new List<WindowChoice>();

        public List<WindowPrint> Prints { get; } = new List<WindowPrint>();

        public List<WindowPicture> Pictures { get; } = new List<WindowPicture>();

        /// <summary>Its place and size; null for each that is left out.</summary>
        public Operand Left { get; set; }

        public Operand Top { get; set; }

        public Operand Width { get; set; }

        public Operand Height { get; set; }

        /// <summary>Null when the file has none.</summary>
        public IReadOnlyList<uint> Colors { get; set; }

        public string Style { get; set; } = string.Empty;

        public string Font { get; set; } = string.Empty;

        public WindowFlags Flags { get; set; }

        /// <summary>The entry that follows it, as a text; null for none.</summary>
        public string Next { get; set; }

        /// <summary>The entries that run as it opens, in every frame, and as it closes; 0 for none.</summary>
        public int First { get; set; }

        public int Always { get; set; }

        public int Last { get; set; }

        /// <summary>The numbers of the windows that open with it.</summary>
        public List<int> Others { get; } = new List<int>();

        /// <summary>Null when nobody talks in it.</summary>
        public WindowTalk Talk { get; set; }

        /// <summary>Null when it wants none.</summary>
        public WindowView View { get; set; }

        public bool Has(WindowFlags one) => (Flags & one) != 0;
    }

    /// <summary>By the numbers of the files.</summary>
    [Flags]
    internal enum WindowFlags
    {
        NoBox = 0x2,
        Whole = 0x4,

        /// <summary>It does not take the leader as it opens.</summary>
        TakesNobody = 0x8,

        /// <summary>It does not let go of the leader as it closes.</summary>
        LetsNobodyGo = 0x10,

        Subtitle = 0x20,
        Backdrop = 0x20000000,
        Aside = 0x40000000,
    }

    /// <summary>A text that a window shows if its condition holds.</summary>
    internal sealed class WindowText
    {
        /// <param name="condition">Null for one that always shows.</param>
        public WindowText(Operand condition, string text, IReadOnlyList<Operand> values)
        {
            Condition = condition;
            Text = text;
            Values = values;
        }

        public Operand Condition { get; }

        public string Text { get; }

        /// <summary>What the places in the text are filled with.</summary>
        public IReadOnlyList<Operand> Values { get; }
    }

    internal sealed class WindowChoice
    {
        /// <param name="entry">The number of what runs when it is taken; 0 for none.</param>
        public WindowChoice(WindowText text, int entry)
        {
            Text = text;
            Entry = entry;
        }

        public WindowText Text { get; }

        public int Entry { get; }
    }

    /// <summary>A line at a place of its own. What the file leaves out is null.</summary>
    internal sealed class WindowPrint
    {
        public Operand Left { get; set; }

        public Operand Top { get; set; }

        public Operand Alpha { get; set; }

        public Operand Red { get; set; }

        public Operand Green { get; set; }

        public Operand Blue { get; set; }

        public string Font { get; set; } = string.Empty;

        public WindowText Text { get; set; }
    }

    /// <summary>What the file leaves out is null.</summary>
    internal sealed class WindowPicture
    {
        public Operand Condition { get; set; }

        public string Name { get; set; } = string.Empty;

        public Operand Left { get; set; }

        public Operand Top { get; set; }

        public Operand Width { get; set; }

        public Operand Height { get; set; }

        /// <summary>Whether it is stretched behind the window.</summary>
        public bool IsBehind { get; set; }
    }
}
