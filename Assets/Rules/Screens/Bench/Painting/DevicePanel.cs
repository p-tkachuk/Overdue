using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>
    /// The box of the device that is on the bench: the frame of the field for its name, and below that either two bars
    /// or what keeps a battle from using it.
    /// </summary>
    internal sealed class DevicePanel
    {
        private const string STATE_FONT = "anoxthin", BAR_FONT = "_anoxthin";

        // Of the text that says what is wrong with it.
        private const int STATE_LEFT = 434, STATE_TOP = 391, STATE_WIDTH = 196, STATE_HEIGHT = 32;

        private const float FULL_BAR = 100f;

        private static readonly Vector2 FROM = new Vector2(434f, 367f), SIZE = new Vector2(196f, 80f);
        private static readonly Vector2 FIELD = new Vector2(434f, 368f), FIELD_SIZE = new Vector2(161f, 16f);
        private static readonly Vector2 POWER = new Vector2(534f, 399f), HARMONY = new Vector2(534f, 415f);

        private readonly BenchPen pen;
        private readonly IPainter painter;
        private readonly IPanels panels;
        private readonly IControlBoard board;
        private readonly IGameTexts texts;
        private readonly ISpells spells;
        private readonly FigureBar power = MakeBar(), harmony = MakeBar();

        public DevicePanel(
            BenchPen pen, IPainter painter, IPanels panels, IControlBoard board, IGameTexts texts, ISpells spells)
        {
            this.pen = pen;
            this.painter = painter;
            this.panels = panels;
            this.board = board;
            this.texts = texts;
            this.spells = spells;
        }

        public void Paint(List<Cutout> to, Device inside)
        {
            pen.Box(to, FROM, SIZE, texts.Text("CurrentHost"));
            panels.Panel(to, FIELD, FIELD_SIZE, null, board.WithKeys is EditField);
            if (inside.State == DeviceState.Ready)
            {
                DeviceBars bars = spells.Bars(inside);
                PaintBar(to, POWER, power, "MysPower", bars.Power);
                PaintBar(to, HARMONY, harmony, "MysHarmony", bars.Harmony);
            }
            else
            {
                painter.Font(STATE_FONT)?.Middle(
                    to, texts.Text(TextOf(inside.State)), STATE_LEFT, STATE_TOP, STATE_WIDTH, STATE_HEIGHT,
                    BenchColors.RED);
            }
        }

        private static FigureBar MakeBar() => new FigureBar
        {
            TitleFont = BAR_FONT,
            TitleColor = BenchColors.GREY,
            Most = FULL_BAR,
            Colors = BarColors.ByValue,
        };

        private static string TextOf(DeviceState state) => state switch
        {
            DeviceState.SlotsEmpty => "HostHas0TotalOutputAddSome",
            DeviceState.SlotIdle => "HostFunctionHas0OutputMakeSure",
            _ => "HoleInFunctionPattern",
        };

        private void PaintBar(List<Cutout> to, Vector2 from, FigureBar bar, string title, float value)
        {
            bar.Title = texts.Text(title);
            bar.Value = bar.Before = bar.Mark = value;
            panels.Bar(to, from, bar);
        }
    }
}
