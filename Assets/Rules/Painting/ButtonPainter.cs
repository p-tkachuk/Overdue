using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>Paints buttons: a picture or a box, and a text.</summary>
    internal sealed class ButtonPainter
    {
        private const int THICK = 2;

        private static readonly EdgedBox USUAL =
            new EdgedBox(ControlColors.Of(0, 240, 255, 191), ControlColors.Of(0, 48, 63, 191));

        private static readonly EdgedBox PRESSED =
            new EdgedBox(ControlColors.Of(0, 240, 255, 191), ControlColors.Of(0, 0, 96, 191));

        private static readonly EdgedBox DIM =
            new EdgedBox(ControlColors.Of(107, 165, 107, 191), ControlColors.Of(0, 48, 63, 191));

        private static readonly EdgedBox WITH_KEYS =
            new EdgedBox(ControlColors.Of(0, 240, 255, 191), ControlColors.Of(0, 112, 127, 191), THICK);

        private static readonly EdgedBox POINTED_AT =
            new EdgedBox(ControlColors.Of(0, 240, 255, 255), ControlColors.Of(0, 112, 127, 191));

        private readonly IPainter painter;
        private readonly PictureCheck check;

        public ButtonPainter(IPainter painter)
        {
            this.painter = painter;
            check = new PictureCheck(painter);
        }

        public void Paint(List<Cutout> to, PushButton button, in ControlUse use)
        {
            ButtonLook look = LookOf(button, use);
            bool isBox = button.HasBack && !PaintPicture(to, button, look);

            // The box of a dim one lies over its text and makes that still fainter.
            bool isTextFirst = look == ButtonLook.Dim;
            if (isTextFirst)
            {
                PaintText(to, button, look);
            }

            if (isBox)
            {
                BoxOf(look).Paint(to, button.X, button.Y, button.Width, button.Height);
            }

            if (!isTextFirst)
            {
                PaintText(to, button, look);
            }
        }

        // Without the usual picture a button is a box, whatever other pictures it has.
        private bool PaintPicture(List<Cutout> to, PushButton button, ButtonLook look)
        {
            if (string.IsNullOrEmpty(button.Picture))
            {
                return false;
            }

            string other = OtherPicture(button, look);
            return (!string.IsNullOrEmpty(other) && check.IsThere(button.Picture) && Paint(to, button, other))
                || Paint(to, button, button.Picture);
        }

        private bool Paint(List<Cutout> to, PushButton button, string picture) =>
            painter.Picture(
                to, picture, new Vector2(button.X, button.Y),
                button.IsStretched ? new Vector2(button.Width, button.Height) : (Vector2?)null, Vector4.One);

        private void PaintText(List<Cutout> to, PushButton button, ButtonLook look)
        {
            if (string.IsNullOrEmpty(button.Text) || !(painter.Font(button.Font) is IFont font))
            {
                return;
            }

            Vector4 color = ControlColors.OfText(
                button.TextColor, look == ButtonLook.WithKeys || look == ButtonLook.PointedAt,
                look == ButtonLook.Pressed || look == ButtonLook.Dim);
            if (button.IsWrapped)
            {
                font.Middle(to, button.Text, button.X, button.Y, button.Width, button.Height, color);
            }
            else
            {
                font.Line(
                    to, button.Text, button.X + button.Width / 2 - font.Width(button.Text) / 2,
                    button.Y + button.Height / 2 - font.Height / 2, color);
            }
        }

        private static ButtonLook LookOf(PushButton button, in ControlUse use)
        {
            if (use.IsPressed)
            {
                return ButtonLook.Pressed;
            }

            if (button.IsDim)
            {
                return ButtonLook.Dim;
            }

            if (use.HasKeys)
            {
                return ButtonLook.WithKeys;
            }

            return use.IsPointedAt ? ButtonLook.PointedAt : ButtonLook.Usual;
        }

        // Null for the usual one.
        private static string OtherPicture(PushButton button, ButtonLook look) => look switch
        {
            ButtonLook.Pressed => button.PressedPicture,
            ButtonLook.Dim => button.DimPicture,
            ButtonLook.WithKeys => button.BrightPicture,
            ButtonLook.PointedAt => button.BrightPicture,
            _ => null,
        };

        private static EdgedBox BoxOf(ButtonLook look) => look switch
        {
            ButtonLook.Pressed => PRESSED,
            ButtonLook.Dim => DIM,
            ButtonLook.WithKeys => WITH_KEYS,
            ButtonLook.PointedAt => POINTED_AT,
            _ => USUAL,
        };
    }
}
