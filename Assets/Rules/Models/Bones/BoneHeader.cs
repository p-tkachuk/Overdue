using Overdue.Basics;

namespace Overdue.Models
{
    /// <summary>
    /// The numbers that the file of a model with bones begins with. One that has been read says where the tables are,
    /// and that they lie inside the file.
    /// </summary>
    internal sealed class BoneHeader : FileHeader
    {
        /// <summary>The bytes of a place: where it is, and its normal.</summary>
        public const int PLACE = Floats.VECTOR + Floats.VECTOR;

        public const int TRIANGLE = TriangleTable.CORNERS * sizeof(ushort);
        public const int POINT = Floats.NUMBER + Floats.NUMBER;
        public const int COLOR = 4;
        public const int BONE = 164;
        public const int SEQUENCE = 24;
        public const int FACE_SHAPE = 32;
        public const int SURFACE = 4;

        private const int LENGTH = 144;
        private const int VERSION = 11;

        private const int AT_VERSION = 4;
        private const int AT_PICTURE_COUNT = 20;
        private const int AT_PLACE_COUNT = 24;
        private const int AT_TRIANGLE_COUNT = 32;
        private const int AT_FRAME_COUNT = 40;
        private const int AT_SEQUENCE_COUNT = 44;
        private const int AT_BONE_COUNT = 48;
        private const int AT_FACE_SHAPE_COUNT = 52;
        private const int AT_SPOT_COUNT = 56;
        private const int AT_SURFACE_COUNT = 60;
        private const int AT_COLOR_COUNT = 72;
        private const int AT_PICTURES = 76;
        private const int AT_PLACES = 80;
        private const int AT_TRIANGLES = 88;
        private const int AT_POINTS = 92;
        private const int AT_BONES = 96;
        private const int AT_FOLLOWED = 100;
        private const int AT_SEQUENCES = 104;
        private const int AT_FRAMES = 108;
        private const int AT_FACE_SHAPES = 116;
        private const int AT_SPOTS = 120;
        private const int AT_SURFACES = 124;
        private const int AT_COLORS = 136;

        private BoneHeader(byte[] file)
            : base(file, LENGTH)
        {
        }

        public int PlaceCount { get; private set; }

        public int TriangleCount { get; private set; }

        public int FrameCount { get; private set; }

        public int SequenceCount { get; private set; }

        public int BoneCount { get; private set; }

        /// <summary>How many shapes the face has.</summary>
        public int FaceShapeCount { get; private set; }

        public int SpotCount { get; private set; }

        public int SurfaceCount { get; private set; }

        /// <summary>Whether each corner has an alpha, and light or a colour of its own.</summary>
        public bool HasColors { get; private set; }

        /// <summary>Where the names of the pictures begin, at least one for each surface.</summary>
        public int Pictures { get; private set; }

        public int Places { get; private set; }

        public int Triangles { get; private set; }

        /// <summary>Where the corners' points on the pictures begin, three for each triangle.</summary>
        public int Points { get; private set; }

        public int Bones { get; private set; }

        /// <summary>
        /// Where it begins to say what bones the places follow. How far that goes, only it itself says.
        /// </summary>
        public int Followed { get; private set; }

        public int Sequences { get; private set; }

        /// <summary>Where the frames begin. They can go on beyond the file's end.</summary>
        public int Frames { get; private set; }

        /// <summary>Where the shapes of the face begin. What they move comes behind them.</summary>
        public int FaceShapes { get; private set; }

        public int Spots { get; private set; }

        public int Surfaces { get; private set; }

        /// <summary>Where the colours of the corners begin, three for each triangle.</summary>
        public int Colors { get; private set; }

        public static BoneHeader Read(byte[] file)
        {
            var header = new BoneHeader(file);
            int version = header.Short(AT_VERSION);
            FormatGuard.Require(version == VERSION, $"A model with bones of version {version} is not known.");
            header.ReadCounts();
            header.ReadPlaces();
            return header;
        }

        private void ReadCounts()
        {
            PlaceCount = Count(AT_PLACE_COUNT, 0, "places");
            TriangleCount = Count(AT_TRIANGLE_COUNT, 0, "triangles");
            FrameCount = Count(AT_FRAME_COUNT, 1, "frames");
            SequenceCount = Count(AT_SEQUENCE_COUNT, 0, "sequences");
            BoneCount = Count(AT_BONE_COUNT, 0, "bones");
            FaceShapeCount = Count(AT_FACE_SHAPE_COUNT, 0, "shapes of a face");
            SpotCount = Count(AT_SPOT_COUNT, 0, "spots");
            SurfaceCount = Count(AT_SURFACE_COUNT, 1, "surfaces");
            Count(AT_PICTURE_COUNT, SurfaceCount, "pictures");
        }

        private void ReadPlaces()
        {
            Pictures = Table(AT_PICTURES, SurfaceCount, PictureNames.NAME, "The names of the pictures");
            Places = Table(AT_PLACES, PlaceCount, PLACE, "The table of places");
            Triangles = Table(AT_TRIANGLES, TriangleCount, TRIANGLE, "The table of triangles");
            Points = Table(AT_POINTS, TriangleCount, TriangleTable.CORNERS * POINT, "The table of points");
            Bones = Table(AT_BONES, BoneCount, BONE, "The table of bones");
            Followed = Number(AT_FOLLOWED);
            Sequences = Table(AT_SEQUENCES, SequenceCount, SEQUENCE, "The table of sequences");
            // Some files have only so much, though their frames count as if each had the whole model's pose too.
            Frames = Table(AT_FRAMES, FrameCount, BoneCount * PoseTable.POSE, "The table of frames");
            FaceShapes = Table(AT_FACE_SHAPES, FaceShapeCount, FACE_SHAPE, "The table of a face's shapes");
            Spots = Table(AT_SPOTS, SpotCount, SpotTable.SPOT, "The table of spots");
            Surfaces = Table(AT_SURFACES, SurfaceCount, SURFACE, "The table of surfaces");

            int colors = Count(AT_COLOR_COUNT, 0, "coloured corners");
            HasColors = colors > 0;
            FormatGuard.Require(!HasColors || colors >= (long)TriangleCount * TriangleTable.CORNERS,
                $"There are {colors} coloured corners for {TriangleCount} triangles.");
            Colors = Table(AT_COLORS, colors, COLOR, "The table of coloured corners");
        }
    }
}
