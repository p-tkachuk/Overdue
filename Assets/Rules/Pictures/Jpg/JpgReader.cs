using System;
using System.Buffers.Binary;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>Reads a JPG file: three colours of 8 bits and the same resolution, baseline or progressive.</summary>
    internal static class JpgReader
    {
        // The marks between the parts of the file, each behind a 0xFF.
        private const int NOTHING = 0x00;
        private const int BASELINE = 0xC0;
        private const int PROGRESSIVE = 0xC2;
        private const int LAST_FRAME = 0xCF;
        private const int CODES = 0xC4;
        private const int RESERVED = 0xC8;
        private const int ARITHMETIC_CODES = 0xCC;
        private const int FIRST_RESTART = 0xD0;
        private const int BEGIN = 0xD8;
        private const int END = 0xD9;
        private const int SCAN = 0xDA;
        private const int STEPS = 0xDB;
        private const int RESTART_INTERVAL = 0xDD;
        private const int USUAL_REMARK = 0xE0;
        private const int ADOBE_REMARK = 0xEE;

        private const int MARK_SIZE = 2;

        public static bool IsJpg(byte[] file) =>
            file.Length > MARK_SIZE && file[0] == JpgBits.MARK && file[1] == BEGIN && file[MARK_SIZE] == JpgBits.MARK;

        public static StillPicture Read(byte[] file)
        {
            var tables = new JpgTables();
            var colors = new JpgColors();
            JpgFrame frame = null;
            int at = 0;
            int mark;
            while ((mark = NextMark(file, ref at)) != END && mark != NOTHING)
            {
                if (mark >= FIRST_RESTART && mark <= BEGIN)
                {
                    // These have no content.
                    continue;
                }

                FormatGuard.RequireRange(file.Length, at, sizeof(ushort), "The length of a JPG's part");
                int length = BinaryPrimitives.ReadUInt16BigEndian(file.AsSpan(at)) - sizeof(ushort);
                at += sizeof(ushort);
                FormatGuard.RequireRange(file.Length, at, length, "A JPG's part");
                ReadOnlySpan<byte> content = file.AsSpan(at, length);
                at += length;
                switch (mark)
                {
                    case CODES:
                        tables.ReadCodes(content);
                        break;
                    case STEPS:
                        tables.ReadSteps(content);
                        break;
                    case RESTART_INTERVAL:
                        tables.ReadRestartInterval(content);
                        break;
                    case USUAL_REMARK:
                        colors.ReadUsualRemark(content);
                        break;
                    case ADOBE_REMARK:
                        colors.ReadAdobeRemark(content);
                        break;
                    case SCAN:
                        FormatGuard.Require(frame != null, "A JPG has a scan before its size.");
                        at = new JpgScan(frame, tables, content, file, at).Read();
                        break;
                    default:
                        if (IsFrame(mark))
                        {
                            FormatGuard.Require(
                                frame == null && (mark == BASELINE || mark == PROGRESSIVE),
                                "A JPG is neither baseline nor progressive.");
                            frame = new JpgFrame(content, mark == PROGRESSIVE, file.Length);
                        }

                        break;
                }
            }

            // A file that is cut off has no end mark, but may have all pixels.
            FormatGuard.Require(
                frame != null && Array.TrueForAll(
                    frame.Components, component => mark == END ? component.HasMeans : component.IsWhole),
                "A JPG ends before its last pixel.");
            return Finish(frame, colors);
        }

        private static StillPicture Finish(JpgFrame frame, JpgColors colors)
        {
            var pixels = new byte[frame.Width * frame.Height * Picture.PIXEL_SIZE];
            for (int color = 0; color < JpgFrame.COLORS; color++)
            {
                JpgCosine.Write(frame.Components[color], pixels, color, frame.Width, frame.Height);
            }

            colors.Convert(frame, pixels);
            return new StillPicture(new Picture(frame.Width, frame.Height, pixels, false), Channels.Color);
        }

        // Whether it brings the size, in one of the many ways that there are to pack a JPG.
        private static bool IsFrame(int mark) =>
            mark >= BASELINE && mark <= LAST_FRAME && mark != RESERVED && mark != ARITHMETIC_CODES;

        // Passes over what lies between, and gives NOTHING when the file has no more.
        private static int NextMark(byte[] file, ref int at)
        {
            for (; at + 1 < file.Length; at++)
            {
                int mark = file[at + 1];
                if (file[at] == JpgBits.MARK && mark != NOTHING && mark != JpgBits.MARK)
                {
                    at += MARK_SIZE;
                    return mark;
                }
            }

            return NOTHING;
        }
    }
}
