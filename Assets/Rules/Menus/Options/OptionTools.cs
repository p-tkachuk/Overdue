using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// What all parts of the options have in common: texts, sounds, pictures, and writing with a font that may not be
    /// there.
    /// </summary>
    internal sealed class OptionTools
    {
        /// <summary>The fonts of titles, of what stands below them, and of what is written over a control.</summary>
        public const string HEAD_FONT = "_main12", TEXT_FONT = "_anox10", SMALL_FONT = "_anox6";

        /// <summary>The font of the bars at the foot of a setup.</summary>
        public const string BAR_FONT = "_standardthin";

        /// <summary>The colour of the titles of sliders.</summary>
        public static readonly Vector4 BLACK = Color(0f, 0f, 0f);

        /// <summary>Behind the title of what is shown below the columns.</summary>
        public static readonly Vector4 GREY = Color(48f, 48f, 48f);

        /// <summary>The colours of the list: of its text, and of what lies under the chosen row.</summary>
        public static readonly Vector4 CYAN = Color(0f, 240f, 255f);

        public static readonly Vector4 CHOSEN = Color(0f, 88f, 95f);

        // How much higher the head is than the font of the title in it.
        private const int HEAD_ROOM = 10;

        private readonly IGameTexts texts;
        private readonly IMachine machine;

        public OptionTools(IPainter painter, IPanels panels, IGameTexts texts, IMachine machine)
        {
            Painter = painter;
            Panels = panels;
            this.texts = texts;
            this.machine = machine;
        }

        public IPainter Painter { get; }

        public IPanels Panels { get; }

        /// <summary>How high the font of titles is; 0 when it is not there.</summary>
        public int HeadHeight => HeightOf(HEAD_FONT);

        /// <summary>How high the dark head is behind most titles.</summary>
        public int UsualHead => HeadHeight + HEAD_ROOM;

        /// <summary>The path of one of the pictures that menus are made of.</summary>
        public static string PathOf(string picture) => $"graphics/interface/fatstat/{picture}.tga";

        public string Text(string name, params object[] values) => texts.Text(name, values);

        /// <summary>The sound of a click.</summary>
        public void Okay() => Play("okay");

        /// <summary>The sound of a row that is chosen.</summary>
        public void Move() => Play("movesel3");

        /// <summary>The sound of something that cannot be.</summary>
        public void Refuse() => Play("failure");

        public int HeightOf(string font) => Painter.Font(font)?.Height ?? 0;

        /// <summary>Adds a text in one line that has its middle at a place, or nothing without the font.</summary>
        /// <param name="name">That of the text.</param>
        public void WriteInMiddle(List<Cutout> to, string font, string name, int middle, int top)
        {
            IFont letters = Painter.Font(font);
            if (letters != null)
            {
                string text = Text(name);
                letters.Line(to, text, middle - letters.Width(text) / 2, top, Vector4.One);
            }
        }

        // Each number for itself, so that the alpha is 1 and not a little less.
        private static Vector4 Color(float red, float green, float blue) =>
            new Vector4(red / byte.MaxValue, green / byte.MaxValue, blue / byte.MaxValue, 1f);

        private void Play(string sound) =>
            machine.Play(SoundCue.Everywhere($"ui/gen/ui_gen_{sound}.wav", 1f, false, SoundKind.Interface));
    }
}
