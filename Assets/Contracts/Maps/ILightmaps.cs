using System;
using System.Collections.Generic;

namespace Overdue.Maps
{
    /// <summary>
    /// The light on the faces of a map as time goes by, for one who draws them. Asked from one thread. Made by the part
    /// Maps; asked by Unity/Levels.
    /// </summary>
    public interface ILightmaps
    {
        /// <summary>
        /// Takes the lights as they are now, and gives the faces whose lightmaps have changed since the last time; at the
        /// first time all that have one. The next call fills the same list anew.
        /// </summary>
        IReadOnlyList<Face> Update(Lights lights);

        /// <summary>
        /// Writes a face's lightmap as it was at the last <see cref="Update"/>: red, green and blue of each sample, the
        /// top row first.
        /// </summary>
        /// <param name="samples">Three bytes for each sample of the face's lightmap.</param>
        void Paint(Face face, Span<byte> samples);
    }
}
