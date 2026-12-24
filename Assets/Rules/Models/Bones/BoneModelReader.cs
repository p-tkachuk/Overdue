namespace Overdue.Models
{
    /// <summary>Reads the file of a model with bones.</summary>
    internal static class BoneModelReader
    {
        /// <summary>Keeps the file, as the frames stay in it.</summary>
        /// <exception cref="System.IO.InvalidDataException">The file is damaged.</exception>
        public static Model Read(byte[] file, string path)
        {
            BoneHeader header = BoneHeader.Read(file);
            TriangleTable triangles = TriangleTable.Read(
                file, header.Triangles, header.TriangleCount, BoneHeader.TRIANGLE, header.PlaceCount);
            Skeleton skeleton = Skeleton.Read(file, header);
            BonePlaces followers = BonePlaces.Read(file, header);
            var shape = new Shape(
                new BoneFrames(header.FrameCount, skeleton, followers), file.LongLength + followers.Size,
                BoneSurfaces.Read(file, header, triangles), BoneSequences.Read(file, header), triangles,
                SpotTable.Read(file, header.Spots, header.SpotCount, header.TriangleCount));
            return new Model(
                shape,
                BoneLook.Of(
                    PictureNames.Read(file, header.Pictures, header.SurfaceCount, path), header.HasColors),
                BoneFace.Read(file, header, skeleton, followers));
        }
    }
}
