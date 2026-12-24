using System.IO;
using System.Runtime.InteropServices;

namespace Overdue.Models
{
    /// <summary>
    /// A place as a frame has it: three whole numbers, which the frame's steps are for, and the number of a normal.
    /// </summary>
    /// <remarks>
    /// Those that are it lie in a file just as they do here. That goes for computers that have the lowest byte of a
    /// number first, as all have that this program runs on.
    /// </remarks>
    internal interface IPackedPlace
    {
        int X { get; }

        int Y { get; }

        int Z { get; }

        /// <summary>Only the lowest bits count, see <see cref="NormalTable"/>.</summary>
        int Normal { get; }
    }

    /// <summary>The ways in which places are packed.</summary>
    internal static class PackedPlaces
    {
        public const int BYTES = 0;
        public const int BITS = 1;
        public const int SHORTS = 2;

        private const int SIZE_OF_BYTES = 5;
        private const int SIZE_OF_BITS = 6;
        private const int SIZE_OF_SHORTS = 8;

        /// <exception cref="InvalidDataException">There is no such packing.</exception>
        public static int SizeOf(int packing) => packing switch
        {
            BYTES => SIZE_OF_BYTES,
            BITS => SIZE_OF_BITS,
            SHORTS => SIZE_OF_SHORTS,
            _ => throw new InvalidDataException($"Places that are packed in the way {packing} are not known."),
        };
    }

    /// <summary>Three bytes.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal readonly struct PlaceOfBytes : IPackedPlace
    {
        private readonly byte x;
        private readonly byte y;
        private readonly byte z;
        private readonly ushort normal;

        public int X => x;

        public int Y => y;

        public int Z => z;

        public int Normal => normal;
    }

    /// <summary>11 bits for X, the lowest, 10 for Y and 11 for Z.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal readonly struct PlaceOfBits : IPackedPlace
    {
        private const int BITS_OF_X = 11;
        private const int BITS_OF_Y = 10;
        private const uint ALL_OF_X = (1u << BITS_OF_X) - 1;
        private const uint ALL_OF_Y = (1u << BITS_OF_Y) - 1;

        private readonly uint numbers;
        private readonly ushort normal;

        public int X => (int)(numbers & ALL_OF_X);

        public int Y => (int)((numbers >> BITS_OF_X) & ALL_OF_Y);

        public int Z => (int)(numbers >> (BITS_OF_X + BITS_OF_Y));

        public int Normal => normal;
    }

    /// <summary>Three numbers of two bytes.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal readonly struct PlaceOfShorts : IPackedPlace
    {
        private readonly ushort x;
        private readonly ushort y;
        private readonly ushort z;
        private readonly ushort normal;

        public int X => x;

        public int Y => y;

        public int Z => z;

        public int Normal => normal;
    }
}
