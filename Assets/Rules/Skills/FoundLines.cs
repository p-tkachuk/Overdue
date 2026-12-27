using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Skills
{
    /// <summary>Says on the screen what was found, and has it heard.</summary>
    internal sealed class FoundLines
    {
        private const string FONT = "_message";
        private const string SOUND = "player/player_getitem.wav";
        private const double SECONDS = 5.0;
        private const int SCREEN_MIDDLE = 320;
        private const int SCREEN_HEIGHT = 480;

        private readonly IPainter painter;
        private readonly IMachine machine;
        private readonly Clock clock;

        private IReadOnlyList<string> lines = Array.Empty<string>();
        private double end;

        public FoundLines(IPainter painter, IMachine machine, Clock clock)
        {
            this.painter = painter;
            this.machine = machine;
            this.clock = clock;
        }

        /// <summary>Shows other lines in place of those there are. Where nothing was found, nothing is heard.</summary>
        /// <param name="found">From the lowest one up.</param>
        public void Show(IReadOnlyList<string> found)
        {
            lines = found;
            end = clock.Now + SECONDS;
            if (lines.Count > 0)
            {
                machine.Play(SoundCue.Everywhere(SOUND));
            }
        }

        public void Clear() => lines = Array.Empty<string>();

        public void Paint(List<Cutout> to)
        {
            IFont font = lines.Count > 0 && clock.Now < end ? painter.Font(FONT) : null;
            if (font == null)
            {
                return;
            }

            // Below the lowest line there is room for one more.
            int top = SCREEN_HEIGHT - 2 * font.Height;
            foreach (string line in lines)
            {
                font.Line(to, line, SCREEN_MIDDLE - font.Width(line) / 2, top, Vector4.One);
                top -= font.Height;
            }
        }
    }
}
