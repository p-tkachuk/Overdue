using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// A board that says in words what it shows, so that a test needs to know nothing of how the code keeps its
    /// controls. A row of a list is 12 high.
    /// </summary>
    internal sealed class ChoiceBoard : IControlBoard
    {
        private const string FOLDER = "graphics/interface/battle/";
        private const string LIST_FRAME = "graphics/interface/windows/battle_border2.tga";
        private const int ROW = 12;

        private readonly Pointer pointer;
        private readonly List<Control> controls = new List<Control>();
        private Control pressed;
        private bool wasDown;

        public ChoiceBoard(Pointer pointer) => this.pointer = pointer;

        /// <summary>What <see cref="Frame"/> was told last; null before the first time.</summary>
        public bool? WasPointers { get; private set; }

        public BarLook Bars { get; set; }

        public Control PointedAt { get; private set; }

        public Control WithKeys
        {
            get => null;
            set => throw new NotSupportedException();
        }

        /// <summary>
        /// All that can be seen, from above and from the left: a button by its picture and its place, without its size
        /// if that is 32 by 32, a list by its place, its size, its title and its rows, dim ones in brackets, the chosen
        /// one with a star behind it.
        /// </summary>
        public string Shown => string.Join(
            ", ", controls.Where(one => !one.IsHidden).OrderBy(one => one.Y).ThenBy(one => one.X).Select(Describe));

        public void Add(Control control)
        {
            if (!controls.Contains(control))
            {
                controls.Add(control);
            }
        }

        public void Remove(Control control)
        {
            controls.Remove(control);
            PointedAt = PointedAt == control ? null : PointedAt;
        }

        public void Clear()
        {
            controls.Clear();
            PointedAt = null;
        }

        public void Frame(bool isPointers)
        {
            WasPointers = isPointers;
            bool isDown = (pointer.Buttons & 1) != 0;
            bool isClick = isDown && !wasDown && isPointers;
            wasDown = isDown;
            pressed = null;
            int x = (int)pointer.Place.X, y = (int)pointer.Place.Y;
            PointedAt = isPointers ? controls.Find(one => !one.IsDim && !one.IsHidden && Encloses(one, x, y)) : null;
            foreach (ListBox list in controls.OfType<ListBox>())
            {
                int row = (y - list.Y) / ROW + list.Top;
                list.PointedAt = list == PointedAt && row < list.Rows.Count ? row : -1;
            }

            if (isClick && PointedAt is PushButton button)
            {
                pressed = button;
                button.Clicked?.Invoke();
            }
            else if (isClick && PointedAt is ListBox list && list.PointedAt >= 0 && !list.Rows[list.PointedAt].IsDim)
            {
                list.Chosen = list.PointedAt;
                list.HasChosen?.Invoke();
            }
        }

        public void Paint(List<Cutout> to) => throw new NotSupportedException();

        public bool Offer(string key, HeldKeys held) => throw new NotSupportedException();

        public bool Walk(string key, HeldKeys held) => throw new NotSupportedException();

        public void GoTo(Control control) => throw new NotSupportedException();

        public void Write(TextBox box, string text) => throw new NotSupportedException();

        public bool Press(string key, HeldKeys held = HeldKeys.None) => throw new NotSupportedException();

        public bool Type(char letter) => throw new NotSupportedException();

        private static bool Encloses(Control control, int x, int y) =>
            x >= control.X && x < control.X + control.Width && y >= control.Y && y < control.Y + control.Height;

        // Without the folder and the ending, if both are right: faces are .tga, all others .png.
        private static string NameOf(string picture)
        {
            string whole = picture ?? "no picture";
            string name = whole.StartsWith(FOLDER, StringComparison.Ordinal) ? whole.Substring(FOLDER.Length) : null;
            string ending = name != null && name.StartsWith("character_", StringComparison.Ordinal) ? ".tga" : ".png";
            return name != null && name.EndsWith(ending, StringComparison.Ordinal)
                ? name.Substring(0, name.Length - ending.Length) : $"wrong name {whole}";
        }

        private string Describe(Control control)
        {
            string isWrong = control.NeverHasKeys ? string.Empty : " can have the keys";
            string size = control.Width == 32 && control.Height == 32
                ? string.Empty : $" {control.Width}x{control.Height}";
            string place = $"{control.X},{control.Y}{size}{isWrong}";
            if (!(control is ListBox list))
            {
                var button = (PushButton)control;
                string picture = button.IsDim ? button.DimPicture : button == pressed ? button.PressedPicture
                    : button == PointedAt ? button.BrightPicture : null;
                return $"{NameOf(picture ?? button.Picture)} {place}";
            }

            var said = new StringBuilder($"{list.Title} {place}{(list.Frame == LIST_FRAME ? null : " wrong frame")}");
            for (int row = list.Top; row < list.Rows.Count; row++)
            {
                ListRow one = list.Rows[row];
                said.Append(one.IsDim ? $"|[{one.Cells[0]}]" : $"|{one.Cells[0]}");
                said.Append(row == list.Chosen ? "*" : string.Empty);
            }

            return said.ToString();
        }
    }
}
