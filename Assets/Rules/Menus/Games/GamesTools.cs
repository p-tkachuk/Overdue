using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// What the page of the games and the panel of the users have in common: their texts, sounds, questions, and
    /// writing with a font that may not be there.
    /// </summary>
    internal sealed class GamesTools
    {
        /// <summary>The sounds of a click, of a row that is chosen, and of something that has been done.</summary>
        public const string OKAY = "okay", MOVE = "movesel3", WORK = "processing";

        /// <summary>A font of the texts that are painted, not of those on controls.</summary>
        public const string TITLE_FONT = "_main12", HEAD_FONT = "_anox10", TEXT_FONT = "anoxthin";

        public const string SMALL_FONT = "_anox6";

        /// <summary>A colour of texts, and of what lies under the chosen row of a list.</summary>
        public static readonly Vector4 CYAN = new Vector4(0f, 240f, 255f, 255f) / byte.MaxValue;

        public static readonly Vector4 CHOSEN = new Vector4(0f, 88f, 95f, 255f) / byte.MaxValue;

        private readonly IGameTexts texts;
        private readonly IMachine machine;

        public GamesTools(IPainter painter, IPanels panels, IGameTexts texts, IMachine machine)
        {
            Painter = painter;
            Panels = panels;
            this.texts = texts;
            this.machine = machine;
        }

        public IPainter Painter { get; }

        public IPanels Panels { get; }

        /// <summary>The path of one of the pictures that menus are made of.</summary>
        public static string PathOf(string picture) => $"graphics/interface/fatstat/{picture}.tga";

        public string Text(string name, params object[] values) => texts.Text(name, values);

        public void Play(string sound) =>
            machine.Play(SoundCue.Everywhere($"ui/gen/ui_gen_{sound}.wav", 1f, false, SoundKind.Interface));

        /// <summary>A question that is answered with yes or no. All but the last are names of texts.</summary>
        /// <param name="agreed">What comes with yes. With no nothing does.</param>
        public Question Ask(
            string title, string text, string help, string helpOfYes, string helpOfNo, Action agreed) =>
            new Question(
                Text(title), Text(text), Text(help), new Answer(Text("Yes"), Text(helpOfYes), agreed),
                new Answer(Text("No"), Text(helpOfNo), null));

        /// <summary>How high a font is; 0 for one that is not there.</summary>
        public int HeightOf(string font) => Painter.Font(font)?.Height ?? 0;

        /// <summary>Adds a text in one line, or nothing without the font.</summary>
        public void Write(List<Cutout> to, string font, string text, int x, int y, Vector4 color) =>
            Painter.Font(font)?.Line(to, text, x, y, color);
    }
}
