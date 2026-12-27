using System;

namespace Overdue.Painting
{
    /// <summary>Changes the text of a field and moves its mark as the player types and clicks.</summary>
    internal sealed class FieldEditor
    {
        private const char FIRST_TYPED = ' ';
        private const char LAST_TYPED = '~';

        // So many letters at once the text goes on or back.
        private const int SCROLL_STEP = 5;

        private readonly EditField field;
        private readonly IFont font;

        /// <param name="font">That of the field; null when there is none.</param>
        public FieldEditor(EditField field, IFont font)
        {
            this.field = field;
            this.font = font;
            field.Text ??= string.Empty;
            field.Mark = Math.Clamp(field.Mark, 0, field.Text.Length);
            field.First = Math.Clamp(field.First, 0, field.Text.Length);
        }

        private bool IsAtEnd => field.Mark == field.Text.Length;

        public void Type(char letter)
        {
            bool isFull = field.Text.Length >= field.MostLetters;
            if (letter < FIRST_TYPED || letter > LAST_TYPED || (IsAtEnd && isFull))
            {
                return;
            }

            if (!IsAtEnd && !field.IsInserting)
            {
                TakeAway(field.Mark);
            }
            else if (!IsAtEnd && isFull)
            {
                TakeAway(field.Text.Length - 1);
            }

            field.Text = field.Text.Insert(field.Mark, letter.ToString());
            field.Mark++;
            Scroll();
        }

        public void Press(string key)
        {
            switch (key)
            {
                case "BACKSPACE" when field.Mark > 0:
                    field.Mark--;
                    field.First = Math.Max(0, field.First - 1);
                    TakeAway(field.Mark);
                    Scroll();
                    break;
                case "DEL" when !IsAtEnd:
                case "KP_DEL" when !IsAtEnd:
                    TakeAway(field.Mark);
                    break;
                case "LEFTARROW" when field.Mark > 0:
                    GoTo(field.Mark - 1);
                    break;
                case "RIGHTARROW" when !IsAtEnd:
                    GoTo(field.Mark + 1);
                    break;
                case "HOME":
                case "KP_HOME":
                    field.First = 0;
                    GoTo(0);
                    break;
                case "END":
                case "KP_END":
                    GoTo(field.Text.Length);
                    break;
                case "INS":
                case "KP_INS":
                    field.IsInserting = !field.IsInserting;
                    break;
            }
        }

        /// <summary>Puts the mark behind the letters that end before the pointer.</summary>
        /// <param name="x">The pixel that the pointer is on, from the left side of the screen.</param>
        public void Click(int x)
        {
            var text = new FieldText(field, font);
            int room = Math.Min(x - field.X, text.Room);
            int letters = font?.Cut(null, text.Shown, 0, 0, room, ControlColors.PLAIN) ?? 0;
            GoTo(letters > 0 ? field.First + letters : field.Mark);
        }

        private void TakeAway(int letter) => field.Text = field.Text.Remove(letter, 1);

        private void GoTo(int mark)
        {
            field.Mark = mark;
            Scroll();
        }

        // Until the mark is seen.
        private void Scroll()
        {
            while (field.Mark < field.First)
            {
                field.First = Math.Max(0, field.First - SCROLL_STEP);
            }

            while (field.First < field.Mark && IsMarkBeyondRoom())
            {
                field.First = Math.Min(field.Mark, field.First + SCROLL_STEP);
            }
        }

        private bool IsMarkBeyondRoom()
        {
            var text = new FieldText(field, font);
            return text.WidthToMark > text.Room;
        }
    }
}
