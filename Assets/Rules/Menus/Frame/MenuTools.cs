using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Menus
{
    /// <summary>What the classes behind <see cref="MenuFrame"/> have in common to work with.</summary>
    internal sealed class MenuTools
    {
        private readonly IMachine machine;

        public MenuTools(
            IControlBoard board, IControlBoard questionBoard, IPainter painter, IPanels panels, IGameTexts texts,
            ISettings settings, IMachine machine, Clock clock)
        {
            Board = board;
            QuestionBoard = questionBoard;
            Painter = painter;
            Panels = panels;
            Texts = texts;
            Settings = settings;
            Clock = clock;
            this.machine = machine;
        }

        /// <summary>That of the bars and of everything on the pages.</summary>
        public IControlBoard Board { get; }

        /// <summary>That of the answers to a question.</summary>
        public IControlBoard QuestionBoard { get; }

        public IPainter Painter { get; }

        public IPanels Panels { get; }

        public IGameTexts Texts { get; }

        public ISettings Settings { get; }

        public Clock Clock { get; }

        /// <summary>The path of one of the pictures that the menus are made of.</summary>
        public static string PathOf(string picture) => $"graphics/interface/fatstat/{picture}.tga";

        /// <summary>Plays one of the sounds of the menus.</summary>
        public void Play(string sound) =>
            machine.Play(SoundCue.Everywhere($"ui/gen/ui_gen_{sound}.wav", 1f, false, SoundKind.Interface));

        /// <summary>Adds one of the pictures that the menus are made of, in its own size.</summary>
        public void Paint(List<Cutout> to, string picture, int x, int y) =>
            Painter.Picture(to, PathOf(picture), new Vector2(x, y), null, Vector4.One);
    }
}
