namespace Overdue.Maps
{
    /// <summary>A face with a lightmap, and all that its light depends on.</summary>
    internal sealed class LitFace
    {
        public LitFace(Face face, FaceLight light, FilePlane plane)
        {
            Face = face;
            Light = light;
            Plane = plane;
        }

        public Face Face { get; }

        public FaceLight Light { get; }

        /// <summary>The plane it lies in, whichever way it looks.</summary>
        public FilePlane Plane { get; }
    }
}
