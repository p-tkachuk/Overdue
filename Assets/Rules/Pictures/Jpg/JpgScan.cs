using System;
using System.Collections.Generic;
using System.IO;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>Reads a scan of a JPG: one run through the picture, for one colour or for several.</summary>
    internal sealed class JpgScan
    {
        // Its header: how many colours, for each of them its name and its tables of codes, and which waves.
        private const int COLOR_SIZE = 2;
        private const int PASS_SIZE = 3;
        private const int MEAN_CODES_SHIFT = 4;
        private const int WAVE_CODES_MASK = 0x0F;

        private readonly JpgFrame frame;
        private readonly JpgBits bits;
        private readonly int restartInterval;
        private readonly List<JpgComponent> components = new List<JpgComponent>();
        private readonly List<JpgBlockReader> readers = new List<JpgBlockReader>();

        /// <param name="start">Where the header ends and the packed bits begin.</param>
        /// <exception cref="InvalidDataException">The header is broken.</exception>
        public JpgScan(JpgFrame frame, JpgTables tables, ReadOnlySpan<byte> header, byte[] file, int start)
        {
            this.frame = frame;
            restartInterval = tables.RestartInterval;
            bits = new JpgBits(file, start);

            int count = header.IsEmpty ? 0 : header[0];
            FormatGuard.Require(
                count > 0 && count <= JpgFrame.COLORS && header.Length >= 1 + count * COLOR_SIZE + PASS_SIZE,
                "The header of a JPG's scan is broken.");
            ReadOnlySpan<byte> waves = header.Slice(1 + count * COLOR_SIZE);
            JpgPass pass = frame.IsProgressive
                ? JpgPass.Progressive(waves[0], waves[1], waves[2])
                : JpgPass.Whole;
            FormatGuard.Require(count == 1 || pass.HasMeans, "A JPG has the waves of several colours in one scan.");
            for (int index = 0; index < count; index++)
            {
                ReadOnlySpan<byte> entry = header.Slice(1 + index * COLOR_SIZE, COLOR_SIZE);
                JpgComponent component = Find(entry[0]);
                component.Note(pass);
                component.Steps ??= tables.Steps(component.StepsNumber);
                FormatGuard.Require(component.Steps != null, "A JPG has no steps for a colour.");
                components.Add(component);
                readers.Add(new JpgBlockReader(
                    bits, pass, component, tables.MeanCodes(entry[1] >> MEAN_CODES_SHIFT),
                    tables.WaveCodes(entry[1] & WAVE_CODES_MASK)));
            }
        }

        /// <summary>Reads its blocks.</summary>
        /// <returns>Where the file goes on.</returns>
        /// <exception cref="InvalidDataException">They are broken or cut off.</exception>
        public int Read()
        {
            // A single colour has no units, and none of the blocks beyond the picture's edge.
            bool hasUnits = components.Count > 1;
            int wide = hasUnits ? frame.UnitsWide : JpgFrame.Parts(frame.Width, JpgBlock.SIDE);
            int high = hasUnits ? frame.UnitsHigh : JpgFrame.Parts(frame.Height, JpgBlock.SIDE);
            for (int number = 0; number < wide * high; number++)
            {
                if (restartInterval > 0 && number > 0 && number % restartInterval == 0)
                {
                    bits.Restart();
                    readers.ForEach(reader => reader.Reset());
                }

                if (hasUnits)
                {
                    ReadUnit(number % wide, number / wide);
                }
                else
                {
                    readers[0].Read(Start(components[0], number % wide, number / wide));
                }
            }

            return bits.Place;
        }

        private void ReadUnit(int column, int row)
        {
            for (int index = 0; index < readers.Count; index++)
            {
                for (int down = 0; down < frame.BlocksDown; down++)
                {
                    for (int across = 0; across < frame.BlocksAcross; across++)
                    {
                        readers[index].Read(Start(
                            components[index], column * frame.BlocksAcross + across, row * frame.BlocksDown + down));
                    }
                }
            }
        }

        private static int Start(JpgComponent component, int column, int row) =>
            (row * component.BlocksWide + column) * JpgBlock.SIZE;

        private JpgComponent Find(int name) =>
            Array.Find(frame.Components, component => component.Name == name)
            ?? throw new InvalidDataException("A JPG has a scan of a colour that there is not.");
    }
}
