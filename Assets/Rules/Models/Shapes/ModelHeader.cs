using Overdue.Basics;

namespace Overdue.Models
{
    /// <summary>
    /// The numbers that a model's file begins with. One that has been read says where the tables are, and that they lie
    /// inside the file.
    /// </summary>
    internal sealed class ModelHeader : FileHeader
    {
        /// <summary>The bytes of a frame before its places.</summary>
        public const int FRAME_HEAD = 40;

        public const int TRIANGLE = 12;
        public const int STRIP_COUNT = 2;

        private const int LENGTH = 96;

        private const int OLDER_VERSION = 14;
        private const int VERSION = 15;

        private const int AT_VERSION = 4;
        private const int AT_PACKING = 6;
        private const int AT_FRAME_SIZE = 16;
        private const int AT_PICTURE_COUNT = 20;
        private const int AT_PLACE_COUNT = 24;
        private const int AT_TRIANGLE_COUNT = 32;
        private const int AT_FRAME_COUNT = 40;
        private const int AT_PICTURES = 44;
        private const int AT_TRIANGLES = 52;
        private const int AT_FRAMES = 56;
        private const int AT_STRIPS = 60;
        private const int AT_SURFACE_COUNT = 68;
        private const int AT_STRIP_COUNTS = 72;
        private const int AT_SPOT_COUNT = 88;
        private const int AT_SPOTS = 92;

        private ModelHeader(byte[] file)
            : base(file, LENGTH)
        {
        }

        /// <summary>Whether the numbers of the normals mean something.</summary>
        public bool HasNormals { get; private set; }

        /// <summary>How places are packed.</summary>
        public int Packing { get; private set; }

        public int PlaceCount { get; private set; }

        public int SurfaceCount { get; private set; }

        public int TriangleCount { get; private set; }

        public int FrameCount { get; private set; }

        public int SpotCount { get; private set; }

        public int FrameSize { get; private set; }

        /// <summary>Where the names of the surfaces' pictures begin.</summary>
        public int Pictures { get; private set; }

        /// <summary>Where the table of triangles begins.</summary>
        public int Triangles { get; private set; }

        /// <summary>Where the frames begin.</summary>
        public int Frames { get; private set; }

        /// <summary>Where the strips begin. How far they go, only they themselves say.</summary>
        public int Strips { get; private set; }

        /// <summary>Where it begins to say how many strips each surface has.</summary>
        public int StripCounts { get; private set; }

        /// <summary>Where the spots begin.</summary>
        public int Spots { get; private set; }

        public static ModelHeader Read(byte[] file)
        {
            var header = new ModelHeader(file);
            header.ReadKind();
            header.ReadCounts();
            header.ReadPlaces();
            return header;
        }

        private void ReadKind()
        {
            int version = Short(AT_VERSION);
            FormatGuard.Require(
                version == OLDER_VERSION || version == VERSION, $"A model of version {version} is not known.");
            HasNormals = version == VERSION;
            Packing = Short(AT_PACKING);
        }

        private void ReadCounts()
        {
            PlaceCount = Count(AT_PLACE_COUNT, 0, "places");
            SurfaceCount = Count(AT_SURFACE_COUNT, 1, "surfaces");
            TriangleCount = Count(AT_TRIANGLE_COUNT, 0, "triangles");
            FrameCount = Count(AT_FRAME_COUNT, 1, "frames");
            SpotCount = Count(AT_SPOT_COUNT, 0, "spots");
            int names = Number(AT_PICTURE_COUNT);
            FormatGuard.Require(names == SurfaceCount, $"There are {names} pictures for {SurfaceCount} surfaces.");

            FrameSize = Number(AT_FRAME_SIZE);
            long expected = FRAME_HEAD + (long)PlaceCount * PackedPlaces.SizeOf(Packing);
            FormatGuard.Require(FrameSize == expected, $"A frame has {FrameSize} bytes and not {expected}.");
        }

        private void ReadPlaces()
        {
            Pictures = Table(AT_PICTURES, SurfaceCount, PictureNames.NAME, "The names of the pictures");
            Triangles = Table(AT_TRIANGLES, TriangleCount, TRIANGLE, "The table of triangles");
            Frames = Table(AT_FRAMES, FrameCount, FrameSize, "The table of frames");
            StripCounts = Table(AT_STRIP_COUNTS, SurfaceCount, STRIP_COUNT, "The table of surfaces");
            Spots = Table(AT_SPOTS, SpotCount, SpotTable.SPOT, "The table of spots");
            Strips = Number(AT_STRIPS);
        }
    }
}
