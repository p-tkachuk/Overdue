using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// Reads a bar, pixel by pixel from the left to the right, and says in words what stands where: "103-156 green" is
    /// a green strip from 103 to 156 from the plaque's corner. "Lined" are the six lines over it, with the colour of
    /// the first and last and that of the others; "framed" is between the two lines of a frame. The ground is not said.
    /// </summary>
    internal sealed class PlaqueBar
    {
        private const int BEFORE = 60;
        private const int BEHIND = 210;
        private const int ROWS = 15;
        private const float NEAR = 0.006f;
        private const string GROUND = "000000 000000 000000 000000";
        private const string WHITE = "FFFFFF FFFFFF FFFFFF FFFFFF";

        private static readonly Dictionary<string, string> NAMES = new Dictionary<string, string>
        {
            [GROUND] = "ground",
            [WHITE] = "white",
            ["003000 00FF00 00A000 003000"] = "green",
            ["343000 FFFF00 B0A000 343000"] = "yellow",
            ["300000 FF0000 A00000 300000"] = "red",
            ["000000 202020 202020 000000"] = "grey",
            ["000000 404040 202020 000000"] = "edge",
            ["000000 00A000 003000 000000"] = "over",
            ["000000 0000CC 000060 000000"] = "blue",
            ["2020A0 6060FF 2020A0 101060"] = "bright",
            ["000000 808080 404040 000000"] = "dim tick",
            ["404040 FFFFFF C0C0C0 404040"] = "tick",
        };

        private readonly Cutout[] under;
        private readonly int left;
        private readonly int top;

        /// <param name="under">The colours alone, from the back to the front.</param>
        /// <param name="left">The plaque's corner.</param>
        /// <param name="top">The top of the bar on the screen.</param>
        public PlaqueBar(IEnumerable<Cutout> under, int left, int top)
        {
            this.under = under.ToArray();
            this.left = left;
            this.top = top;
        }

        public string Read()
        {
            var runs = new List<string>();
            int from = BEFORE;
            string was = At(from);
            for (int x = BEFORE + 1; x <= BEHIND; x++)
            {
                string now = At(x);
                if (now != was)
                {
                    string where = from == x - 1 ? $"{from}" : $"{from}-{x - 1}";
                    runs.Add(was == "ground" ? null : $"{where} {was}");
                    from = x;
                    was = now;
                }
            }

            return string.Join(", ", runs.Where(one => one != null));
        }

        // Shades are read off the rows that no line can be on, and followed to where they begin and end.
        private string At(int x)
        {
            var rows = new Vector4[ROWS];
            for (int row = 0; row < ROWS; row++)
            {
                rows[row] = PlaqueCanvas.At(under, left + x, top + row) ?? Vector4.Zero;
            }

            Vector4 first = Along(rows, 1, 3, 1f), second = Along(rows, 1, 3, 5f);
            Vector4 third = Along(rows, 5, 9, 11f), fourth = Along(rows, 11, 13, 14f);
            string shade = string.Join(
                " ", new[] { first, second, third, fourth }.Select(one => PlaqueCanvas.Hex(one)));
            string whole = NAMES.TryGetValue(shade, out string name) ? name : shade;
            string breaks = Differs(Along(rows, 5, 9, 5f), second) || Differs(Along(rows, 11, 13, 11f), third)
                ? " broken" : string.Empty;
            bool isLined = Enumerable.Range(1, 6).Any(line => Differs(rows[2 * line], Along(
                rows, line < 3 ? 1 : line < 6 ? 5 : 11, line < 3 ? 3 : line < 6 ? 9 : 13, 2 * line + 0.5f)));
            string lined = isLined ? " lined " + Lines(rows) : string.Empty;
            string framed = shade != WHITE && !Differs(rows[0], Vector4.One) && !Differs(rows[14], Vector4.One)
                ? " framed" : string.Empty;
            return whole + breaks + lined + framed;
        }

        private static string Lines(Vector4[] rows)
        {
            string outer = PlaqueCanvas.Hex(rows[2]), inner = PlaqueCanvas.Hex(rows[4]);
            bool isWhole = PlaqueCanvas.Hex(rows[12]) == outer
                && new[] { 6, 8, 10 }.All(row => PlaqueCanvas.Hex(rows[row]) == inner);
            return !isWhole ? "otherwise" : outer == inner ? outer : outer + " " + inner;
        }

        // What an even shade has at a height, by two of its rows.
        private static Vector4 Along(Vector4[] rows, int one, int other, float height) => Vector4.Clamp(
            rows[one] + (rows[other] - rows[one]) * ((height - 0.5f - one) / (other - one)), Vector4.Zero, Vector4.One);

        private static bool Differs(in Vector4 one, in Vector4 other)
        {
            Vector4 way = Vector4.Abs(one - other);
            return Math.Max(way.X, Math.Max(way.Y, way.Z)) > NEAR;
        }
    }
}
