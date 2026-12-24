namespace Overdue.Models
{
    /// <summary>Reads the file of a model whose frames have all its places.</summary>
    internal static class FrameShape
    {
        /// <summary>Keeps the file, as the frames stay in it.</summary>
        public static Shape Read(byte[] file, ModelHeader header, NormalTable normals)
        {
            TriangleTable triangles = TriangleTable.Read(
                file, header.Triangles, header.TriangleCount, ModelHeader.TRIANGLE, header.PlaceCount);
            return new Shape(
                Frames.Of(file, header, normals, new TriangleNormals(triangles)), file.LongLength,
                SurfaceReader.Read(file, header), SequenceReader.Read(file, header), triangles,
                SpotTable.Read(file, header.Spots, header.SpotCount, header.TriangleCount));
        }
    }
}
