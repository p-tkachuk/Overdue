using System;

namespace Overdue.Tests
{
    /// <summary>
    /// Writes a row of digits for a spray. As it is, a white dot of 1 unit comes out each tenth of a second, stays where
    /// it is, and lasts for a second.
    /// </summary>
    internal sealed class SprayDigits
    {
        public int Red { get; set; } = 99;

        public int Green { get; set; } = 99;

        public int Blue { get; set; } = 99;

        public int Alpha { get; set; } = 80;

        public int Loss { get; set; } = 80;

        public int Speed { get; set; }

        public int Most { get; set; } = 99;

        public int Pause { get; set; } = 100;

        public int Size { get; set; } = 10;

        public int Spread { get; set; }

        /// <summary>How many a batch has, from 1 to 10.</summary>
        public int Number { get; set; } = 1;

        public int Growth { get; set; }

        /// <summary>The second colour: red, green and blue as six digits.</summary>
        public string Second { get; set; } = "000000";

        public int Picture { get; set; }

        public uint Bits { get; set; }

        public int Roll { get; set; } = 50;

        public override string ToString() => FormattableString.Invariant(
            $"{Red:00}{Green:00}{Blue:00}{Alpha:00}{Loss:00}{Speed:00}{Most:00}{Pause:000}{Size:000}{Spread:00}")
            + FormattableString.Invariant(
            $"{Number - 1:0}{Growth:00}{Second}{Picture:00}{Bits:X8}000{Roll:00}000000000000000000");
    }
}
